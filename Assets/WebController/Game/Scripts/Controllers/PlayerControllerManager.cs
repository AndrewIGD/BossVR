using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "PlayerControllerManager", menuName = "Managers/PlayerControllerManager")]
public class PlayerControllerManager : ScriptableObject
{
    [SerializeField] private List<GameObject> _prefabList;
    [SerializeField] private List<bool> _keyboardControlled;
    
    private List<PlayerController> _playerControllers = new List<PlayerController>();

    private void OnEnable()
    {
        ResetManager();
    }

    public void ResetManager()
    {
        _playerControllers.Clear();
    }

    public void AddController(PlayerController controller)
    {
        if (!_playerControllers.Contains(controller))
            _playerControllers.Add(controller);
    }

    public void RemoveController(PlayerController controller)
    {
        _playerControllers.Remove(controller);
    }

    public IEnumerable<PlayerController> GetControllers()
    {
        return _playerControllers;
    }

    public GameObject GetPrefab(string name)
    {
        if (_prefabList == null) return null;
        for (int i = 0; i < _prefabList.Count; i++)
        {
            if (_prefabList[i].name.ToLower().Contains(name.ToLower()))
            {
                return _prefabList[i];
            }
        }
        return null;
    }
}
