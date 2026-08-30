using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Linq;
using System.Collections.Generic;

public class WinScreenMenu : MonoBehaviour
{
    [SerializeField] private RemoteControllerServer _server;
    [SerializeField] private PlayerControllerManager _playerControllerManager;

    private void Start()
    {
        EnsureEventSystem();
        BuildUI();
    }

    private void EnsureEventSystem()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            if (canvas.GetComponent<GraphicRaycaster>() == null)
            {
                canvas.gameObject.AddComponent<GraphicRaycaster>();
            }
        }

        if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }
    }

    private void BuildUI()
    {
        // Setup root container (full screen panel)
        GameObject panelObj = new GameObject("WinScreenPanel");
        panelObj.transform.SetParent(transform, false);
        
        RectTransform panelRect = panelObj.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.sizeDelta = Vector2.zero;

        Image panelImage = panelObj.AddComponent<Image>();
        panelImage.color = new Color(0, 0, 0, 0.8f);
        panelImage.raycastTarget = false;

        VerticalLayoutGroup panelLayout = panelObj.AddComponent<VerticalLayoutGroup>();
        panelLayout.childAlignment = TextAnchor.MiddleCenter;
        panelLayout.spacing = 30f;
        panelLayout.childControlHeight = false;
        panelLayout.childControlWidth = false;

        // Title
        GameObject titleObj = new GameObject("TitleText");
        titleObj.transform.SetParent(panelObj.transform, false);
        TextMeshProUGUI titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.text = "Game Over";
        titleText.fontSize = 72;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = Color.white;
        titleText.rectTransform.sizeDelta = new Vector2(600, 100);

        // Grid Container
        GameObject gridObj = new GameObject("GridContainer");
        gridObj.transform.SetParent(panelObj.transform, false);
        GridLayoutGroup gridLayout = gridObj.AddComponent<GridLayoutGroup>();
        gridLayout.cellSize = new Vector2(300, 60);
        gridLayout.spacing = new Vector2(20, 10);
        gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gridLayout.constraintCount = 2; // Name and Score
        gridLayout.childAlignment = TextAnchor.MiddleCenter;

        RectTransform gridRect = gridObj.GetComponent<RectTransform>();
        gridRect.sizeDelta = new Vector2(700, 400);

        // Header Row
        CreateGridText(gridObj.transform, "Player", Color.white, true);
        CreateGridText(gridObj.transform, "Score", Color.white, true);

        // Populate Scores
        if (WinManager.Instance != null)
        {
            var sortedScores = WinManager.Instance.PlayerScores.OrderByDescending(x => x.Value.Score).ToList();

            foreach (var kvp in sortedScores)
            {
                Color nameColor = Color.white;
                if (kvp.Value.Team == Team.Red) nameColor = Color.red;
                else if (kvp.Value.Team == Team.Blue) nameColor = Color.blue;
                else nameColor = Color.magenta;

                CreateGridText(gridObj.transform, kvp.Key, nameColor, false);
                CreateGridText(gridObj.transform, Mathf.RoundToInt(kvp.Value.Score).ToString(), Color.white, false);
            }
        }

        // Next Button
        GameObject btnObj = new GameObject("NextButton");
        btnObj.transform.SetParent(panelObj.transform, false);
        
        RectTransform btnRect = btnObj.AddComponent<RectTransform>();
        btnRect.sizeDelta = new Vector2(250, 80);

        Image btnImage = btnObj.AddComponent<Image>();
        btnImage.color = new Color(0.2f, 0.2f, 0.2f, 1f);

        Button button = btnObj.AddComponent<Button>();
        button.targetGraphic = btnImage;
        button.onClick.AddListener(NextButton);

        GameObject btnTextObj = new GameObject("Text");
        btnTextObj.transform.SetParent(btnObj.transform, false);
        
        RectTransform btnTextRect = btnTextObj.AddComponent<RectTransform>();
        btnTextRect.anchorMin = Vector2.zero;
        btnTextRect.anchorMax = Vector2.one;
        btnTextRect.sizeDelta = Vector2.zero;

        TextMeshProUGUI btnText = btnTextObj.AddComponent<TextMeshProUGUI>();
        btnText.raycastTarget = false;
        btnText.text = "Next";
        btnText.fontSize = 40;
        btnText.alignment = TextAlignmentOptions.Center;
        btnText.color = Color.white;
    }

    private void CreateGridText(Transform parent, string text, Color color, bool isHeader)
    {
        GameObject obj = new GameObject("GridText_" + text);
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.raycastTarget = false;
        tmp.text = text;
        tmp.fontSize = isHeader ? 48 : 36;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
    }

    public void NextButton()
    {
        Debug.Log("NextButton clicked!");
        if (_server != null)
        {
            var packet = new { type = "return_to_lobby" };
            _server.Broadcast(Newtonsoft.Json.JsonConvert.SerializeObject(packet));
        }

        if (_playerControllerManager != null)
        {
            foreach (var controller in _playerControllerManager.GetControllers())
            {
                if (controller.IsPicked)
                {
                    controller.Unpick();
                }
            }
        }

        SceneManager.LoadScene("Lobby");
    }
}
