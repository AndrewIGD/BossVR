using UnityEngine;
using UnityEngine.SceneManagement;

public static class VRMouseRaycastFix
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        PatchAllCanvases();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PatchAllCanvases();
    }

    private static void PatchAllCanvases()
    {
        if (!UnityEngine.XR.XRSettings.enabled) return;

        Canvas[] canvases = Object.FindObjectsOfType<Canvas>(true);
        foreach (Canvas canvas in canvases)
        {
            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                if (canvas.worldCamera == null)
                {
                    Camera uiCam = new GameObject("UICamera_AutoFix").AddComponent<Camera>();
                    uiCam.clearFlags = CameraClearFlags.Depth;
                    uiCam.cullingMask = 1 << canvas.gameObject.layer;
                    uiCam.depth = 100;
                    uiCam.stereoTargetEye = StereoTargetEyeMask.None;
                    canvas.worldCamera = uiCam;
                }
            }
        }
    }
}
