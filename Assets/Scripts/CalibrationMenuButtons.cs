using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;

public class CalibrationMenuButtons : MonoBehaviour
{
    [SerializeField] private Transform _mainCamera;
    [SerializeField] private Transform _xrOrigin;
    [SerializeField] private float _offset;

    private void Start()
    {
        if (PlayerPrefs.HasKey("CalibrationOffsetY"))
        {
            float savedY = PlayerPrefs.GetFloat("CalibrationOffsetY");
            _xrOrigin.position = new Vector3(_xrOrigin.position.x, savedY, _xrOrigin.position.z);
        }
    }

    public void Calibrate()
    {
        float offsetY = -_mainCamera.localPosition.y + _offset;
        _xrOrigin.localPosition = new Vector3(_xrOrigin.localPosition.x, offsetY, _xrOrigin.localPosition.z);
        PlayerPrefs.SetFloat("CalibrationOffsetY", offsetY);
        PlayerPrefs.Save();
    }

    public void Next()
    {
        SceneManager.LoadScene("Lobby");
    }
}
