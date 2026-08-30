using UnityEngine;

public class MainMenuButtons : MonoBehaviour
{
    public void LoadFight()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("Calibration");
    }

    public void Close()
    {
        Application.Quit();
    }
}
