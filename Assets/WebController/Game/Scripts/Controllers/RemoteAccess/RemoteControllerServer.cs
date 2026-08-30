using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "RemoteControllerServer", menuName = "Managers/RemoteControllerServer")]
public class RemoteControllerServer : ScriptableObject
{
    private TcpListener _listener;
    private Thread _serverThread;
    private bool _isRunning;

    public static int Port { get; private set; }
    
    [SerializeField] private PlayerControllerManager _playerControllerManager;
    private List<NetworkStream> _activeClients = new List<NetworkStream>();

    private void OnEnable()
    {
        _isRunning = false;
        _activeClients.Clear();
    }

    public int ConnectedClientsCount
    {
        get
        {
            lock (_activeClients)
            {
                return _activeClients.Count;
            }
        }
    }

    public void StartServer()
    {
        if (_isRunning) return;

        _listener = new TcpListener(IPAddress.Any, 0);
        _listener.Start();
        
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        
        _isRunning = true;
        _serverThread = new Thread(ListenForClients);
        _serverThread.IsBackground = true;
        _serverThread.Start();
        
        Debug.Log($"Remote Controller Server started on port {Port}");
    }

    public void Broadcast(string message)
    {
        lock (_activeClients)
        {
            foreach (var stream in _activeClients)
            {
                try
                {
                    SendWebSocketFrame(stream, message);
                }
                catch {}
            }
        }
    }

    private void ListenForClients()
    {
        while (_isRunning)
        {
            try
            {
                if (_listener.Pending())
                {
                    var client = _listener.AcceptTcpClient();
                    ThreadPool.QueueUserWorkItem(HandleClient, client);
                }
                else
                {
                    Thread.Sleep(10);
                }
            }
            catch (Exception)
            {
            }
        }
    }

    private void HandleClient(object obj)
    {
        var client = (TcpClient)obj;
        
        try
        {
            using (var stream = client.GetStream())
            {
                while (!stream.DataAvailable && client.Connected)
                {
                    Thread.Sleep(10);
                }

                byte[] bytes = new byte[client.Available];
                stream.Read(bytes, 0, bytes.Length);
                string data = Encoding.UTF8.GetString(bytes);

                if (Regex.IsMatch(data, "^GET", RegexOptions.IgnoreCase))
                {
                    string swk = Regex.Match(data, "Sec-WebSocket-Key: (.*)").Groups[1].Value.Trim();
                    string swka = swk + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";
                    byte[] swkaSha1 = SHA1.Create().ComputeHash(Encoding.UTF8.GetBytes(swka));
                    string swkaSha1Base64 = Convert.ToBase64String(swkaSha1);

                    byte[] response = Encoding.UTF8.GetBytes(
                        "HTTP/1.1 101 Switching Protocols\r\n" +
                        "Connection: Upgrade\r\n" +
                        "Upgrade: websocket\r\n" +
                        "Sec-WebSocket-Accept: " + swkaSha1Base64 + "\r\n\r\n");

                    stream.Write(response, 0, response.Length);

                    lock (_activeClients) _activeClients.Add(stream);

                    RemoteController myController = null;
                    try
                    {
                        while (client.Connected && _isRunning)
                        {
                            if (stream.DataAvailable)
                            {
                                string message = ReadWebSocketFrame(stream);
                                if (message == null) break;
                                if (string.IsNullOrEmpty(message)) continue;

                                try
                                    {
                                        if (myController == null)
                                        {
                                            var packet = Newtonsoft.Json.JsonConvert.DeserializeObject<PickPlayerRequestPacket>(message);
                                            if (packet != null && packet.type == "pick_player")
                                            {
                                                myController = new RemoteController();
                                                myController.SendMessageToClient = (msg) => 
                                                {
                                                    if (client != null && client.Connected)
                                                    {
                                                        SendWebSocketFrame(stream, msg);
                                                    }
                                                };

                                                var newPlayer = new PlayerController(packet.characterClass);
                                                newPlayer.OnPicked += () =>
                                                {
                                                    var p = new PlayerPickedEventPacket { type = "player_picked", name = newPlayer.Name };
                                                    string json = Newtonsoft.Json.JsonConvert.SerializeObject(p);
                                                    Broadcast(json);
                                                };
                                                
                                                MainThreadDispatcher.Enqueue(() =>
                                                {
                                                    newPlayer.Pick(myController, packet.name);
                                                    myController.OnDisconnected += () => 
                                                    {
                                                        newPlayer.Unpick();
                                                        if (_playerControllerManager != null)
                                                            _playerControllerManager.RemoveController(newPlayer);
                                                    };
                                                    if (_playerControllerManager != null)
                                                        _playerControllerManager.AddController(newPlayer);
                                                });
                                                
                                                var assignedPacket = new PlayerPickedEventPacket { type = "assigned_player", name = newPlayer.Name };
                                                string assignedJson = Newtonsoft.Json.JsonConvert.SerializeObject(assignedPacket);
                                                SendWebSocketFrame(stream, assignedJson);
                                            }
                                        }
                                        else
                                        {
                                            myController.HandlePacket(message);
                                        }
                                    }
                                    catch (Exception)
                                    {
                                    }
                            }
                            else
                            {
                                Thread.Sleep(10);
                            }
                        }
                    }
                    finally
                    {
                        if (myController != null)
                        {
                            myController.NotifyDisconnected();
                        }
                        lock (_activeClients) _activeClients.Remove(stream);
                    }
                }
            }
        }
        catch (Exception)
        {
        }
        finally
        {
            client.Close();
        }
    }

    private string ReadWebSocketFrame(NetworkStream stream)
    {
        byte[] header = new byte[2];
        int bytesRead = stream.Read(header, 0, 2);
        if (bytesRead < 2) return null;

        int opcode = header[0] & 0b00001111;
        if (opcode == 8) return null; 

        bool masked = (header[1] & 0b10000000) != 0;
        int msgLen = header[1] - 128; 

        if (msgLen == 126)
        {
            byte[] lenBytes = new byte[2];
            stream.Read(lenBytes, 0, 2);
            Array.Reverse(lenBytes);
            msgLen = BitConverter.ToUInt16(lenBytes, 0);
        }
        else if (msgLen == 127)
        {
            byte[] lenBytes = new byte[8];
            stream.Read(lenBytes, 0, 8);
            Array.Reverse(lenBytes);
            msgLen = (int)BitConverter.ToUInt64(lenBytes, 0);
        }

        byte[] masks = new byte[4];
        if (masked)
        {
            stream.Read(masks, 0, 4);
        }

        byte[] payload = new byte[msgLen];
        int totalRead = 0;
        while (totalRead < msgLen)
        {
            totalRead += stream.Read(payload, totalRead, msgLen - totalRead);
        }

        if (masked)
        {
            for (int i = 0; i < msgLen; ++i)
            {
                payload[i] = (byte)(payload[i] ^ masks[i % 4]);
            }
        }

        if (opcode == 9)
        {
            byte[] pongFrame = new byte[2 + payload.Length];
            pongFrame[0] = 0b10001010;
            pongFrame[1] = (byte)payload.Length;
            Array.Copy(payload, 0, pongFrame, 2, payload.Length);
            lock (stream)
            {
                stream.Write(pongFrame, 0, pongFrame.Length);
            }
            return "";
        }
        else if (opcode == 10)
        {
            return "";
        }

        return Encoding.UTF8.GetString(payload);
    }

    private void SendWebSocketFrame(NetworkStream stream, string message)
    {
        byte[] payload = Encoding.UTF8.GetBytes(message);
        
        int headerLength = 2;
        if (payload.Length >= 126 && payload.Length <= 65535) headerLength += 2;
        else if (payload.Length > 65535) headerLength += 8;

        byte[] frame = new byte[headerLength + payload.Length];
        frame[0] = 0b10000001; 

        if (payload.Length < 126)
        {
            frame[1] = (byte)payload.Length;
        }
        else if (payload.Length >= 126 && payload.Length <= 65535)
        {
            frame[1] = 126;
            byte[] lenBytes = BitConverter.GetBytes((ushort)payload.Length);
            Array.Reverse(lenBytes);
            Array.Copy(lenBytes, 0, frame, 2, 2);
        }
        else
        {
            frame[1] = 127;
            byte[] lenBytes = BitConverter.GetBytes((ulong)payload.Length);
            Array.Reverse(lenBytes);
            Array.Copy(lenBytes, 0, frame, 2, 8);
        }

        Array.Copy(payload, 0, frame, headerLength, payload.Length);
        
        lock (stream)
        {
            stream.Write(frame, 0, frame.Length);
        }
    }

    public void StopServer()
    {
        _isRunning = false;
        
        if (_listener != null)
        {
            _listener.Stop();
        }
        
        if (_serverThread != null && _serverThread.IsAlive)
        {
            _serverThread.Join(500);
        }
    }
    
    private void OnDisable()
    {
        StopServer();
    }
}
