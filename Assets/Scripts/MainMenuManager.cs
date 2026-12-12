using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class MainMenuManager : MonoBehaviour
{
    public static MainMenuManager Instance { get; private set; }
    public bool IsInMainMenu { get; private set; } = true;

    [Serializable]
    public struct DeveloperCreditEntry
    {
        public string developerName;
        public string roleOrResponsibility;
        [TextArea(1, 3)]
        public string whatTheyDid;
    }

    [Header("Game Title & Chapter Text")]
    public string gameMainTitle = "DON'T";
    public string gameSubTitle = "AWAKE";
    public string chapterTitle = "NIGHT 01";
    public string chapterSubtitle = "'HOME ALONE'";
    [TextArea]
    public string chapterDescription = "With Mom stuck covering the night shift until 6:00 AM, the house feels completely different in the dark while you try to stay awake and survive the night.";

    [Header("Menu Font & Size Customization")]
    [Tooltip("Optional custom TMP Font Asset for main titles (leave empty to use default).")]
    public TMP_FontAsset titleFont;
    [Tooltip("Optional custom TMP Font Asset for buttons, descriptions & menus (leave empty to use default).")]
    public TMP_FontAsset bodyAndButtonFont;

    [Space(6)]
    public float mainTitleFontSize = 84f;
    public float subTitleFontSize = 44f;
    public float playButtonFontSize = 34f;
    public float mainMenuSecondaryButtonFontSize = 26f;

    [Space(6)]
    public float chapterHeaderFontSize = 58f;
    public float chapterSubtitleFontSize = 32f;
    public float chapterDescriptionFontSize = 20f;
    public float newGameButtonFontSize = 28f;
    public float loadGameButtonFontSize = 28f;
    public float backToMenuButtonFontSize = 26f;

    [Space(6)]
    public float settingsSectionHeaderFontSize = 38f;
    public float settingsRowLabelFontSize = 28f;
    public float settingsValueFontSize = 28f;
    public float settingsBottomButtonFontSize = 30f;

    [Space(6)]
    public float creditsHeaderFontSize = 46f;
    public float creditsBodyFontSize = 22f;

    [Header("Main Menu Music")]
    public AudioClip mainMenuMusicClip;
    [Range(0f, 1f)]
    public float mainMenuMusicVolume = 0.45f;
    public float musicFadeOutDuration = 0.8f;

    [Header("Credits Screen Settings")]
    public string creditsHeading = "CREDITS";
    public string creditsFooterNote = "MADE WITH UNITY";
    public List<DeveloperCreditEntry> developerCredits = new List<DeveloperCreditEntry>
    {
        new DeveloperCreditEntry
        {
            developerName = "Phurich Ongmali",
            roleOrResponsibility = "Lead Developer & 3D / Systems",
            whatTheyDid = "Gameplay systems, save & menu UI, closet hiding, AI & level layout"
        },
        new DeveloperCreditEntry
        {
            developerName = "Teammate 02",
            roleOrResponsibility = "Gameplay / Level & Systems",
            whatTheyDid = "Tasks, doors, props & horror pacing"
        },
        new DeveloperCreditEntry
        {
            developerName = "Teammate 03",
            roleOrResponsibility = "Audio / Visuals & Polish",
            whatTheyDid = "Sound effects, lighting & playtesting"
        }
    };

    [Header("Live 3D Menu Camera")]
    public Transform titleCameraView;
    public Transform chapterCameraView;
    public float cameraPanSpeed = 2.4f;
    public bool addAtmosphericMenuLight = true;

    private PlayerController playerController;
    private FlashlightController flashlightController;
    private IntroLoreManager introLoreManager;
    private NightClockManager nightClockManager;
    private PauseMenuManager pauseMenuManager;
    private Camera playerCamera;
    private Camera menuCamera;
    private Light menuAtmosphereLight;
    private GameObject clockTimerUI;

    // Menu Music & Soft Mechanical UI Audio
    private AudioSource menuMusicSource;
    private AudioSource uiAudioSource;
    private AudioClip softHoverClip;
    private AudioClip softClickClip;
    private Coroutine musicFadeRoutine;

    // Menu UI Panels & Cached Text References for Live Inspector Tweaks
    private GameObject menuRoot;
    private GameObject titleScreenPanel;
    private GameObject chapterSelectPanel;
    private GameObject settingsPanel;
    private GameObject creditsPanel;
    private GameObject autosaveModalPanel;

    private TMP_Text mainLogoText;
    private TMP_Text subLogoText;
    private TMP_Text playBtnText;
    private TMP_Text titleLoadBtnText;
    private TMP_Text settingsBtnText;
    private TMP_Text creditsBtnText;
    private TMP_Text quitBtnText;

    private TMP_Text chapHeaderText;
    private TMP_Text chapSubText;
    private TMP_Text chapDescText;
    private TMP_Text newGameBtnText;
    private TMP_Text chapterLoadBtnText;
    private TMP_Text chapterBackBtnText;

    // Settings Cached Texts
    private TMP_Text settingsAudioHeaderText;
    private TMP_Text settingsDisplayHeaderText;
    private readonly List<TMP_Text> settingsRowLabelTexts = new List<TMP_Text>();
    private TMP_Text settingsBackBtnText;
    private TMP_Text settingsResetBtnText;

    private TMP_Text credHeaderText;
    private TMP_Text creditsListText;
    private TMP_Text credFooterText;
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

        SetupMenuAudio();
        SetupLiveMenuCamera();
        BuildPoppyStyleMenuUI();
        ApplyFontCustomization();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        ShowTitleScreen();
    }

    void OnValidate()
    {
        if (Application.isPlaying && menuRoot != null)
        {
            ApplyFontCustomization();
        }
    }

    public void ApplyFontCustomization()
    {
        if (menuRoot == null) return;

        // Apply body/button font across all menu TMP_Text elements first
        if (bodyAndButtonFont != null)
        {
            TMP_Text[] allTexts = menuRoot.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text t in allTexts)
            {
                if (t != null) t.font = bodyAndButtonFont;
            }
        }

        // Apply title font to headline texts if assigned
        TMP_FontAsset effectiveTitleFont = titleFont != null ? titleFont : bodyAndButtonFont;
        if (effectiveTitleFont != null)
        {
            if (mainLogoText != null) mainLogoText.font = effectiveTitleFont;
            if (subLogoText != null) subLogoText.font = effectiveTitleFont;
            if (chapHeaderText != null) chapHeaderText.font = effectiveTitleFont;
            if (chapSubText != null) chapSubText.font = effectiveTitleFont;
            if (credHeaderText != null) credHeaderText.font = effectiveTitleFont;
            if (settingsAudioHeaderText != null) settingsAudioHeaderText.font = effectiveTitleFont;
            if (settingsDisplayHeaderText != null) settingsDisplayHeaderText.font = effectiveTitleFont;
        }

        // Sync text content & individual font sizes from Inspector
        if (mainLogoText != null)
        {
            mainLogoText.text = gameMainTitle;
            mainLogoText.fontSize = mainTitleFontSize;
        }
        if (subLogoText != null)
        {
            subLogoText.text = gameSubTitle;
            subLogoText.fontSize = subTitleFontSize;
        }

        if (playBtnText != null) playBtnText.fontSize = playButtonFontSize;
        if (titleLoadBtnText != null) titleLoadBtnText.fontSize = mainMenuSecondaryButtonFontSize;
        if (settingsBtnText != null) settingsBtnText.fontSize = mainMenuSecondaryButtonFontSize;
        if (creditsBtnText != null) creditsBtnText.fontSize = mainMenuSecondaryButtonFontSize;
        if (quitBtnText != null) quitBtnText.fontSize = mainMenuSecondaryButtonFontSize;

        if (chapHeaderText != null)
        {
            chapHeaderText.text = chapterTitle;
            chapHeaderText.fontSize = chapterHeaderFontSize;
        }
        if (chapSubText != null)
        {
            chapSubText.text = chapterSubtitle;
            chapSubText.fontSize = chapterSubtitleFontSize;
        }
        if (chapDescText != null)
        {
            chapDescText.text = chapterDescription;
            chapDescText.fontSize = chapterDescriptionFontSize;
        }

        if (newGameBtnText != null) newGameBtnText.fontSize = newGameButtonFontSize;
        if (chapterLoadBtnText != null) chapterLoadBtnText.fontSize = loadGameButtonFontSize;
        if (chapterBackBtnText != null) chapterBackBtnText.fontSize = backToMenuButtonFontSize;

        // Settings sizes
        if (settingsAudioHeaderText != null) settingsAudioHeaderText.fontSize = settingsSectionHeaderFontSize;
        if (settingsDisplayHeaderText != null) settingsDisplayHeaderText.fontSize = settingsSectionHeaderFontSize;
        foreach (TMP_Text rowLbl in settingsRowLabelTexts)
        {
            if (rowLbl != null) rowLbl.fontSize = settingsRowLabelFontSize;
        }
        if (resValueText != null) resValueText.fontSize = settingsValueFontSize;
        if (fpsValueText != null) fpsValueText.fontSize = settingsValueFontSize;
        if (screenValueText != null) screenValueText.fontSize = settingsValueFontSize;
        if (settingsBackBtnText != null) settingsBackBtnText.fontSize = settingsBottomButtonFontSize;
        if (settingsResetBtnText != null) settingsResetBtnText.fontSize = settingsBottomButtonFontSize;

        if (credHeaderText != null)
        {
            credHeaderText.text = creditsHeading;
            credHeaderText.fontSize = creditsHeaderFontSize;
        }
        if (creditsListText != null) creditsListText.fontSize = creditsBodyFontSize;
        if (credFooterText != null) credFooterText.text = creditsFooterNote;
    }

    void SetupMenuAudio()
    {
        uiAudioSource = gameObject.AddComponent<AudioSource>();
        uiAudioSource.spatialBlend = 0f;
        softHoverClip = CreateSoftMechanicalTick(190f, 0.022f, 0.08f);
        softClickClip = CreateSoftMechanicalTick(125f, 0.045f, 0.14f);

        menuMusicSource = gameObject.AddComponent<AudioSource>();
        menuMusicSource.spatialBlend = 0f;
        menuMusicSource.loop = true;
        menuMusicSource.playOnAwake = false;

        if (mainMenuMusicClip != null)
        {
            menuMusicSource.clip = mainMenuMusicClip;
            menuMusicSource.volume = mainMenuMusicVolume;
            menuMusicSource.Play();
        }
    }

    void SetupLiveMenuCamera()
    {
        GameObject camObj = new GameObject("LiveMenuCamera");
        menuCamera = camObj.AddComponent<Camera>();
        menuCamera.clearFlags = CameraClearFlags.SolidColor;
        menuCamera.backgroundColor = new Color(0.03f, 0.05f, 0.06f);
        menuCamera.fieldOfView = 55f;

        if (playerCamera != null) playerCamera.enabled = false;

        Vector3 basePos = playerController != null ? playerController.transform.position : Vector3.zero;

        if (titleCameraView == null)
        {
            GameObject t1 = new GameObject("TitleCamAnchor");
            t1.transform.position = basePos + new Vector3(-2.2f, 1.9f, -3.2f);
            t1.transform.LookAt(basePos + Vector3.up * 1.0f);
            titleCameraView = t1.transform;
        }

        if (chapterCameraView == null)
        {
            GameObject t2 = new GameObject("ChapterCamAnchor");
            t2.transform.position = basePos + new Vector3(2.4f, 1.5f, -2.0f);
            t2.transform.LookAt(basePos + Vector3.up * 0.9f);
            chapterCameraView = t2.transform;
        }

        if (addAtmosphericMenuLight)
        {
            GameObject lightObj = new GameObject("MenuMoodLight");
            lightObj.transform.SetParent(camObj.transform, false);
            lightObj.transform.localPosition = new Vector3(0.3f, 0.5f, 1.0f);
            menuAtmosphereLight = lightObj.AddComponent<Light>();
            menuAtmosphereLight.type = LightType.Point;
            menuAtmosphereLight.color = new Color(0.55f, 0.82f, 0.85f);
            menuAtmosphereLight.range = 16f;
            menuAtmosphereLight.intensity = 1.6f;
        }

        menuCamera.transform.position = titleCameraView.position;
        menuCamera.transform.rotation = titleCameraView.rotation;
        activeCamTarget = titleCameraView;
    }

    void Update()
    {
        if (!IsInMainMenu) return;

        if (menuCamera != null && activeCamTarget != null)
        {
            float swayX = Mathf.Sin(Time.time * 0.75f) * 0.06f;
            float swayY = Mathf.Cos(Time.time * 1.05f) * 0.04f;
            Vector3 targetPos = activeCamTarget.position + activeCamTarget.right * swayX + activeCamTarget.up * swayY;

            menuCamera.transform.position = Vector3.Lerp(
                menuCamera.transform.position,
                targetPos,
                Time.deltaTime * cameraPanSpeed
            );

            Quaternion swayRot = activeCamTarget.rotation * Quaternion.Euler(swayY * 10f, swayX * 12f, 0f);
            menuCamera.transform.rotation = Quaternion.Slerp(
                menuCamera.transform.rotation,
                swayRot,
                Time.deltaTime * cameraPanSpeed
            );
        }
    }

    // =========================================================
    // SCREEN NAVIGATION
    // =========================================================
    public void ShowTitleScreen()
    {
        PlayClickSound();
        titleScreenPanel.SetActive(true);
        chapterSelectPanel.SetActive(false);
        settingsPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(false);
        autosaveModalPanel.SetActive(false);
        activeCamTarget = titleCameraView;
    }

    public void ShowChapterSelect()
    {
        PlayClickSound();
        titleScreenPanel.SetActive(false);
        chapterSelectPanel.SetActive(true);
        settingsPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(false);
        autosaveModalPanel.SetActive(false);
        activeCamTarget = chapterCameraView;
    }

    public void ShowSettings()
    {
        PlayClickSound();
        titleScreenPanel.SetActive(false);
        chapterSelectPanel.SetActive(false);
        settingsPanel.SetActive(true);
        if (creditsPanel != null) creditsPanel.SetActive(false);
        autosaveModalPanel.SetActive(false);
    }

    public void ShowCredits()
    {
        PlayClickSound();
        RefreshCreditsDisplay();
        titleScreenPanel.SetActive(false);
        chapterSelectPanel.SetActive(false);
        settingsPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(true);
        autosaveModalPanel.SetActive(false);
    }

    public void RefreshCreditsDisplay()
    {
        if (creditsListText == null) return;

        if (developerCredits == null || developerCredits.Count == 0)
        {
            creditsListText.text = "<color=#FFD93B>DEVELOPERS</color>\nNo credit entries added yet.";
            return;
        }

        int nameSize = Mathf.RoundToInt(creditsBodyFontSize * 1.18f);
        int roleSize = Mathf.RoundToInt(creditsBodyFontSize * 0.78f);
        int dutySize = Mathf.RoundToInt(creditsBodyFontSize * 0.85f);

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < developerCredits.Count; i++)
        {
            DeveloperCreditEntry entry = developerCredits[i];
            string devName = string.IsNullOrWhiteSpace(entry.developerName) ? $"DEVELOPER {i + 1}" : entry.developerName.Trim();
            string role = string.IsNullOrWhiteSpace(entry.roleOrResponsibility) ? "" : entry.roleOrResponsibility.Trim();
            string duties = string.IsNullOrWhiteSpace(entry.whatTheyDid) ? "" : entry.whatTheyDid.Trim();

            sb.Append($"<size={nameSize}><color=#FFD93B>{devName.ToUpper()}</color></size>");
            if (!string.IsNullOrEmpty(role))
            {
                sb.Append($"  <size={roleSize}><color=#B8C4CC>— {role}</color></size>");
            }
            sb.Append("\n");

            if (!string.IsNullOrEmpty(duties))
            {
                sb.Append($"<size={dutySize}><color=#F0F0F0>{duties}</color></size>\n");
            }

            if (i < developerCredits.Count - 1)
            {
                sb.Append("\n");
            }
        }

        creditsListText.text = sb.ToString();
    }

    public void ShowLoadAutosavePopup()
    {
        PlayClickSound();
        RefreshMainMenuLoadSlots();
        autosaveModalPanel.SetActive(true);
    }

    void RefreshMainMenuLoadSlots()
    {
        if (GameSaveManager.Instance == null) return;

        for (int i = 0; i < 4; i++)
        {
            if (loadSlotTexts[i] == null) continue;
            string prefix = (i == 0) ? "LOAD LAST AUTOSAVE" : $"SAVE SLOT {i}";

            if (GameSaveManager.Instance.HasSaveInSlot(i))
            {
                GameSaveData data = GameSaveManager.Instance.GetSlotData(i);
                loadSlotTexts[i].text = $"{prefix}  [{data.timestamp}]\n<size=17><color=#FFD84D>{data.slotTitle}</color></size>";
            }
            else
            {
                loadSlotTexts[i].text = $"{prefix}\n<size=17><color=#888888>EMPTY</color></size>";
            }
        }
    }

    public void StartGameplay(int loadSlotIndex)
    {
        PlayClickSound();
        IsInMainMenu = false;

        if (menuMusicSource != null && menuMusicSource.isPlaying)
        {
            if (musicFadeRoutine != null) StopCoroutine(musicFadeRoutine);
            musicFadeRoutine = StartCoroutine(FadeOutAndStopMusic(musicFadeOutDuration));
        }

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

        if (loadSlotIndex >= 0 && GameSaveManager.Instance != null && GameSaveManager.Instance.HasSaveInSlot(loadSlotIndex))
        {
            GameSaveManager.Instance.LoadFromSlot(loadSlotIndex);
        }
    }

    private IEnumerator FadeOutAndStopMusic(float duration)
    {
        if (menuMusicSource == null) yield break;
        float startVol = menuMusicSource.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            menuMusicSource.volume = Mathf.Lerp(startVol, 0f, elapsed / Mathf.Max(0.01f, duration));
            yield return null;
        }

        menuMusicSource.Stop();
        menuMusicSource.volume = mainMenuMusicVolume;
        musicFadeRoutine = null;
    }

    public void QuitGame()
    {
        PlayClickSound();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // =========================================================
    // POPPY PLAYTIME STYLE FLOATING UI
    // =========================================================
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

        BuildLeftEdgeGradient(menuRoot.transform);

        // ---------------------------------------------------------
        // 1. TITLE SCREEN
        // ---------------------------------------------------------
        titleScreenPanel = new GameObject("TitleScreenPanel");
        titleScreenPanel.transform.SetParent(menuRoot.transform, false);
        SetAnchors(titleScreenPanel.AddComponent<RectTransform>(), Vector2.zero, Vector2.one);

        mainLogoText = CreateText(titleScreenPanel.transform, "MainLogo", gameMainTitle, mainTitleFontSize, TextAlignmentOptions.MidlineLeft, Color.white);
        mainLogoText.fontStyle = FontStyles.Bold;
        mainLogoText.characterSpacing = 6f;
        AddSoftShadow(mainLogoText.gameObject, new Color(0f, 0f, 0f, 0.85f), new Vector2(3f, -3f));
        SetAnchors(mainLogoText.rectTransform, new Vector2(0.055f, 0.68f), new Vector2(0.65f, 0.86f));

        subLogoText = CreateText(titleScreenPanel.transform, "SubLogo", gameSubTitle, subTitleFontSize, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.85f, 0.25f));
        subLogoText.fontStyle = FontStyles.Bold;
        subLogoText.characterSpacing = 10f;
        AddSoftShadow(subLogoText.gameObject, new Color(0f, 0f, 0f, 0.85f), new Vector2(2f, -2f));
        SetAnchors(subLogoText.rectTransform, new Vector2(0.055f, 0.58f), new Vector2(0.65f, 0.69f));

        playBtnText = CreateFloatingActionText(titleScreenPanel.transform, "PLAY", new Vector2(0.055f, 0.30f), new Vector2(0.32f, 0.39f), playButtonFontSize, ShowChapterSelect);
        titleLoadBtnText = CreateFloatingActionText(titleScreenPanel.transform, "LOAD GAME", new Vector2(0.055f, 0.21f), new Vector2(0.36f, 0.29f), mainMenuSecondaryButtonFontSize, ShowLoadAutosavePopup);
        settingsBtnText = CreateFloatingActionText(titleScreenPanel.transform, "SETTINGS", new Vector2(0.055f, 0.13f), new Vector2(0.34f, 0.20f), mainMenuSecondaryButtonFontSize, ShowSettings);
        creditsBtnText = CreateFloatingActionText(titleScreenPanel.transform, "CREDITS", new Vector2(0.055f, 0.05f), new Vector2(0.34f, 0.12f), mainMenuSecondaryButtonFontSize, ShowCredits);
        quitBtnText = CreateFloatingActionText(titleScreenPanel.transform, "QUIT", new Vector2(0.80f, 0.05f), new Vector2(0.95f, 0.13f), mainMenuSecondaryButtonFontSize, QuitGame, TextAlignmentOptions.Right);

        // ---------------------------------------------------------
        // 2. CHAPTER / NIGHT SCREEN
        // ---------------------------------------------------------
        chapterSelectPanel = new GameObject("ChapterSelectPanel");
        chapterSelectPanel.transform.SetParent(menuRoot.transform, false);
        SetAnchors(chapterSelectPanel.AddComponent<RectTransform>(), Vector2.zero, Vector2.one);

        chapHeaderText = CreateText(chapterSelectPanel.transform, "ChapterHeader", chapterTitle, chapterHeaderFontSize, TextAlignmentOptions.TopLeft, Color.white);
        chapHeaderText.fontStyle = FontStyles.Bold;
        chapHeaderText.characterSpacing = 5f;
        AddSoftShadow(chapHeaderText.gameObject, new Color(0f, 0f, 0f, 0.9f), new Vector2(3f, -3f));
        SetAnchors(chapHeaderText.rectTransform, new Vector2(0.05f, 0.78f), new Vector2(0.55f, 0.92f));

        chapSubText = CreateText(chapterSelectPanel.transform, "ChapterSub", chapterSubtitle, chapterSubtitleFontSize, TextAlignmentOptions.TopLeft, Color.white);
        chapSubText.fontStyle = FontStyles.Bold;
        chapSubText.characterSpacing = 4f;
        AddSoftShadow(chapSubText.gameObject, new Color(0f, 0f, 0f, 0.9f), new Vector2(2.5f, -2.5f));
        SetAnchors(chapSubText.rectTransform, new Vector2(0.05f, 0.69f), new Vector2(0.55f, 0.78f));

        chapDescText = CreateText(chapterSelectPanel.transform, "ChapterDesc", chapterDescription, chapterDescriptionFontSize, TextAlignmentOptions.TopLeft, new Color(0.94f, 0.94f, 0.94f));
        AddSoftShadow(chapDescText.gameObject, new Color(0f, 0f, 0f, 0.9f), new Vector2(2f, -2f));
        SetAnchors(chapDescText.rectTransform, new Vector2(0.05f, 0.44f), new Vector2(0.46f, 0.66f));

        newGameBtnText = CreateFloatingActionText(
            chapterSelectPanel.transform,
            "NEW GAME",
            new Vector2(0.05f, 0.24f),
            new Vector2(0.36f, 0.33f),
            newGameButtonFontSize,
            () => StartGameplay(-1)
        );

        chapterLoadBtnText = CreateFloatingActionText(
            chapterSelectPanel.transform,
            "LOAD GAME",
            new Vector2(0.05f, 0.08f),
            new Vector2(0.36f, 0.16f),
            loadGameButtonFontSize,
            ShowLoadAutosavePopup
        );

        chapterBackBtnText = CreateFloatingActionText(
            chapterSelectPanel.transform,
            "MAIN MENU",
            new Vector2(0.70f, 0.08f),
            new Vector2(0.95f, 0.16f),
            backToMenuButtonFontSize,
            ShowTitleScreen,
            TextAlignmentOptions.Right
        );

        chapterSelectPanel.SetActive(false);

        // ---------------------------------------------------------
        // 3. CREDITS OVERLAY
        // ---------------------------------------------------------
        creditsPanel = new GameObject("MainMenuCreditsPanel");
        creditsPanel.transform.SetParent(menuRoot.transform, false);
        creditsPanel.AddComponent<Image>().color = new Color(0.02f, 0.03f, 0.04f, 0.88f);
        SetAnchors(creditsPanel.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);

        credHeaderText = CreateText(creditsPanel.transform, "CreditsHeader", creditsHeading, creditsHeaderFontSize, TextAlignmentOptions.MidlineLeft, Color.white);
        credHeaderText.fontStyle = FontStyles.Bold;
        credHeaderText.characterSpacing = 6f;
        AddSoftShadow(credHeaderText.gameObject, new Color(0f, 0f, 0f, 0.9f), new Vector2(2.5f, -2.5f));
        SetAnchors(credHeaderText.rectTransform, new Vector2(0.08f, 0.80f), new Vector2(0.92f, 0.91f));

        creditsListText = CreateText(creditsPanel.transform, "CreditsBody", "", creditsBodyFontSize, TextAlignmentOptions.TopLeft, Color.white);
        AddSoftShadow(creditsListText.gameObject, new Color(0f, 0f, 0f, 0.9f), new Vector2(2f, -2f));
        SetAnchors(creditsListText.rectTransform, new Vector2(0.08f, 0.18f), new Vector2(0.92f, 0.77f));
        RefreshCreditsDisplay();

        credFooterText = CreateText(creditsPanel.transform, "CreditsFooter", creditsFooterNote, 18, TextAlignmentOptions.MidlineRight, new Color(1f, 0.85f, 0.25f));
        credFooterText.fontStyle = FontStyles.Bold;
        credFooterText.characterSpacing = 3f;
        SetAnchors(credFooterText.rectTransform, new Vector2(0.45f, 0.05f), new Vector2(0.92f, 0.13f));

        CreateFloatingActionText(creditsPanel.transform, "BACK", new Vector2(0.08f, 0.05f), new Vector2(0.28f, 0.13f), 26, ShowTitleScreen);

        creditsPanel.SetActive(false);

        // ---------------------------------------------------------
        // 4. LOAD AUTOSAVE / SAVE SLOTS POPUP
        // ---------------------------------------------------------
        autosaveModalPanel = new GameObject("AutosaveModalBackdrop");
        autosaveModalPanel.transform.SetParent(menuRoot.transform, false);
        autosaveModalPanel.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.78f);
        SetAnchors(autosaveModalPanel.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);

        TMP_Text modalHeader = CreateText(
            autosaveModalPanel.transform,
            "AutosavePromptText",
            "SELECT SAVE FILE",
            32,
            TextAlignmentOptions.Center,
            Color.white
        );
        modalHeader.fontStyle = FontStyles.Bold;
        modalHeader.characterSpacing = 4f;
        SetAnchors(modalHeader.rectTransform, new Vector2(0.20f, 0.82f), new Vector2(0.80f, 0.91f));

        for (int i = 0; i < 4; i++)
        {
            int slotIdx = i;
            float yCenter = 0.71f - (i * 0.145f);
            GameObject slotObj = new GameObject("MainMenuLoadSlot_" + i);
            slotObj.transform.SetParent(autosaveModalPanel.transform, false);
            SetAnchors(slotObj.AddComponent<RectTransform>(), new Vector2(0.25f, yCenter - 0.055f), new Vector2(0.75f, yCenter + 0.055f));

            TMP_Text txt = CreateText(slotObj.transform, "Label", "", 22, TextAlignmentOptions.Center, Color.white);
            txt.fontStyle = FontStyles.Bold;
            AddSoftShadow(txt.gameObject, Color.black, new Vector2(2f, -2f));
            SetAnchors(txt.rectTransform, Vector2.zero, Vector2.one);
            loadSlotTexts[i] = txt;

            Button btn = slotObj.AddComponent<Button>();
            btn.onClick.AddListener(() =>
            {
                if (GameSaveManager.Instance != null && GameSaveManager.Instance.HasSaveInSlot(slotIdx))
                {
                    StartGameplay(slotIdx);
                }
            });

            PoppyTextHover hover = slotObj.AddComponent<PoppyTextHover>();
            hover.Initialize(txt, PlayHoverSound);
        }

        CreateFloatingActionText(
            autosaveModalPanel.transform,
            "BACK",
            new Vector2(0.42f, 0.06f),
            new Vector2(0.58f, 0.14f),
            26,
            () => { PlayClickSound(); autosaveModalPanel.SetActive(false); },
            TextAlignmentOptions.Center
        );

        autosaveModalPanel.SetActive(false);

        // ---------------------------------------------------------
        // 5. SETTINGS OVERLAY
        // ---------------------------------------------------------
        settingsPanel = new GameObject("MainMenuSettingsPanel");
        settingsPanel.transform.SetParent(menuRoot.transform, false);
        settingsPanel.AddComponent<Image>().color = new Color(0.02f, 0.03f, 0.04f, 0.88f);
        SetAnchors(settingsPanel.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);

        settingsRowLabelTexts.Clear();

        settingsAudioHeaderText = CreateText(settingsPanel.transform, "AudioTitle", "AUDIO", settingsSectionHeaderFontSize, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.85f, 0.25f));
        settingsAudioHeaderText.fontStyle = FontStyles.Bold;
        SetAnchors(settingsAudioHeaderText.rectTransform, new Vector2(0.14f, 0.82f), new Vector2(0.86f, 0.91f));

        musicSlider = CreateSliderRow(settingsPanel.transform, "MUSIC", 0.74f, mainMenuMusicVolume, val =>
        {
            mainMenuMusicVolume = val;
            if (menuMusicSource != null) menuMusicSource.volume = val;
        });
        soundSlider = CreateSliderRow(settingsPanel.transform, "SOUND", 0.64f, AudioListener.volume, val => AudioListener.volume = val);

        settingsDisplayHeaderText = CreateText(settingsPanel.transform, "DisplayTitle", "DISPLAY", settingsSectionHeaderFontSize, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.85f, 0.25f));
        settingsDisplayHeaderText.fontStyle = FontStyles.Bold;
        SetAnchors(settingsDisplayHeaderText.rectTransform, new Vector2(0.14f, 0.51f), new Vector2(0.86f, 0.60f));

        resValueText = CreateCycleRow(settingsPanel.transform, "RESOLUTION", 0.43f, "1920x1080", () =>
        {
            resIndex = (resIndex + 1) % resolutions.Length;
            Vector2Int r = resolutions[resIndex];
            resValueText.text = r.x + "x" + r.y;
            Screen.SetResolution(r.x, r.y, isFullscreen);
        });

        fpsValueText = CreateCycleRow(settingsPanel.transform, "FPS", 0.34f, "144", () =>
        {
            fpsIndex = (fpsIndex + 1) % fpsOptions.Length;
            int fps = fpsOptions[fpsIndex];
            fpsValueText.text = fps.ToString();
            Application.targetFrameRate = fps;
        });

        screenValueText = CreateCycleRow(settingsPanel.transform, "SCREEN", 0.25f, "Fullscreen", () =>
        {
            isFullscreen = !isFullscreen;
            screenValueText.text = isFullscreen ? "Fullscreen" : "Windowed";
            Screen.fullScreen = isFullscreen;
        });

        mouseSpeedSlider = CreateSliderRow(settingsPanel.transform, "MOUSE SPEED", 0.16f, 0.5f, val =>
        {
            if (playerController != null)
            {
                var field = playerController.GetType().GetField("mouseSensitivity");
                if (field != null && field.FieldType == typeof(float))
                    field.SetValue(playerController, Mathf.Lerp(0.5f, 4.0f, val));
            }
        });

        settingsBackBtnText = CreateFloatingActionText(settingsPanel.transform, "BACK", new Vector2(0.14f, 0.04f), new Vector2(0.36f, 0.12f), settingsBottomButtonFontSize, ShowTitleScreen);
        settingsResetBtnText = CreateFloatingActionText(settingsPanel.transform, "RESET", new Vector2(0.64f, 0.04f), new Vector2(0.86f, 0.12f), settingsBottomButtonFontSize, () =>
        {
            PlayClickSound();
            AudioListener.volume = 1f;
            mainMenuMusicVolume = 0.45f;
            if (menuMusicSource != null) menuMusicSource.volume = mainMenuMusicVolume;
            if (soundSlider != null) soundSlider.value = 1f;
            if (musicSlider != null) musicSlider.value = mainMenuMusicVolume;
            if (mouseSpeedSlider != null) mouseSpeedSlider.value = 0.5f;
            resIndex = 0; fpsIndex = 1; isFullscreen = true;
            resValueText.text = "1920x1080"; fpsValueText.text = "144"; screenValueText.text = "Fullscreen";
            Screen.SetResolution(1920, 1080, true);
            Application.targetFrameRate = 144;
        }, TextAlignmentOptions.Right);

        settingsPanel.SetActive(false);
    }

    // =========================================================
    // CLEAN FLOATING TEXT BUTTONS & SOFT MECHANICAL AUDIO
    // =========================================================
    void BuildLeftEdgeGradient(Transform parent)
    {
        GameObject gradObj = new GameObject("LeftBackdropFade");
        gradObj.transform.SetParent(parent, false);
        SetAnchors(gradObj.AddComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0.55f, 1f));

        RawImage raw = gradObj.AddComponent<RawImage>();
        raw.raycastTarget = false;

        Texture2D tex = new Texture2D(64, 1, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int x = 0; x < 64; x++)
        {
            float t = (float)x / 63f;
            float alpha = Mathf.Lerp(0.68f, 0f, Mathf.Pow(t, 0.75f));
            tex.SetPixel(x, 0, new Color(0.01f, 0.02f, 0.03f, alpha));
        }
        tex.Apply();
        raw.texture = tex;
    }

    TMP_Text CreateFloatingActionText(
        Transform parent,
        string label,
        Vector2 min,
        Vector2 max,
        float fontSize,
        UnityEngine.Events.UnityAction onClick,
        TextAlignmentOptions align = TextAlignmentOptions.Left)
    {
        GameObject btnObj = new GameObject(label.Replace(" ", "") + "_TextBtn");
        btnObj.transform.SetParent(parent, false);
        SetAnchors(btnObj.AddComponent<RectTransform>(), min, max);

        TMP_Text txt = CreateText(btnObj.transform, "Label", label, fontSize, align, Color.white);
        txt.fontStyle = FontStyles.Bold;
        txt.characterSpacing = 3f;
        AddSoftShadow(txt.gameObject, new Color(0f, 0f, 0f, 0.92f), new Vector2(2.5f, -2.5f));
        SetAnchors(txt.rectTransform, Vector2.zero, Vector2.one);

        Button btn = btnObj.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(onClick);

        PoppyTextHover hover = btnObj.AddComponent<PoppyTextHover>();
        hover.Initialize(txt, PlayHoverSound);

        return txt;
    }

    void AddSoftShadow(GameObject target, Color shadowColor, Vector2 distance)
    {
        Shadow shadow = target.AddComponent<Shadow>();
        shadow.effectColor = shadowColor;
        shadow.effectDistance = distance;
    }

    void PlayHoverSound()
    {
        if (uiAudioSource != null && softHoverClip != null)
        {
            uiAudioSource.pitch = UnityEngine.Random.Range(0.97f, 1.03f);
            uiAudioSource.PlayOneShot(softHoverClip);
        }
    }

    void PlayClickSound()
    {
        if (uiAudioSource != null && softClickClip != null)
        {
            uiAudioSource.pitch = 1f;
            uiAudioSource.PlayOneShot(softClickClip);
        }
    }

    AudioClip CreateSoftMechanicalTick(float freq, float duration, float volume)
    {
        int sampleRate = 44100;
        int samplesLen = Mathf.FloorToInt(sampleRate * duration);
        float[] data = new float[samplesLen];

        for (int i = 0; i < samplesLen; i++)
        {
            float t = (float)i / sampleRate;
            float norm = (float)i / samplesLen;
            float env = Mathf.Pow(1f - norm, 3.2f);
            float sine = Mathf.Sin(2f * Mathf.PI * freq * t);
            float body = Mathf.Sin(2f * Mathf.PI * (freq * 0.5f) * t) * 0.4f;
            data[i] = (sine * 0.6f + body) * volume * env;
        }

        AudioClip clip = AudioClip.Create("SoftMechanicalTick", samplesLen, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    Slider CreateSliderRow(Transform parent, string label, float centerY, float initVal, UnityEngine.Events.UnityAction<float> onChanged)
    {
        TMP_Text lbl = CreateText(parent, label + "_Lbl", label, settingsRowLabelFontSize, TextAlignmentOptions.MidlineLeft, Color.white);
        lbl.fontStyle = FontStyles.Bold;
        SetAnchors(lbl.rectTransform, new Vector2(0.14f, centerY - 0.045f), new Vector2(0.46f, centerY + 0.045f));
        settingsRowLabelTexts.Add(lbl);

        GameObject sliderObj = new GameObject(label + "_Slider");
        sliderObj.transform.SetParent(parent, false);
        SetAnchors(sliderObj.AddComponent<RectTransform>(), new Vector2(0.48f, centerY - 0.03f), new Vector2(0.86f, centerY + 0.03f));

        GameObject bg = new GameObject("Bg");
        bg.transform.SetParent(sliderObj.transform, false);
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.35f, 0.35f, 0.35f, 1f);
        SetAnchors(bgImg.rectTransform, new Vector2(0f, 0.35f), new Vector2(1f, 0.65f));

        GameObject area = new GameObject("HandleArea");
        area.transform.SetParent(sliderObj.transform, false);
        SetAnchors(area.AddComponent<RectTransform>(), Vector2.zero, Vector2.one);

        GameObject handle = new GameObject("Handle");
        handle.transform.SetParent(area.transform, false);
        Image hImg = handle.AddComponent<Image>();
        hImg.color = new Color(1f, 0.85f, 0.25f);
        hImg.rectTransform.sizeDelta = new Vector2(16f, 26f);

        Slider s = sliderObj.AddComponent<Slider>();
        s.targetGraphic = hImg;
        s.handleRect = hImg.rectTransform;
        s.value = initVal;
        s.onValueChanged.AddListener(onChanged);
        return s;
    }

    TMP_Text CreateCycleRow(Transform parent, string label, float centerY, string initVal, UnityEngine.Events.UnityAction onClick)
    {
        TMP_Text lbl = CreateText(parent, label + "_Lbl", label, settingsRowLabelFontSize, TextAlignmentOptions.MidlineLeft, Color.white);
        lbl.fontStyle = FontStyles.Bold;
        SetAnchors(lbl.rectTransform, new Vector2(0.14f, centerY - 0.045f), new Vector2(0.46f, centerY + 0.045f));
        settingsRowLabelTexts.Add(lbl);

        GameObject rowObj = new GameObject(label + "_Row");
        rowObj.transform.SetParent(parent, false);
        SetAnchors(rowObj.AddComponent<RectTransform>(), new Vector2(0.48f, centerY - 0.045f), new Vector2(0.86f, centerY + 0.045f));

        TMP_Text val = CreateText(rowObj.transform, "Val", "< " + initVal + " >", settingsValueFontSize, TextAlignmentOptions.MidlineRight, new Color(1f, 0.85f, 0.25f));
        val.fontStyle = FontStyles.Bold;
        SetAnchors(val.rectTransform, Vector2.zero, Vector2.one);

        rowObj.AddComponent<Button>().onClick.AddListener(() =>
        {
            PlayClickSound();
            onClick();
            val.text = "< " + (label == "RESOLUTION" ? resValueText.text : label == "FPS" ? fpsValueText.text : screenValueText.text) + " >";
        });

        return val;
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

public class PoppyTextHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private TMP_Text targetText;
    private System.Action onHoverCallback;
    private bool isHovered = false;
    private float baseSpacing;

    public void Initialize(TMP_Text text, System.Action onHover)
    {
        targetText = text;
        onHoverCallback = onHover;
        if (targetText != null) baseSpacing = targetText.characterSpacing;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        if (targetText != null)
        {
            targetText.color = new Color(1f, 0.85f, 0.25f);
            targetText.characterSpacing = baseSpacing + 3f;
        }
        onHoverCallback?.Invoke();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        if (targetText != null)
        {
            targetText.color = Color.white;
            targetText.characterSpacing = baseSpacing;
        }
    }

    void Update()
    {
        float targetScale = isHovered ? 1.04f : 1.0f;
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * targetScale, Time.unscaledDeltaTime * 12f);
    }
}