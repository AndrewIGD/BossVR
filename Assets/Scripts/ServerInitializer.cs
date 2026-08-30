using UnityEngine;

public class ServerInitializer : MonoBehaviour
{
    [SerializeField] private RemoteControllerListener _remoteControllerListener;
    [SerializeField] private RemoteControllerServer _remoteControllerServer;
    [SerializeField] private PlayerControllerManager _playerControllerManager;

    private static ServerInitializer _instance;

    private void Awake()
    {
        if (_instance != null)
        {
            Destroy(gameObject);
            return;
        }
        
        _instance = this;
        DontDestroyOnLoad(gameObject);
        
        _remoteControllerServer.StartServer();
        _remoteControllerListener.StartServer();
    }
}
