using UnityEngine;
using TMPro;

public class LobbyConnectedPlayers : MonoBehaviour
{
    [SerializeField] private RemoteControllerServer _remoteControllerServer;
    private TMP_Text _text;

    private void Start()
    {
        _text = GetComponent<TMP_Text>();
    }

    private void Update()
    {
        _text.text = $"Player conectați: {_remoteControllerServer.ConnectedClientsCount}";
    }
}
