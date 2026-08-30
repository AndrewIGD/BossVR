using System;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class CharacterType
{
    [SerializeField] private string _name;
    [SerializeField] private GameObject _prefab;

    public string Name => _name;
    public GameObject Prefab => _prefab;
}

[CreateAssetMenu(fileName = "CharacterManager", menuName = "BossVR/CharacterManager")]
public class CharacterManager : ScriptableObject
{
    [SerializeField] private ControllerManager _controllerManager;
    [SerializeField] private CharacterType[] _characterTypes;
}
