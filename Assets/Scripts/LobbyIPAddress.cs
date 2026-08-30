using UnityEngine;
using TMPro;
using System.Net.NetworkInformation;
using System.Net.Sockets;

public class LobbyIPAddress : MonoBehaviour
{
    private TMP_Text _text;

    private void Start()
    {
        _text = GetComponent<TMP_Text>();
        string localIP = GetLocalIPAddress();
        _text.text = $"{localIP}:{RemoteControllerListener.Port}";
    }

    private string GetLocalIPAddress()
    {
        string ethernetIP = null;
        string fallbackIP = null;

        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus == OperationalStatus.Up)
            {
                foreach (var ip in ni.GetIPProperties().UnicastAddresses)
                {
                    if (ip.Address.AddressFamily == AddressFamily.InterNetwork)
                    {
                        if (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
                        {
                            return ip.Address.ToString();
                        }
                        else if (ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet)
                        {
                            if (ethernetIP == null) ethernetIP = ip.Address.ToString();
                        }
                        else
                        {
                            if (fallbackIP == null) fallbackIP = ip.Address.ToString();
                        }
                    }
                }
            }
        }

        if (ethernetIP != null) return ethernetIP;
        if (fallbackIP != null) return fallbackIP;
        return "127.0.0.1";
    }
}
