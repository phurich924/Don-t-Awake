using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class NightClockManager : MonoBehaviour
{
    public static NightClockManager Instance { get; private set; }

    [Header("Clock Settings")]
    public TMP_Text clockText;
    public int startHour = 0;
    public int endHour = 6;
    [Tooltip("How many real-world seconds each in-game hour (1 AM -> 6 AM) takes.")]
    public float realSecondsPerHour = 25f;

    [Header("End Game UI")]
    public GameObject winPanel;
    public GameObject gameOverPanel;

    private float elapsedSurvivalTime = 0f;
    private bool isSurvivalTimerRunning = false;
    private bool gameEnded = false;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;

        if (clockText != null)
        {
            clockText.gameObject.SetActive(false);
        }
    }

    void Start()
    {
        if (winPanel != null) winPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        UpdateClockDisplay(startHour);

        if (clockText != null)
        {
            bool inMenu = MainMenuManager.Instance != null && MainMenuManager.Instance.IsInMainMenu;
            clockText.gameObject.SetActive(!inMenu);
        }
    }

    void Update()
    {
        if (MainMenuManager.Instance != null && MainMenuManager.Instance.IsInMainMenu)
        {
            if (clockText != null && clockText.gameObject.activeSelf)
                clockText.gameObject.SetActive(false);
            return;
        }

        if (clockText != null && !clockText.gameObject.activeSelf)
        {
            clockText.gameObject.SetActive(true);
        }

        if (gameEnded) return;

        // Automatically start ticking from 1:00 AM once all 4 tasks are done
        if (!isSurvivalTimerRunning)
        {
            if (GameTaskManager.Instance != null && GameTaskManager.Instance.AllTasksCompleted)
            {
                StartSurvivalFrom1AM();
            }
            return;
        }

        elapsedSurvivalTime += Time.deltaTime;
        int hoursPassed = Mathf.FloorToInt(elapsedSurvivalTime / realSecondsPerHour);
        int currentHour = 1 + hoursPassed;

        if (currentHour >= endHour)
        {
            UpdateClockDisplay(endHour);
            TriggerWin();
        }
        else
        {
            UpdateClockDisplay(currentHour);
        }
    }

    public void StartSurvivalFrom1AM()
    {
        if (isSurvivalTimerRunning) return;
        isSurvivalTimerRunning = true;
        elapsedSurvivalTime = 0f;
        UpdateClockDisplay(1);
    }

    public float GetElapsedSurvivalTime() => elapsedSurvivalTime;
    public bool IsSurvivalTimerRunning() => isSurvivalTimerRunning;

    public void LoadClockState(bool running, float savedElapsed)
    {
        isSurvivalTimerRunning = running;
        elapsedSurvivalTime = savedElapsed;

        if (!running)
        {
            UpdateClockDisplay(startHour);
        }
        else
        {
            int currentHour = Mathf.Clamp(1 + Mathf.FloorToInt(elapsedSurvivalTime / realSecondsPerHour), 1, endHour);
            UpdateClockDisplay(currentHour);
        }
    }

    void UpdateClockDisplay(int hour)
    {
        if (clockText == null) return;

        int displayHour = (hour == 0) ? 12 : hour;
        clockText.text = displayHour + ":00 AM";
    }

    public void TriggerWin()
    {
        if (gameEnded) return;
        gameEnded = true;

        AnomalyPathFinding anomaly = FindFirstObjectByType<AnomalyPathFinding>();
        if (anomaly != null) anomaly.gameObject.SetActive(false);

        if (winPanel == null)
            winPanel = CreateFallbackEndPanel("WinPanel", "6:00 AM — YOU SURVIVED", new Color(0.25f, 1f, 0.45f));

        winPanel.SetActive(true);
        winPanel.transform.SetAsLastSibling();
        SetupEndPanelButtons(winPanel);

        UnlockCursorAndPause();
    }

    public void TriggerGameOver()
    {
        if (gameEnded) return;
        gameEnded = true;

        if (gameOverPanel == null)
            gameOverPanel = CreateFallbackEndPanel("GameOverPanel", "YOU DIED", new Color(0.95f, 0.18f, 0.18f));

        gameOverPanel.SetActive(true);
        gameOverPanel.transform.SetAsLastSibling();
        SetupEndPanelButtons(gameOverPanel);

        UnlockCursorAndPause();
    }

    void UnlockCursorAndPause()
    {
        // Stop PlayerController from re-locking the cursor in Update()
        PlayerController pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) pc.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;
    }

    // =========================================================
    // BUTTONS: REPLAY & MAIN MENU
    // =========================================================
    public void ReplayGame()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void SetupEndPanelButtons(GameObject panel)
    {
        if (panel == null) return;

        // Wire up any existing Buttons inside the panel by their name/text
        Button[] existingButtons = panel.GetComponentsInChildren<Button>(true);
        if (existingButtons.Length > 0)
        {
            foreach (Button btn in existingButtons)
            {
                string label = btn.name.ToLower();
                TMP_Text tmp = btn.GetComponentInChildren<TMP_Text>(true);
                if (tmp != null) label += " " + tmp.text.ToLower();

                btn.onClick.RemoveAllListeners();
                if (label.Contains("replay") || label.Contains("retry") || label.Contains("again"))
                {
                    btn.onClick.AddListener(ReplayGame);
                }
                else if (label.Contains("menu") || label.Contains("title") || label.Contains("exit"))
                {
                    btn.onClick.AddListener(ReturnToMainMenu);
                }
            }
            return;
        }

        // If the panel has no Button components yet, create REPLAY & MAIN MENU buttons automatically
        CreateEndButton(panel.transform, "REPLAY", new Vector2(0.22f, 0.22f), new Vector2(0.46f, 0.34f), new Color(1f, 0.9f, 0.15f), ReplayGame);
        CreateEndButton(panel.transform, "MAIN MENU", new Vector2(0.54f, 0.22f), new Vector2(0.78f, 0.34f), Color.white, ReturnToMainMenu);
    }

    GameObject CreateFallbackEndPanel(string name, string headline, Color titleColor)
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject cObj = new GameObject("EndGameCanvas");
            canvas = cObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            cObj.AddComponent<CanvasScaler>();
            cObj.AddComponent<GraphicRaycaster>();
        }

        GameObject panel = new GameObject(name);
        panel.transform.SetParent(canvas.transform, false);
        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.88f);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        GameObject titleObj = new GameObject("Headline");
        titleObj.transform.SetParent(panel.transform, false);
        TextMeshProUGUI tmp = titleObj.AddComponent<TextMeshProUGUI>();
        tmp.text = headline;
        tmp.fontSize = 54;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = titleColor;
        RectTransform tRect = tmp.rectTransform;
        tRect.anchorMin = new Vector2(0.1f, 0.50f);
        tRect.anchorMax = new Vector2(0.9f, 0.75f);
        tRect.offsetMin = Vector2.zero;
        tRect.offsetMax = Vector2.zero;

        return panel;
    }

    void CreateEndButton(Transform parent, string label, Vector2 min, Vector2 max, Color borderColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject(label + "_Btn");
        btnObj.transform.SetParent(parent, false);

        Image img = btnObj.AddComponent<Image>();
        img.color = new Color(0.04f, 0.04f, 0.05f, 1f);

        Outline outline = btnObj.AddComponent<Outline>();
        outline.effectColor = borderColor;
        outline.effectDistance = new Vector2(2.5f, -2.5f);

        RectTransform rect = btnObj.GetComponent<RectTransform>();
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        GameObject txtObj = new GameObject("Label");
        txtObj.transform.SetParent(btnObj.transform, false);
        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 24;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        RectTransform tRect = tmp.rectTransform;
        tRect.anchorMin = Vector2.zero;
        tRect.anchorMax = Vector2.one;
        tRect.offsetMin = Vector2.zero;
        tRect.offsetMax = Vector2.zero;

        Button btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
    }
}