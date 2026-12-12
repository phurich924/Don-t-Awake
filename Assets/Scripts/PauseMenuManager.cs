using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class PauseMenuManager : MonoBehaviour
{
    public static PauseMenuManager Instance { get; private set; }
    public bool IsPaused { get; private set; } = false;

    [Header("Pause Key")]
    public KeyCode pauseKey = KeyCode.Escape;

    // UI Roots
    private GameObject pauseRoot;
    private GameObject itemDrawer;
    private GameObject saveDrawer;
    private GameObject controlsDrawer;
    private GameObject settingsDrawer;

    // Tab Buttons & Borders for active yellow highlight
    private Outline itemBtnOutline;
    private Outline saveBtnOutline;
    private Outline controlsBtnOutline;
    private Outline settingsBtnOutline;

    // Save Slot UI Labels
    private TMP_Text saveFeedbackText;
    private TMP_Text[] saveSlotButtonTexts = new TMP_Text[4];

    // Inventory Slots
    private List<string> collectedItems = new List<string>();
    private List<TMP_Text> slotLabels = new List<TMP_Text>();
    private List<Image> slotIcons = new List<Image>();
    private TMP_Text itemDetailText;

    // Settings Controls
    private Slider musicSlider;
    private Slider soundSlider;
    private Slider mouseSpeedSlider;
    private TMP_Text resolutionValueText;
    private TMP_Text fpsValueText;
    private TMP_Text screenModeValueText;

    private int resIndex = 0;
    private readonly Vector2Int[] resolutions = new Vector2Int[]
    {
        new Vector2Int(1920, 1080),
        new Vector2Int(1600, 900),
        new Vector2Int(1280, 720)
    };

    private int fpsIndex = 1;
    private readonly int[] fpsOptions = new int[] { 60, 144, 240 };
    private bool isFullscreen = true;

    private MonoBehaviour cachedPlayerController;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        PlayerController pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) cachedPlayerController = pc;

        if (collectedItems.Count == 0)
        {
            collectedItems.Add("Flashlight");
        }

        BuildPauseMenuUI();
        RefreshInventorySlots();
        pauseRoot.SetActive(false);
    }

    void Update()
    {
        if (MainMenuManager.Instance != null && MainMenuManager.Instance.IsInMainMenu)
            return;

        if (Input.GetKeyDown(pauseKey))
        {
            if (IsPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    public void PauseGame()
    {
        if (IsPaused) return;
        IsPaused = true;

        // Automatically save progress to Autosave slot whenever ESC is pressed
        if (GameSaveManager.Instance != null)
        {
            GameSaveManager.Instance.TriggerAutosave();
        }

        Time.timeScale = 0f;
        AudioListener.pause = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (cachedPlayerController != null)
            cachedPlayerController.enabled = false;

        pauseRoot.SetActive(true);
        RefreshSaveSlotsUI();
        OpenDrawer("ITEM");
    }

    public void ResumeGame()
    {
        if (!IsPaused) return;
        IsPaused = false;

        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (cachedPlayerController != null)
            cachedPlayerController.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        pauseRoot.SetActive(false);
    }

    public List<string> GetCollectedItems() => collectedItems;

    public void SetCollectedItems(List<string> items)
    {
        collectedItems = new List<string>(items);
        RefreshInventorySlots();
    }

    public void AddItemToInventory(string itemName)
    {
        if (!collectedItems.Contains(itemName))
        {
            collectedItems.Add(itemName);
            RefreshInventorySlots();
        }
    }

    void OpenDrawer(string tab)
    {
        bool showItem = (tab == "ITEM") && !itemDrawer.activeSelf;
        bool showSave = (tab == "SAVE") && !saveDrawer.activeSelf;
        bool showControls = (tab == "CONTROLS") && !controlsDrawer.activeSelf;
        bool showSettings = (tab == "SETTINGS") && !settingsDrawer.activeSelf;

        itemDrawer.SetActive(showItem);
        saveDrawer.SetActive(showSave);
        controlsDrawer.SetActive(showControls);
        settingsDrawer.SetActive(showSettings);

        if (showSave) RefreshSaveSlotsUI();

        itemBtnOutline.effectColor = showItem ? new Color(1f, 0.9f, 0.15f) : Color.white;
        saveBtnOutline.effectColor = showSave ? new Color(1f, 0.9f, 0.15f) : Color.white;
        controlsBtnOutline.effectColor = showControls ? new Color(1f, 0.9f, 0.15f) : Color.white;
        settingsBtnOutline.effectColor = showSettings ? new Color(1f, 0.9f, 0.15f) : Color.white;
    }

    void RefreshSaveSlotsUI()
    {
        if (GameSaveManager.Instance == null) return;

        for (int i = 0; i < 4; i++)
        {
            if (saveSlotButtonTexts[i] == null) continue;
            string prefix = (i == 0) ? "AUTOSAVE" : $"SAVE SLOT {i}";

            if (GameSaveManager.Instance.HasSaveInSlot(i))
            {
                GameSaveData data = GameSaveManager.Instance.GetSlotData(i);
                saveSlotButtonTexts[i].text = $"{prefix}  [{data.timestamp}]\n<size=15><color=#FFE619>{data.slotTitle}</color></size>";
            }
            else
            {
                saveSlotButtonTexts[i].text = $"{prefix}\n<size=15><color=#888888>EMPTY SLOT</color></size>";
            }
        }
    }

    void RefreshInventorySlots()
    {
        if (slotLabels.Count == 0) return;

        for (int i = 0; i < slotLabels.Count; i++)
        {
            if (i < collectedItems.Count)
            {
                string item = collectedItems[i];
                slotLabels[i].text = item.ToUpper();
                slotIcons[i].color = GetItemBadgeColor(item);
            }
            else
            {
                slotLabels[i].text = "";
                slotIcons[i].color = new Color(0.08f, 0.08f, 0.08f, 1f);
            }
        }
    }

    Color GetItemBadgeColor(string itemName)
    {
        string lower = itemName.ToLower();
        if (lower.Contains("flash")) return new Color(0.95f, 0.82f, 0.2f);
        if (lower.Contains("water")) return new Color(0.25f, 0.72f, 1f);
        if (lower.Contains("battery")) return new Color(0.3f, 0.92f, 0.45f);
        if (lower.Contains("food")) return new Color(0.95f, 0.45f, 0.25f);
        return new Color(0.85f, 0.35f, 0.85f);
    }

    void BuildPauseMenuUI()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("PauseCanvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        pauseRoot = new GameObject("PauseMenuRoot");
        pauseRoot.transform.SetParent(canvas.transform, false);
        RectTransform rootRect = pauseRoot.AddComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        Image dimBg = pauseRoot.AddComponent<Image>();
        dimBg.color = new Color(0f, 0f, 0f, 0.55f);

        // =========================================================
        // 1. LEFT SIDEBAR (PAUSED + Vertical Buttons)
        // =========================================================
        GameObject leftBar = CreatePanel(
            pauseRoot.transform,
            "LeftPauseSidebar",
            new Vector2(0f, 0f),
            new Vector2(0.24f, 1f),
            new Color(0.04f, 0.04f, 0.05f, 0.96f),
            Color.white
        );

        TMP_Text pausedTitle = CreateText(
            leftBar.transform,
            "PausedTitle",
            "PAUSED",
            40,
            TextAlignmentOptions.Center,
            new Color(1f, 0.92f, 0.12f)
        );
        pausedTitle.fontStyle = FontStyles.Bold;
        SetAnchors(pausedTitle.rectTransform, new Vector2(0.08f, 0.87f), new Vector2(0.92f, 0.97f));

        itemBtnOutline = CreateSidebarButton(leftBar.transform, "ITEM", 0.78f, () => OpenDrawer("ITEM"));
        saveBtnOutline = CreateSidebarButton(leftBar.transform, "SAVE GAME", 0.67f, () => OpenDrawer("SAVE"));
        controlsBtnOutline = CreateSidebarButton(leftBar.transform, "CONTROLS", 0.56f, () => OpenDrawer("CONTROLS"));
        settingsBtnOutline = CreateSidebarButton(leftBar.transform, "SETTINGS", 0.45f, () => OpenDrawer("SETTINGS"));
        CreateSidebarButton(leftBar.transform, "RESUME", 0.34f, ResumeGame);
        CreateSidebarButton(leftBar.transform, "TITLE SCREEN", 0.23f, () =>
        {
            if (GameSaveManager.Instance != null) GameSaveManager.Instance.TriggerAutosave();
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        });
        CreateSidebarButton(leftBar.transform, "QUIT GAME", 0.12f, () =>
        {
            if (GameSaveManager.Instance != null) GameSaveManager.Instance.TriggerAutosave();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });

        // =========================================================
        // 2. VERTICAL ITEM INVENTORY COLUMN
        // =========================================================
        itemDrawer = CreatePanel(
            pauseRoot.transform,
            "ItemVerticalDrawer",
            new Vector2(0.255f, 0.06f),
            new Vector2(0.345f, 0.94f),
            new Color(0.05f, 0.05f, 0.06f, 0.95f),
            Color.white
        );

        slotLabels.Clear();
        slotIcons.Clear();
        int slotCount = 6;
        float slotHeight = 1f / slotCount;

        for (int i = 0; i < slotCount; i++)
        {
            int slotIndex = i;
            float top = 1f - (i * slotHeight);
            float bottom = top - slotHeight;

            GameObject slotBox = CreatePanel(
                itemDrawer.transform,
                "ItemSlot_" + i,
                new Vector2(0.08f, bottom + 0.012f),
                new Vector2(0.92f, top - 0.012f),
                new Color(0.02f, 0.02f, 0.02f, 1f),
                new Color(0.45f, 0.45f, 0.45f)
            );

            GameObject iconObj = new GameObject("IconBadge");
            iconObj.transform.SetParent(slotBox.transform, false);
            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.color = new Color(0.08f, 0.08f, 0.08f, 1f);
            SetAnchors(iconImg.rectTransform, new Vector2(0.25f, 0.34f), new Vector2(0.75f, 0.80f));
            slotIcons.Add(iconImg);

            TMP_Text label = CreateText(
                slotBox.transform,
                "SlotLabel",
                "",
                12,
                TextAlignmentOptions.Center,
                Color.white
            );
            label.fontStyle = FontStyles.Bold;
            SetAnchors(label.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.32f));
            slotLabels.Add(label);

            Button slotBtn = slotBox.AddComponent<Button>();
            slotBtn.onClick.AddListener(() =>
            {
                if (slotIndex < collectedItems.Count && itemDetailText != null)
                    itemDetailText.text = "EQUIPPED / COLLECTED:\n" + collectedItems[slotIndex];
            });
        }

        GameObject detailBox = CreatePanel(
            itemDrawer.transform,
            "ItemDetailBox",
            new Vector2(1.06f, 0.78f),
            new Vector2(2.85f, 0.96f),
            new Color(0.04f, 0.04f, 0.05f, 0.92f),
            Color.white
        );
        itemDetailText = CreateText(
            detailBox.transform,
            "ItemDetailText",
            "GAME AUTOSAVED\nSELECT AN ITEM SLOT",
            16,
            TextAlignmentOptions.MidlineLeft,
            Color.white
        );
        SetAnchors(itemDetailText.rectTransform, new Vector2(0.08f, 0.1f), new Vector2(0.92f, 0.9f));

        // =========================================================
        // 3. SAVE SLOTS DRAWER (Autosave + 3 Manual Slots)
        // =========================================================
        saveDrawer = CreatePanel(
            pauseRoot.transform,
            "SaveSlotsDrawer",
            new Vector2(0.26f, 0.10f),
            new Vector2(0.68f, 0.90f),
            new Color(0.04f, 0.04f, 0.05f, 0.97f),
            new Color(1f, 0.9f, 0.15f)
        );

        TMP_Text saveHeader = CreateText(saveDrawer.transform, "SaveHeader", "SAVE PROGRESS", 30, TextAlignmentOptions.Center, new Color(1f, 0.92f, 0.12f));
        saveHeader.fontStyle = FontStyles.Bold;
        SetAnchors(saveHeader.rectTransform, new Vector2(0.08f, 0.86f), new Vector2(0.92f, 0.96f));

        saveFeedbackText = CreateText(saveDrawer.transform, "SaveFeedback", "Autosave updates automatically on pause & quit.", 16, TextAlignmentOptions.Center, new Color(0.45f, 1f, 0.55f));
        SetAnchors(saveFeedbackText.rectTransform, new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.85f));

        for (int s = 0; s < 4; s++)
        {
            int slotIndex = s;
            float yCenter = 0.67f - (s * 0.17f);
            GameObject slotBtnObj = CreatePanel(
                saveDrawer.transform,
                "SaveSlotBtn_" + s,
                new Vector2(0.08f, yCenter - 0.068f),
                new Vector2(0.92f, yCenter + 0.068f),
                new Color(0.02f, 0.02f, 0.02f, 1f),
                s == 0 ? new Color(0.45f, 1f, 0.55f) : Color.white
            );

            TMP_Text sTxt = CreateText(slotBtnObj.transform, "SlotText", "", 19, TextAlignmentOptions.Center, Color.white);
            sTxt.fontStyle = FontStyles.Bold;
            SetAnchors(sTxt.rectTransform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));
            saveSlotButtonTexts[s] = sTxt;

            Button btn = slotBtnObj.AddComponent<Button>();
            btn.onClick.AddListener(() =>
            {
                if (GameSaveManager.Instance != null)
                {
                    GameSaveManager.Instance.SaveToSlot(slotIndex);
                    RefreshSaveSlotsUI();
                    saveFeedbackText.text = slotIndex == 0
                        ? "AUTOSAVE UPDATED!"
                        : $"SAVED TO SLOT {slotIndex}!";
                }
            });
        }

        saveDrawer.SetActive(false);

        // =========================================================
        // 4. CONTROLS DRAWER
        // =========================================================
        controlsDrawer = CreatePanel(
            pauseRoot.transform,
            "ControlsDrawer",
            new Vector2(0.26f, 0.12f),
            new Vector2(0.66f, 0.88f),
            new Color(0.04f, 0.04f, 0.05f, 0.96f),
            new Color(1f, 0.9f, 0.15f)
        );

        TMP_Text ctrlHeader = CreateText(controlsDrawer.transform, "CtrlHeader", "CONTROLS", 30, TextAlignmentOptions.Center, new Color(1f, 0.92f, 0.12f));
        ctrlHeader.fontStyle = FontStyles.Bold;
        SetAnchors(ctrlHeader.rectTransform, new Vector2(0.1f, 0.84f), new Vector2(0.9f, 0.95f));

        TMP_Text ctrlBody = CreateText(
            controlsDrawer.transform,
            "CtrlBody",
            "W A S D   —   Move\n\n" +
            "MOUSE   —   Look Around\n\n" +
            "F   —   Toggle Flashlight\n\n" +
            "E   —   Open Door / Hide in Closet / Grab Item\n\n" +
            "ESC   —   Pause & Autosave Game",
            21,
            TextAlignmentOptions.MidlineLeft,
            Color.white
        );
        SetAnchors(ctrlBody.rectTransform, new Vector2(0.10f, 0.18f), new Vector2(0.90f, 0.80f));
        controlsDrawer.SetActive(false);

        // =========================================================
        // 5. SETTINGS DRAWER
        // =========================================================
        settingsDrawer = CreatePanel(
            pauseRoot.transform,
            "SettingsDrawer",
            new Vector2(0.26f, 0.06f),
            new Vector2(0.72f, 0.94f),
            new Color(0.04f, 0.04f, 0.05f, 0.97f),
            new Color(1f, 0.9f, 0.15f)
        );

        TMP_Text audioHeader = CreateText(settingsDrawer.transform, "AudioHeader", "AUDIO SETTINGS", 28, TextAlignmentOptions.Center, new Color(1f, 0.92f, 0.12f));
        audioHeader.fontStyle = FontStyles.Bold;
        SetAnchors(audioHeader.rectTransform, new Vector2(0.1f, 0.89f), new Vector2(0.9f, 0.97f));

        GameObject audioBox = CreatePanel(settingsDrawer.transform, "AudioBox", new Vector2(0.07f, 0.68f), new Vector2(0.93f, 0.88f), new Color(0.02f, 0.02f, 0.03f, 0.95f), Color.gray);
        musicSlider = CreateLabeledSlider(audioBox.transform, "MUSIC", 0.68f, 0.75f, val => { });
        soundSlider = CreateLabeledSlider(audioBox.transform, "SOUND", 0.25f, AudioListener.volume, val => AudioListener.volume = val);

        TMP_Text displayHeader = CreateText(settingsDrawer.transform, "DisplayHeader", "DISPLAY SETTINGS", 28, TextAlignmentOptions.Center, Color.white);
        displayHeader.fontStyle = FontStyles.Bold;
        SetAnchors(displayHeader.rectTransform, new Vector2(0.1f, 0.58f), new Vector2(0.9f, 0.66f));

        GameObject displayBox = CreatePanel(settingsDrawer.transform, "DisplayBox", new Vector2(0.07f, 0.13f), new Vector2(0.93f, 0.57f), new Color(0.02f, 0.02f, 0.03f, 0.95f), Color.gray);

        resolutionValueText = CreateCycleRow(displayBox.transform, "RESOLUTION", 0.80f, "1920x1080", () =>
        {
            resIndex = (resIndex + 1) % resolutions.Length;
            Vector2Int r = resolutions[resIndex];
            resolutionValueText.text = r.x + "x" + r.y;
            Screen.SetResolution(r.x, r.y, isFullscreen);
        });

        fpsValueText = CreateCycleRow(displayBox.transform, "FPS", 0.60f, "144", () =>
        {
            fpsIndex = (fpsIndex + 1) % fpsOptions.Length;
            int targetFps = fpsOptions[fpsIndex];
            fpsValueText.text = targetFps.ToString();
            Application.targetFrameRate = targetFps;
        });

        screenModeValueText = CreateCycleRow(displayBox.transform, "SCREEN", 0.40f, "Fullscreen", () =>
        {
            isFullscreen = !isFullscreen;
            screenModeValueText.text = isFullscreen ? "Fullscreen" : "Windowed";
            Screen.fullScreen = isFullscreen;
        });

        mouseSpeedSlider = CreateLabeledSlider(displayBox.transform, "MOUSE SPEED", 0.14f, 0.5f, val =>
        {
            ApplyMouseSensitivity(Mathf.Lerp(0.5f, 4.0f, val));
        });

        CreateActionBoxButton(settingsDrawer.transform, "<-", new Vector2(0.07f, 0.03f), new Vector2(0.24f, 0.10f), () => OpenDrawer("ITEM"));
        CreateActionBoxButton(settingsDrawer.transform, "RESET", new Vector2(0.76f, 0.03f), new Vector2(0.93f, 0.10f), ResetSettingsToDefault);

        settingsDrawer.SetActive(false);
    }

    void ResetSettingsToDefault()
    {
        if (musicSlider != null) musicSlider.value = 0.75f;
        if (soundSlider != null) soundSlider.value = 1.0f;
        if (mouseSpeedSlider != null) mouseSpeedSlider.value = 0.5f;

        AudioListener.volume = 1.0f;
        resIndex = 0;
        fpsIndex = 1;
        isFullscreen = true;

        if (resolutionValueText != null) resolutionValueText.text = "1920x1080";
        if (fpsValueText != null) fpsValueText.text = "144";
        if (screenModeValueText != null) screenModeValueText.text = "Fullscreen";

        Screen.SetResolution(1920, 1080, true);
        Application.targetFrameRate = 144;
    }

    void ApplyMouseSensitivity(float newSens)
    {
        if (cachedPlayerController == null) return;
        var type = cachedPlayerController.GetType();
        string[] candidateFields = { "mouseSensitivity", "lookSpeed", "sensitivity", "lookSensitivity" };
        foreach (string fieldName in candidateFields)
        {
            var field = type.GetField(fieldName);
            if (field != null && field.FieldType == typeof(float))
            {
                field.SetValue(cachedPlayerController, newSens);
                break;
            }
        }
    }

    Outline CreateSidebarButton(Transform parent, string label, float centerY, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = CreatePanel(
            parent,
            label + "_Btn",
            new Vector2(0.08f, centerY - 0.042f),
            new Vector2(0.92f, centerY + 0.042f),
            new Color(0.02f, 0.02f, 0.02f, 1f),
            Color.white
        );

        TMP_Text txt = CreateText(btnObj.transform, "Text", label, 21, TextAlignmentOptions.Center, Color.white);
        txt.fontStyle = FontStyles.Bold;
        SetAnchors(txt.rectTransform, Vector2.zero, Vector2.one);

        Button btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(onClick);

        return btnObj.GetComponent<Outline>();
    }

    void CreateActionBoxButton(Transform parent, string label, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = CreatePanel(parent, label + "_Btn", min, max, new Color(0.02f, 0.02f, 0.02f, 1f), Color.white);
        TMP_Text txt = CreateText(btnObj.transform, "Text", label, 20, TextAlignmentOptions.Center, Color.white);
        txt.fontStyle = FontStyles.Bold;
        SetAnchors(txt.rectTransform, Vector2.zero, Vector2.one);

        Button btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
    }

    Slider CreateLabeledSlider(Transform parent, string label, float centerY, float initialValue, UnityEngine.Events.UnityAction<float> onValueChanged)
    {
        TMP_Text lbl = CreateText(parent, label + "_Lbl", label, 16, TextAlignmentOptions.MidlineLeft, Color.white);
        lbl.fontStyle = FontStyles.Bold;
        SetAnchors(lbl.rectTransform, new Vector2(0.04f, centerY - 0.12f), new Vector2(0.34f, centerY + 0.12f));

        GameObject sliderObj = new GameObject(label + "_Slider");
        sliderObj.transform.SetParent(parent, false);
        RectTransform sRect = sliderObj.AddComponent<RectTransform>();
        SetAnchors(sRect, new Vector2(0.36f, centerY - 0.08f), new Vector2(0.94f, centerY + 0.08f));

        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(sliderObj.transform, false);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.35f, 0.35f, 0.35f, 1f);
        SetAnchors(bgImg.rectTransform, new Vector2(0f, 0.38f), new Vector2(1f, 0.62f));

        GameObject handleArea = new GameObject("HandleSlideArea");
        handleArea.transform.SetParent(sliderObj.transform, false);
        SetAnchors(handleArea.AddComponent<RectTransform>(), Vector2.zero, Vector2.one);

        GameObject handleObj = new GameObject("Handle");
        handleObj.transform.SetParent(handleArea.transform, false);
        Image handleImg = handleObj.AddComponent<Image>();
        handleImg.color = Color.white;
        RectTransform hRect = handleImg.rectTransform;
        hRect.sizeDelta = new Vector2(14f, 22f);

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.targetGraphic = handleImg;
        slider.handleRect = hRect;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = initialValue;
        slider.onValueChanged.AddListener(onValueChanged);

        return slider;
    }

    TMP_Text CreateCycleRow(Transform parent, string label, float centerY, string initialVal, UnityEngine.Events.UnityAction onCycleClick)
    {
        TMP_Text lbl = CreateText(parent, label + "_Lbl", label, 16, TextAlignmentOptions.MidlineLeft, Color.white);
        lbl.fontStyle = FontStyles.Bold;
        SetAnchors(lbl.rectTransform, new Vector2(0.04f, centerY - 0.08f), new Vector2(0.34f, centerY + 0.08f));

        GameObject box = CreateBorderedBox(
            parent,
            label + "_DropdownBox",
            new Vector2(0.36f, centerY - 0.075f),
            new Vector2(0.94f, centerY + 0.075f),
            new Color(0.01f, 0.01f, 0.01f, 1f),
            Color.white
        );

        TMP_Text valText = CreateText(box.transform, "ValueText", initialVal, 16, TextAlignmentOptions.MidlineLeft, Color.white);
        SetAnchors(valText.rectTransform, new Vector2(0.05f, 0f), new Vector2(0.85f, 1f));

        TMP_Text arrow = CreateText(box.transform, "Arrow", "▼", 13, TextAlignmentOptions.MidlineRight, Color.white);
        SetAnchors(arrow.rectTransform, new Vector2(0.85f, 0f), new Vector2(0.96f, 1f));

        Button btn = box.AddComponent<Button>();
        btn.onClick.AddListener(onCycleClick);

        return valText;
    }

    GameObject CreateBorderedBox(Transform parent, string name, Vector2 min, Vector2 max, Color fill, Color borderColor)
    {
        GameObject box = new GameObject(name);
        box.transform.SetParent(parent, false);

        Image img = box.AddComponent<Image>();
        img.color = fill;

        Outline outline = box.AddComponent<Outline>();
        outline.effectColor = borderColor;
        outline.effectDistance = new Vector2(2f, -2f);

        SetAnchors(box.GetComponent<RectTransform>(), min, max);
        return box;
    }

    GameObject CreatePanel(Transform parent, string name, Vector2 min, Vector2 max, Color fill, Color borderColor)
    {
        return CreateBorderedBox(parent, name, min, max, fill, borderColor);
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