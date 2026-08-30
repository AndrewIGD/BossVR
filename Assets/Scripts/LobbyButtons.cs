using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class LobbyButtons : MonoBehaviour
{
    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            Fight();
        }
    }

    public void Fight()
    {
        SceneManager.LoadScene("Fight");
    }
}
