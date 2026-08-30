using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "RemoteControllerListener", menuName = "Managers/RemoteControllerListener")]
public class RemoteControllerListener : ScriptableObject
{
    private HttpListener _listener;
    private Thread _serverThread;
    private bool _isRunning;
    private const string _resourceSubfolder = "RemoteControllerPage";
    private readonly ConcurrentDictionary<string, byte[]> _resourceCache = new ConcurrentDictionary<string, byte[]>();

    private void OnEnable()
    {
        _isRunning = false;
        _resourceCache.Clear();
    }

    public static int Port { get; private set; }
    
    [SerializeField] private PlayerControllerManager _playerControllerManager;

    public void StartServer()
    {
        if (_isRunning) return;

        Port = GetAvailablePort();
        _listener = new HttpListener();
        _listener.Prefixes.Add($"http://+:{Port}/");

        try
        {
            _listener.Start();
            Debug.Log($"Remote Controller Listener started on port {Port}");
            
            _isRunning = true;
            _serverThread = new Thread(ListenForClients) { IsBackground = true };
            _serverThread.Start();
        }
        catch (Exception e)
        {
            Debug.LogError(e.Message);
        }
    }

    private int GetAvailablePort()
    {
        var tcpListener = new TcpListener(IPAddress.Any, 0);
        tcpListener.Start();
        int availablePort = ((IPEndPoint)tcpListener.LocalEndpoint).Port;
        tcpListener.Stop();
        return availablePort;
    }

    private void ListenForClients()
    {
        while (_isRunning)
        {
            try
            {
                var context = _listener.GetContext();
                ThreadPool.QueueUserWorkItem(HandleClient, context);
            }
            catch (HttpListenerException)
            {
            }
        }
    }

    private void HandleClient(object obj)
    {
        var context = (HttpListenerContext)obj;
        var request = context.Request;
        var response = context.Response;

        Debug.Log($"RemoteControllerListener: Received request: {request.Url.AbsolutePath}");

        try
        {
            string path = request.Url.AbsolutePath;
            if (path == "/")
            {
                path = "/index.html";
            }

            string resourcePath = path.TrimStart('/');
            int extensionIndex = resourcePath.LastIndexOf('.');
            string extension = extensionIndex >= 0 ? resourcePath.Substring(extensionIndex).ToLower() : "";
            
            if (extension == ".html" || extension == ".json" || extension == ".xml" || extension == ".txt")
            {
                resourcePath = resourcePath.Substring(0, extensionIndex);
            }

            string fullResourcePath = $"{_resourceSubfolder}/{resourcePath}";
            if (!_resourceCache.TryGetValue(fullResourcePath, out byte[] fileBytes))
            {
                using (var waitHandle = new ManualResetEventSlim(false))
                {
                    Debug.Log($"RemoteControllerListener: Loading resource: {fullResourcePath}");

                    MainThreadDispatcher.Enqueue(() =>
                    {
                        try
                        {
                            fileBytes = Resources.Load<TextAsset>(fullResourcePath).bytes;
                            _resourceCache.TryAdd(fullResourcePath, fileBytes);
                        }
                        finally
                        {
                            Debug.Log($"RemoteControllerListener: Loaded resource: {fullResourcePath}");
                            waitHandle.Set();
                        }
                    });

                    Debug.Log($"RemoteControllerListener: Waiting for resource: {fullResourcePath}");
                    waitHandle.Wait();
                }
            }

            if (resourcePath == "config.js")
            {
                string content = System.Text.Encoding.UTF8.GetString(fileBytes);
                content = content.Replace("<PORT>", RemoteControllerServer.Port.ToString());
                
                var controllers = _playerControllerManager != null ? _playerControllerManager.GetControllers().ToList() : new System.Collections.Generic.List<PlayerController>();
                if (controllers.Count > 0)
                {
                    var packetList = new System.Collections.Generic.List<PlayerPickerPacket>();
                    foreach (var c in controllers)
                    {
                        packetList.Add(new PlayerPickerPacket { name = c.Name, isPicked = c.IsPicked });
                    }
                    string json = Newtonsoft.Json.JsonConvert.SerializeObject(packetList);
                    content = content.Replace("<PLAYERS_JSON>", json);
                }
                else
                {
                    content = content.Replace("<PLAYERS_JSON>", "[]");
                }
                
                fileBytes = System.Text.Encoding.UTF8.GetBytes(content);
            }

            response.StatusCode = 200;
            response.ContentType = GetContentType(extension);
            response.ContentLength64 = fileBytes.Length;
            response.OutputStream.Write(fileBytes, 0, fileBytes.Length);
        }
        catch (Exception e)
        {
            Debug.LogWarning(e.Message);
            try { response.StatusCode = 500; } catch {}
        }
        finally
        {
            response.Close();
        }
    }

    private string GetContentType(string extension)
    {
        switch (extension)
        {
            case ".html": return "text/html";
            case ".css": return "text/css";
            case ".js": return "application/javascript";
            case ".json": return "application/json";
            case ".xml": return "application/xml";
            case ".ico": return "image/x-icon";
            case ".png": return "image/png";
            case ".jpg":
            case ".jpeg": return "image/jpeg";
            case ".gif": return "image/gif";
            default: return "application/octet-stream";
        }
    }

    public void StopServer()
    {
        _isRunning = false;
        
        if (_listener != null)
        {
            _listener.Stop();
            _listener.Close();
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
