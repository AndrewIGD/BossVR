using System;

public class PlayerController
{
    public string Name { get; private set; }
    public string PlayerName { get; private set; }
    public bool IsPicked { get; private set; }
    
    public RemoteController RemoteController { get; private set; }
    
    public event Action OnPicked;

    public PlayerController(string name)
    {
        Name = name;
        IsPicked = false;
    }

    public void Pick(RemoteController remoteController, string playerName)
    {
        IsPicked = true;
        PlayerName = playerName;
        RemoteController = remoteController;
        OnPicked?.Invoke();
    }

    public void Unpick()
    {
        IsPicked = false;
        PlayerName = string.Empty;
        RemoteController = null;
    }
}
