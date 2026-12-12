using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MainMenuManager : MonoBehaviour
{
    public static MainMenuManager Instance { get; private set; }
    public bool IsInMainMenu { get; private set; } = true;

    [Header("Game Title & Chapter Text")]
    public string gameMainTitle = "DON'T";
    public string gameSubTitle = "AWAKE";
    public string chapterTitle = "NIGHT 1";
    public string chapterSubtitle = "'HOME ALONE'";
    [TextArea]
    public string chapterDescription = "Mom is stuck on the night shift until 6:00 AM. Keep the doors shut, finish your tasks, and survive whatever is lurking in the dark.";

    [Header("Live 3D Menu Camera Views (Optional - Auto-creates if empty)")]
    public Transform titleCameraView;
    public Transform chapterCameraView;
    public float cameraPanSpeed = 3.0f;

    private PlayerController playerController;
    private FlashlightController flashlightController;
    private IntroLoreManager introLoreManager;
    private NightClockManager nightClockManager;
    private PauseMenuManager pauseMenuManager;
    private Camera playerCamera;
    private Camera menuCamera;
    private GameObject clockTimerUI;

    // Menu UI Panels
    private GameObject menuRoot;
    private GameObject titleScreenPanel;
    private GameObject chapterSelectPanel;
    private GameObject settingsPanel;
    private GameObject autosaveModalPanel;
    private TMP_Text[] loadSlotTexts = new TMP_Text[4];

    // Settings Controls
    private Slider musicSlider;
    private Slider soundSlider;
    private Slider mouseSpeedSlider;
    private TMP_Text resValueText;
    private TMP_Text fpsValueText;
    private TMP_Text screenValueText;
    private int resIndex = 0;
    private readonly Vector2Int[] resolutions = { new Vector2Int(1920, 1080), new Vector2Int(1600, 900), new Vector2Int(1280, 720) };
    private int fpsIndex = 1;
    private readonly int[] fpsOptions = { 60, 144, 240 };
    private bool isFullscreen = true;

    private Transform activeCamTarget;

    void Awake()
    {
        Instance = this;
        IsInMainMenu = true;
    }

    void Start()
    {
        playerController = FindFirstObjectByType<PlayerController>();
        flashlightController = FindFirstObjectByType<FlashlightController>();
        introLoreManager = FindFirstObjectByType<IntroLoreManager>();
        nightClockManager = FindFirstObjectByType<NightClockManager>();
        pauseMenuManager = FindFirstObjectByType<PauseMenuManager>();

        if (playerController != null)
        {
            playerCamera = playerController.GetComponentInChildren<Camera>();
            playerController.enabled = false;
        }
        if (flashlightController != null) flashlightController.enabled = false;
        if (introLoreManager != null) introLoreManager.enabled = false;
        if (nightClockManager != null) nightClockManager.enabled = false;
        if (pauseMenuManager != null) pauseMenuManager.enabled = false;

        clockTimerUI = GameObject.Find("UI Clock Timer");
        if (clockTimerUI != null) clockTimerUI.SetActive(false);
        if (nightClockManager != null && nightClockManager.clockText != null)
            nightClockManager.clockText.gameObject.SetActive(false);

        SetupLiveMenuCamera();
        BuildPoppyStyleMenuUI();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        ShowTitleScreen();
    }

    void SetupLiveMenuCamera()
    {
        GameObject camObj = new GameObject("LiveMenuCamera");
        menuCamera = camObj.AddComponent<Camera>();
        menuCamera.clearFlags = CameraClearFlags.SolidColor;
        menuCamera.backgroundColor = new Color(0.03f, 0.03f, 0.05f);

        if (playerCamera != null) playerCamera.enabled = false;

        if (titleCameraView == null)
        {
            GameObject t1 = new GameObject("TitleCamAnchor");
            Vector3 basePos = playerController != null ? playerController.transform.position : Vector3.zero;
            t1.transform.position = basePos + new Vector3(-2.5f, 2.2f, -3.5f);
            t1.transform.LookAt(basePos + Vector3.up * 1.1f);
            titleCameraView = t1.transform;
        }

        if (chapterCameraView == null)
        {
            GameObject t2 = new GameObject("ChapterCamAnchor");
            Vector3 basePos = playerController != null ? playerController.transform.position : Vector3.zero;
            t2.transform.position = basePos + new Vector3(2.8f, 1.6f, -2.2f);
            t2.transform.LookAt(basePos + Vector3.up * 0.9f);
            chapterCameraView = t2.transform;
        }

        menuCamera.transform.position = titleCameraView.position;
        menuCamera.transform.rotation = titleCameraView.rotation;
        activeCamTarget = titleCameraView;
    }

    void Update()
    {
        if (!IsInMainMenu || menuCamera == null || activeCamTarget == null) return;

        menuCamera.transform.position = Vector3.Lerp(
            menuCamera.transform.position,
            activeCamTarget.position,
            Time.deltaTime * cameraPanSpeed
        );
        menuCamera.transform.rotation = Quaternion.Slerp(
            menuCamera.transform.rotation,
            activeCamTarget.rotation,
            Time.deltaTime * cameraPanSpeed
        );
    }

    public void ShowTitleScreen()
    {
        titleScreenPanel.SetActive(true);
        chapterSelectPanel.SetActive(false);
        settingsPanel.SetActive(false);
        autosaveModalPanel.SetActive(false);
        activeCamTarget = titleCameraView;
    }

    public void ShowChapterSelect()
    {
        titleScreenPanel.SetActive(false);
        chapterSelectPanel.SetActive(true);
        settingsPanel.SetActive(false);
        autosaveModalPanel.SetActive(false);
        activeCamTarget = chapterCameraView;
    }

    public void ShowSettings()
    {
        titleScreenPanel.SetActive(false);
        chapterSelectPanel.SetActive(false);
        settingsPanel.SetActive(true);
        autosaveModalPanel.SetActive(false);
    }

    public void ShowLoadAutosavePopup()
    {
        RefreshMainMenuLoadSlots();
        autosaveModalPanel.SetActive(true);
    }

    void RefreshMainMenuLoadSlots()
    {
        if (GameSaveManager.Instance == null) return;

        for (int i = 0; i < 4; i++)
        {
            if (loadSlotTexts[i] == null) continue;
            string prefix = (i == 0) ? "LOAD LAST AUTOSAVE" : $"LOAD SAVE SLOT {i}";

            if (GameSaveManager.Instance.HasSaveInSlot(i))
            {
                GameSaveData data = GameSaveManager.Instance.GetSlotData(i);
                loadSlotTexts[i].text = $"{prefix}  [{data.timestamp}]\n<size=16><color=#FFE619>{data.slotTitle}</color></size>";
            }
            else
            {
                loadSlotTexts[i].text = $"{prefix}\n<size=16><color=#777777>NO SAVE DATA</color></size>";
            }
        }
    }

    public void StartGameplay(int loadSlotIndex)
    {
        IsInMainMenu = false;

        menuRoot.SetActive(false);
        if (menuCamera != null) menuCamera.gameObject.SetActive(false);
        if (playerCamera != null) playerCamera.enabled = true;

        if (clockTimerUI != null) clockTimerUI.SetActive(true);
        if (nightClockManager != null && nightClockManager.clockText != null)
            nightClockManager.clockText.gameObject.SetActive(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (playerController != null) playerController.enabled = true;
        if (flashlightController != null) flashlightController.enabled = true;
        if (nightClockManager != null) nightClockManager.enabled = true;
        if (pauseMenuManager != null) pauseMenuManager.enabled = true;
        if (introLoreManager != null) introLoreManager.enabled = true;

        // If a valid save slot was chosen, jump straight to that saved task, position & time
        if (loadSlotIndex >= 0 && GameSaveManager.Instance != null && GameSaveManager.Instance.HasSaveInSlot(loadSlotIndex))
        {
            GameSaveManager.Instance.LoadFromSlot(loadSlotIndex);
        }
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void BuildPoppyStyleMenuUI()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("MainMenuCanvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        menuRoot = new GameObject("PoppyMainMenuRoot");
        menuRoot.transform.SetParent(canvas.transform, false);
        SetAnchors(menuRoot.AddComponent<RectTransform>(), Vector2.zero, Vector2.one);

        // 1. TITLE SCREEN
        titleScreenPanel = new GameObject("TitleScreenPanel");
        titleScreenPanel.transform.SetParent(menuRoot.transform, false);
        SetAnchors(titleScreenPanel.AddComponent<RectTransform>(), Vector2.zero, Vector2.one);

        TMP_Text mainLogo = CreateText(titleScreenPanel.transform, "MainLogo", gameMainTitle, 92, TextAlignmentOptions.Center, Color.white);
        mainLogo.fontStyle = FontStyles.Bold;
        Outline logoOutline = mainLogo.gameObject.AddComponent<Outline>();
        logoOutline.effectColor = new Color(0.55f, 0.05f, 0.05f, 1f);
        logoOutline.effectDistance = new Vector2(4f, -4f);
        SetAnchors(mainLogo.rectTransform, new Vector2(0.15f, 0.72f), new Vector2(0.85f, 0.92f));

        TMP_Text subLogo = CreateText(titleScreenPanel.transform, "SubLogo", gameSubTitle, 52, TextAlignmentOptions.Center, new Color(1f, 0.88f, 0.12f));
        subLogo.fontStyle = FontStyles.Bold;
        Outline subOutline = subLogo.gameObject.AddComponent<Outline>();
        subOutline.effectColor = Color.black;
        subOutline.effectDistance = new Vector2(3f, -3f);
        SetAnchors(subLogo.rectTransform, new Vector2(0.25f, 0.62f), new Vector2(0.75f, 0.74f));

        CreateBottomTextButton(titleScreenPanel.transform, "PLAY", new Vector2(0.06f, 0.04f), new Vector2(0.24f, 0.12f), ShowChapterSelect);
        CreateBottomTextButton(titleScreenPanel.transform, "LOAD GAME", new Vector2(0.27f, 0.04f), new Vector2(0.51f, 0.12f), ShowLoadAutosavePopup);
        CreateBottomTextButton(titleScreenPanel.transform, "SETTINGS", new Vector2(0.54f, 0.04f), new Vector2(0.76f, 0.12f), ShowSettings);
        CreateBottomTextButton(titleScreenPanel.transform, "QUIT", new Vector2(0.79f, 0.04f), new Vector2(0.94f, 0.12f), QuitGame);

        // 2. CHAPTER / NIGHT SELECT SCREEN
        chapterSelectPanel = new GameObject("ChapterSelectPanel");
        chapterSelectPanel.transform.SetParent(menuRoot.transform, false);
        SetAnchors(chapterSelectPanel.AddComponent<RectTransform>(), Vector2.zero, Vector2.one);

        GameObject leftShade = new GameObject("LeftVignette");
        leftShade.transform.SetParent(chapterSelectPanel.transform, false);
        leftShade.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.58f);
        SetAnchors(leftShade.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0.48f, 1f));

        TMP_Text chapHeader = CreateText(chapterSelectPanel.transform, "ChapterHeader", chapterTitle, 56, TextAlignmentOptions.MidlineLeft, Color.white);
        chapHeader.fontStyle = FontStyles.Bold;
        SetAnchors(chapHeader.rectTransform, new Vector2(0.05f, 0.78f), new Vector2(0.46f, 0.90f));

        TMP_Text chapSub = CreateText(chapterSelectPanel.transform, "ChapterSub", chapterSubtitle, 30, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.9f, 0.15f));
        chapSub.fontStyle = FontStyles.Bold;
        SetAnchors(chapSub.rectTransform, new Vector2(0.05f, 0.70f), new Vector2(0.46f, 0.78f));

        TMP_Text chapDesc = CreateText(chapterSelectPanel.transform, "ChapterDesc", chapterDescription, 20, TextAlignmentOptions.TopLeft, new Color(0.9f, 0.9f, 0.9f));
        SetAnchors(chapDesc.rectTransform, new Vector2(0.05f, 0.42f), new Vector2(0.44f, 0.67f));

        CreateBottomTextButton(chapterSelectPanel.transform, "NEW GAME", new Vector2(0.05f, 0.28f), new Vector2(0.32f, 0.38f), () => StartGameplay(-1), TextAlignmentOptions.MidlineLeft, 40);
        CreateBottomTextButton(chapterSelectPanel.transform, "LOAD GAME", new Vector2(0.05f, 0.04f), new Vector2(0.30f, 0.12f), ShowLoadAutosavePopup, TextAlignmentOptions.MidlineLeft, 30);
        CreateBottomTextButton(chapterSelectPanel.transform, "MAIN MENU", new Vector2(0.70f, 0.04f), new Vector2(0.95f, 0.12f), ShowTitleScreen, TextAlignmentOptions.MidlineRight, 30);

        chapterSelectPanel.SetActive(false);

        // 3. LOAD AUTOSAVE / SAVE SLOTS MODAL POPUP
        autosaveModalPanel = new GameObject("AutosaveModalBackdrop");
        autosaveModalPanel.transform.SetParent(menuRoot.transform, false);
        autosaveModalPanel.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.78f);
        SetAnchors(autosaveModalPanel.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);

        GameObject modalBox = CreateBorderedBox(
            autosaveModalPanel.transform,
            "AutosaveDialogBox",
            new Vector2(0.22f, 0.12f),
            new Vector2(0.78f, 0.88f),
            new Color(0.04f, 0.04f, 0.05f, 0.98f),
            new Color(1f, 0.92f, 0.15f)
        );

        TMP_Text modalHeader = CreateText(
            modalBox.transform,
            "AutosavePromptText",
            "SELECT A <color=#FFE619>SAVE FILE</color> TO CONTINUE",
            28,
            TextAlignmentOptions.Center,
            Color.white
        );
        modalHeader.fontStyle = FontStyles.Bold;
        SetAnchors(modalHeader.rectTransform, new Vector2(0.06f, 0.85f), new Vector2(0.94f, 0.96f));

        for (int i = 0; i < 4; i++)
        {
            int slotIdx = i;
            float yCenter = 0.73f - (i * 0.165f);
            GameObject slotObj = CreateBorderedBox(
                modalBox.transform,
                "MainMenuLoadSlot_" + i,
                new Vector2(0.08f, yCenter - 0.065f),
                new Vector2(0.92f, yCenter + 0.065f),
                new Color(0.02f, 0.02f, 0.02f, 1f),
                i == 0 ? new Color(0.22f, 0.92f, 0.25f) : Color.white
            );

            TMP_Text txt = CreateText(slotObj.transform, "Label", "", 20, TextAlignmentOptions.Center, Color.white);
            txt.fontStyle = FontStyles.Bold;
            SetAnchors(txt.rectTransform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));
            loadSlotTexts[i] = txt;

            slotObj.AddComponent<Button>().onClick.AddListener(() =>
            {
                if (GameSaveManager.Instance != null && GameSaveManager.Instance.HasSaveInSlot(slotIdx))
                {
                    StartGameplay(slotIdx);
                }
            });
        }

        CreateColoredActionTextButton(
            modalBox.transform,
            "CANCEL",
            new Vector2(0.32f, 0.03f),
            new Vector2(0.68f, 0.14f),
            new Color(0.95f, 0.18f, 0.18f),
            () => autosaveModalPanel.SetActive(false)
        );

        autosaveModalPanel.SetActive(false);

        // 4. SETTINGS PANEL
        settingsPanel = CreateBorderedBox(
            menuRoot.transform,
            "MainMenuSettingsPanel",
            new Vector2(0.24f, 0.05f),
            new Vector2(0.76f, 0.95f),
            new Color(0.04f, 0.04f, 0.05f, 0.97f),
            new Color(1f, 0.92f, 0.15f)
        );

        TMP_Text audioTitle = CreateText(settingsPanel.transform, "AudioTitle", "AUDIO SETTINGS", 30, TextAlignmentOptions.Center, new Color(1f, 0.92f, 0.15f));
        audioTitle.fontStyle = FontStyles.Bold;
        SetAnchors(audioTitle.rectTransform, new Vector2(0.1f, 0.89f), new Vector2(0.9f, 0.97f));

        GameObject audioBox = CreateBorderedBox(settingsPanel.transform, "AudioBox", new Vector2(0.07f, 0.69f), new Vector2(0.93f, 0.88f), new Color(0.02f, 0.02f, 0.02f, 1f), Color.gray);
        musicSlider = CreateSliderRow(audioBox.transform, "MUSIC", 0.68f, 0.75f, val => { });
        soundSlider = CreateSliderRow(audioBox.transform, "SOUND", 0.26f, AudioListener.volume, val => AudioListener.volume = val);

        TMP_Text dispTitle = CreateText(settingsPanel.transform, "DisplayTitle", "DISPLAY SETTINGS", 30, TextAlignmentOptions.Center, Color.white);
        dispTitle.fontStyle = FontStyles.Bold;
        SetAnchors(dispTitle.rectTransform, new Vector2(0.1f, 0.59f), new Vector2(0.9f, 0.67f));

        GameObject dispBox = CreateBorderedBox(settingsPanel.transform, "DisplayBox", new Vector2(0.07f, 0.14f), new Vector2(0.93f, 0.58f), new Color(0.02f, 0.02f, 0.02f, 1f), Color.gray);

        resValueText = CreateCycleRow(dispBox.transform, "RESOLUTION", 0.80f, "1920x1080", () =>
        {
            resIndex = (resIndex + 1) % resolutions.Length;
            Vector2Int r = resolutions[resIndex];
            resValueText.text = r.x + "x" + r.y;
            Screen.SetResolution(r.x, r.y, isFullscreen);
        });

        fpsValueText = CreateCycleRow(dispBox.transform, "FPS", 0.60f, "144", () =>
        {
            fpsIndex = (fpsIndex + 1) % fpsOptions.Length;
            int fps = fpsOptions[fpsIndex];
            fpsValueText.text = fps.ToString();
            Application.targetFrameRate = fps;
        });

        screenValueText = CreateCycleRow(dispBox.transform, "SCREEN", 0.40f, "Fullscreen", () =>
        {
            isFullscreen = !isFullscreen;
            screenValueText.text = isFullscreen ? "Fullscreen" : "Windowed";
            Screen.fullScreen = isFullscreen;
        });

        mouseSpeedSlider = CreateSliderRow(dispBox.transform, "MOUSE SPEED", 0.14f, 0.5f, val =>
        {
            if (playerController != null)
            {
                var field = playerController.GetType().GetField("mouseSensitivity");
                if (field != null && field.FieldType == typeof(float))
                    field.SetValue(playerController, Mathf.Lerp(0.5f, 4.0f, val));
            }
        });

        CreateBoxButton(settingsPanel.transform, "<-", new Vector2(0.07f, 0.03f), new Vector2(0.24f, 0.10f), ShowTitleScreen);
        CreateBoxButton(settingsPanel.transform, "RESET", new Vector2(0.76f, 0.03f), new Vector2(0.93f, 0.10f), () =>
        {
            AudioListener.volume = 1f;
            if (soundSlider != null) soundSlider.value = 1f;
            if (musicSlider != null) musicSlider.value = 0.75f;
            if (mouseSpeedSlider != null) mouseSpeedSlider.value = 0.5f;
            resIndex = 0; fpsIndex = 1; isFullscreen = true;
            resValueText.text = "1920x1080"; fpsValueText.text = "144"; screenValueText.text = "Fullscreen";
            Screen.SetResolution(1920, 1080, true);
            Application.targetFrameRate = 144;
        });

        settingsPanel.SetActive(false);
    }

    void CreateBottomTextButton(Transform parent, string label, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction onClick, TextAlignmentOptions align = TextAlignmentOptions.Center, float fontSize = 32)
    {
        GameObject obj = new GameObject(label + "_MenuBtn");
        obj.transform.SetParent(parent, false);
        SetAnchors(obj.AddComponent<RectTransform>(), min, max);

        TMP_Text txt = obj.AddComponent<TextMeshProUGUI>();
        txt.text = label;
        txt.fontSize = fontSize;
        txt.fontStyle = FontStyles.Bold;
        txt.alignment = align;
        txt.color = Color.white;

        Outline outline = obj.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(2f, -2f);

        Button btn = obj.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 0.92f, 0.15f);
        cb.pressedColor = new Color(1f, 0.7f, 0.1f);
        btn.colors = cb;
        btn.targetGraphic = txt;
        btn.onClick.AddListener(onClick);
    }

    Button CreateColoredActionTextButton(Transform parent, string label, Vector2 min, Vector2 max, Color textColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject obj = new GameObject(label + "_ModalBtn");
        obj.transform.SetParent(parent, false);
        SetAnchors(obj.AddComponent<RectTransform>(), min, max);

        TMP_Text txt = obj.AddComponent<TextMeshProUGUI>();
        txt.text = label;
        txt.fontSize = 36;
        txt.fontStyle = FontStyles.Bold;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = textColor;

        Outline outline = obj.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(2.5f, -2.5f);

        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = txt;
        btn.onClick.AddListener(onClick);
        return btn;
    }

    void CreateBoxButton(Transform parent, string label, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction onClick)
    {
        GameObject box = CreateBorderedBox(parent, label + "_Btn", min, max, new Color(0.02f, 0.02f, 0.02f, 1f), Color.white);
        TMP_Text txt = CreateText(box.transform, "Label", label, 20, TextAlignmentOptions.Center, Color.white);
        txt.fontStyle = FontStyles.Bold;
        SetAnchors(txt.rectTransform, Vector2.zero, Vector2.one);
        box.AddComponent<Button>().onClick.AddListener(onClick);
    }

    Slider CreateSliderRow(Transform parent, string label, float centerY, float initVal, UnityEngine.Events.UnityAction<float> onChanged)
    {
        TMP_Text lbl = CreateText(parent, label + "_Lbl", label, 16, TextAlignmentOptions.MidlineLeft, Color.white);
        lbl.fontStyle = FontStyles.Bold;
        SetAnchors(lbl.rectTransform, new Vector2(0.04f, centerY - 0.12f), new Vector2(0.34f, centerY + 0.12f));

        GameObject sliderObj = new GameObject(label + "_Slider");
        sliderObj.transform.SetParent(parent, false);
        SetAnchors(sliderObj.AddComponent<RectTransform>(), new Vector2(0.36f, centerY - 0.08f), new Vector2(0.94f, centerY + 0.08f));

        GameObject bg = new GameObject("Bg");
        bg.transform.SetParent(sliderObj.transform, false);
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.35f, 0.35f, 0.35f, 1f);
        SetAnchors(bgImg.rectTransform, new Vector2(0f, 0.38f), new Vector2(1f, 0.62f));

        GameObject area = new GameObject("HandleArea");
        area.transform.SetParent(sliderObj.transform, false);
        SetAnchors(area.AddComponent<RectTransform>(), Vector2.zero, Vector2.one);

        GameObject handle = new GameObject("Handle");
        handle.transform.SetParent(area.transform, false);
        Image hImg = handle.AddComponent<Image>();
        hImg.color = Color.white;
        hImg.rectTransform.sizeDelta = new Vector2(14f, 22f);

        Slider s = sliderObj.AddComponent<Slider>();
        s.targetGraphic = hImg;
        s.handleRect = hImg.rectTransform;
        s.value = initVal;
        s.onValueChanged.AddListener(onChanged);
        return s;
    }

    TMP_Text CreateCycleRow(Transform parent, string label, float centerY, string initVal, UnityEngine.Events.UnityAction onClick)
    {
        TMP_Text lbl = CreateText(parent, label + "_Lbl", label, 16, TextAlignmentOptions.MidlineLeft, Color.white);
        lbl.fontStyle = FontStyles.Bold;
        SetAnchors(lbl.rectTransform, new Vector2(0.04f, centerY - 0.08f), new Vector2(0.34f, centerY + 0.08f));

        GameObject box = CreateBorderedBox(parent, label + "_Box", new Vector2(0.36f, centerY - 0.075f), new Vector2(0.94f, centerY + 0.075f), Color.black, Color.white);
        TMP_Text val = CreateText(box.transform, "Val", initVal, 16, TextAlignmentOptions.MidlineLeft, Color.white);
        SetAnchors(val.rectTransform, new Vector2(0.05f, 0f), new Vector2(0.85f, 1f));

        TMP_Text arrow = CreateText(box.transform, "Arrow", "▼", 13, TextAlignmentOptions.MidlineRight, Color.white);
        SetAnchors(arrow.rectTransform, new Vector2(0.85f, 0f), new Vector2(0.96f, 1f));

        box.AddComponent<Button>().onClick.AddListener(onClick);
        return val;
    }

    GameObject CreateBorderedBox(Transform parent, string name, Vector2 min, Vector2 max, Color fill, Color borderColor)
    {
        GameObject box = new GameObject(name);
        box.transform.SetParent(parent, false);
        box.AddComponent<Image>().color = fill;
        Outline outline = box.AddComponent<Outline>();
        outline.effectColor = borderColor;
        outline.effectDistance = new Vector2(2.5f, -2.5f);
        SetAnchors(box.GetComponent<RectTransform>(), min, max);
        return box;
    }

    TMP_Text CreateText(Transform parent, string name, string content, float fontSize, TextAlignmentOptions align, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        tmp.color = color;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}