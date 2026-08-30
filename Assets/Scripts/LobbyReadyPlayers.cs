using UnityEngine;
using TMPro;
using System.Linq;

public class LobbyReadyPlayers : MonoBehaviour
{
    [SerializeField] private PlayerControllerManager _playerControllerManager;
    private TMP_Text _text;

    private void Start()
    {
        _text = GetComponent<TMP_Text>();
    }

    private void Update()
    {
        int readyCount = _playerControllerManager.GetControllers().Count(c => c.IsPicked);
        _text.text = $"Playeri pregătiți: {readyCount}";
    }
}
