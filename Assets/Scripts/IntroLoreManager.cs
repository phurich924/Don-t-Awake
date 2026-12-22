using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

public class IntroLoreManager : MonoBehaviour
{
    public static IntroLoreManager Instance { get; private set; }
    public bool IsCallFinished { get; private set; } = false;

    [Header("Target to Keep Disabled During Intro & Task 01")]
    public GameObject anomalyObject;

    [Header("Phone Vibration Audio")]
    public AudioClip phoneVibrationClip;
    public KeyCode answerPhoneKey = KeyCode.E;

    [Header("Enter Skip to Task 01")]
    public bool allowEnterSkip = true;
    public float minSkipDelay = 0.25f;
    public string skipHintLabel = "[Enter] Skip Story";
    public UnityEvent onSkipToTask01;

    [Header("Skip Hint Box Layout (Inspector)")]
    public Vector2 skipHintAnchorMin = new Vector2(0.75f, 0.05f);
    public Vector2 skipHintAnchorMax = new Vector2(0.98f, 0.12f);
    public Vector2 skipHintOffsetMin = Vector2.zero;
    public Vector2 skipHintOffsetMax = Vector2.zero;
    public float skipHintFontSize = 16f;
    public bool liveApplySkipHintLayout = true;

    [Header("Typewriter Speed")]
    public float charDelay = 0.042f;
    public float linePause = 1.55f;

    private AudioSource voiceSource;
    private AudioSource phoneLineSource;

    private AudioClip fallbackBuzzClip;
    private AudioClip pickupClickClip;
    private AudioClip phoneStaticLoopClip;
    private AudioClip glitchBurstClip;
    private AudioClip hangupBeepClip;
    private AudioClip momPixelClip;
    private AudioClip anomalyPixelClip;

    private GameObject incomingCallPromptUI;
    private GameObject dialogueRoot;
    private GameObject skipHintBox;
    private TMP_Text speakerText;
    private TMP_Text bodyText;
    private TMP_Text continueArrowText;
    private TMP_Text skipHintText;

    private Coroutine introRoutine;
    private bool sequenceStarted = false;
    private float elapsedSinceStart = 0f;

    private struct DialogueLine
    {
        public string speaker;
        public Color speakerColor;
        public string text;
        public int mode;
        public float speedMultiplier;
    }

    void Awake()
    {
        Instance = this;
        IsCallFinished = false;
    }

    void Start()
    {
        if (anomalyObject == null)
        {
            AnomalyPathFinding anomaly = FindFirstObjectByType<AnomalyPathFinding>(FindObjectsInactive.Include);
            if (anomaly != null) anomalyObject = anomaly.gameObject;
        }

        if (anomalyObject != null)
        {
            anomalyObject.SetActive(false);
        }

        voiceSource = gameObject.AddComponent<AudioSource>();
        voiceSource.spatialBlend = 0f;

        phoneLineSource = gameObject.AddComponent<AudioSource>();
        phoneLineSource.spatialBlend = 0f;
        phoneLineSource.loop = true;

        fallbackBuzzClip = CreatePhoneVibrationLoop(1.6f, 0.45f);
        pickupClickClip = CreateStaticBurst(0.06f, 0.35f, 12);
        phoneStaticLoopClip = CreatePhoneLineHumLoop(2.0f, 0.05f);
        glitchBurstClip = CreateStaticBurst(0.28f, 0.45f, 28);
        hangupBeepClip = CreateBitCrushedBlip(420f, 0.55f, 0.3f, 8, false);

        momPixelClip = CreateBitCrushedBlip(580f, 0.038f, 0.26f, 14, false);
        anomalyPixelClip = CreateBitCrushedBlip(92f, 0.065f, 0.40f, 34, true);

        BuildFnafStyleDialogueUI();

        if (!sequenceStarted && (MainMenuManager.Instance == null || !MainMenuManager.Instance.IsInMainMenu))
        {
            sequenceStarted = true;
            elapsedSinceStart = 0f;
            introRoutine = StartCoroutine(PlayIntroSequence());
        }
    }

    void OnEnable()
    {
        if (!sequenceStarted && !IsCallFinished && voiceSource != null)
        {
            if (MainMenuManager.Instance == null || !MainMenuManager.Instance.IsInMainMenu)
            {
                sequenceStarted = true;
                elapsedSinceStart = 0f;
                introRoutine = StartCoroutine(PlayIntroSequence());
            }
        }
    }

    void OnValidate()
    {
        ApplySkipHintLayout();
    }

    void Update()
    {
        if (IsCallFinished || !allowEnterSkip)
        {
            SetSkipHintVisible(false);
            return;
        }

        if (MainMenuManager.Instance != null && MainMenuManager.Instance.IsInMainMenu)
        {
            SetSkipHintVisible(false);
            return;
        }

        elapsedSinceStart += Time.unscaledDeltaTime;

        if (liveApplySkipHintLayout)
            ApplySkipHintLayout();

        SetSkipHintVisible(sequenceStarted);

        bool pressedEnter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        if (sequenceStarted && pressedEnter && elapsedSinceStart >= minSkipDelay)
        {
            SkipIntroToTask01();
        }
    }

    public void SkipIntroForLoadedSave()
    {
        StopIntroCoroutines();
        sequenceStarted = true;
        IsCallFinished = true;
        StopIntroAudioAndUI();
    }

    public void SkipIntroToTask01()
    {
        if (IsCallFinished) return;

        StopIntroCoroutines();
        sequenceStarted = true;
        IsCallFinished = true;
        StopIntroAudioAndUI();

        onSkipToTask01?.Invoke();

        if (GameTaskManager.Instance != null)
        {
            GameTaskManager.Instance.BeginTasks();
        }
    }

    void StopIntroCoroutines()
    {
        if (introRoutine != null)
        {
            StopCoroutine(introRoutine);
            introRoutine = null;
        }
        StopAllCoroutines();
    }

    void StopIntroAudioAndUI()
    {
        if (phoneLineSource != null) phoneLineSource.Stop();
        if (voiceSource != null) voiceSource.Stop();
        if (incomingCallPromptUI != null) incomingCallPromptUI.SetActive(false);
        if (dialogueRoot != null) dialogueRoot.SetActive(false);
        SetSkipHintVisible(false);
    }

    void ApplySkipHintLayout()
    {
        if (skipHintBox != null)
        {
            RectTransform rect = skipHintBox.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = skipHintAnchorMin;
                rect.anchorMax = skipHintAnchorMax;
                rect.offsetMin = skipHintOffsetMin;
                rect.offsetMax = skipHintOffsetMax;
            }
        }

        if (skipHintText != null)
        {
            skipHintText.text = skipHintLabel;
            skipHintText.fontSize = skipHintFontSize;
        }
    }

    void SetSkipHintVisible(bool visible)
    {
        if (skipHintBox != null && skipHintBox.activeSelf != visible)
            skipHintBox.SetActive(visible);
    }

    IEnumerator PlayIntroSequence()
    {
        phoneLineSource.clip = phoneVibrationClip != null ? phoneVibrationClip : fallbackBuzzClip;
        phoneLineSource.volume = 0.85f;
        phoneLineSource.loop = true;
        phoneLineSource.Play();

        incomingCallPromptUI.SetActive(true);
        ApplySkipHintLayout();
        SetSkipHintVisible(true);

        while (!Input.GetKeyDown(answerPhoneKey))
        {
            yield return null;
        }

        phoneLineSource.Stop();
        incomingCallPromptUI.SetActive(false);

        voiceSource.pitch = 1f;
        voiceSource.PlayOneShot(pickupClickClip);

        phoneLineSource.clip = phoneStaticLoopClip;
        phoneLineSource.volume = 0.75f;
        phoneLineSource.loop = true;
        phoneLineSource.Play();

        yield return new WaitForSeconds(0.3f);

        dialogueRoot.SetActive(true);

        DialogueLine[] script = new DialogueLine[]
        {
            new DialogueLine {
                speaker = "Mom",
                speakerColor = Color.white,
                text = "Hey sweetie, it's Mom... They're making me cover the night shift.",
                mode = 0,
                speedMultiplier = 1f
            },
            new DialogueLine {
                speaker = "Mom",
                speakerColor = Color.white,
                text = "I won't be home until 6:00 AM. Keep the doors shut and stay inside, okay?",
                mode = 0,
                speedMultiplier = 1f
            },
            new DialogueLine {
                speaker = "Mom",
                speakerColor = new Color(1f, 0.92f, 0.55f),
                text = "Wait—what is that static on the line? Honey, if something— ???",
                mode = 1,
                speedMultiplier = 1.05f
            },
            new DialogueLine {
                speaker = "???",
                speakerColor = new Color(1f, 0.22f, 0.22f),
                text = "S H E   I S N ' T   C O M I N G   B A C K .",
                mode = 2,
                speedMultiplier = 1.55f
            },
            new DialogueLine {
                speaker = "???",
                speakerColor = new Color(1f, 0.22f, 0.22f),
                text = "I   C A N   H E A R   Y O U   B R E A T H I N G   I N   T H E   D A R K . . .",
                mode = 2,
                speedMultiplier = 1.65f
            }
        };

        foreach (DialogueLine line in script)
        {
            speakerText.text = line.speaker;
            speakerText.color = line.speakerColor;
            bodyText.text = "";
            continueArrowText.enabled = false;

            if (line.mode == 1)
            {
                phoneLineSource.volume = 1.0f;
            }
            else if (line.mode == 2)
            {
                voiceSource.pitch = 0.85f;
                voiceSource.PlayOneShot(glitchBurstClip);
                phoneLineSource.volume = 1.0f;
            }

            bodyText.color = line.mode == 2 ? new Color(1f, 0.3f, 0.3f) : Color.white;

            for (int i = 0; i < line.text.Length; i++)
            {
                char c = line.text[i];
                bodyText.text += c;

                if (c != ' ' && c != '.' && c != '—')
                {
                    if (line.mode == 1 && i >= line.text.Length - 3)
                    {
                        speakerText.text = "SIGNAL UNKNOWN";
                        speakerText.color = new Color(1f, 0.35f, 0.35f);
                        bodyText.color = new Color(1f, 0.35f, 0.35f);
                    }

                    if (line.mode == 2 || (line.mode == 1 && i >= line.text.Length - 3))
                    {
                        voiceSource.pitch = Random.Range(0.68f, 1.05f);
                        voiceSource.PlayOneShot(anomalyPixelClip);
                    }
                    else
                    {
                        voiceSource.pitch = Random.Range(0.92f, 1.15f);
                        voiceSource.PlayOneShot(momPixelClip);
                    }
                }

                yield return new WaitForSeconds(charDelay * line.speedMultiplier);
            }

            continueArrowText.enabled = true;
            yield return new WaitForSeconds(linePause);
        }

        phoneLineSource.Stop();
        continueArrowText.enabled = false;
        voiceSource.pitch = 1f;
        voiceSource.PlayOneShot(glitchBurstClip);

        speakerText.text = "Disconnected";
        speakerText.color = Color.gray;
        bodyText.text = ". . .";
        bodyText.color = Color.gray;

        yield return new WaitForSeconds(0.25f);
        voiceSource.PlayOneShot(hangupBeepClip);
        yield return new WaitForSeconds(0.75f);

        dialogueRoot.SetActive(false);
        SetSkipHintVisible(false);

        IsCallFinished = true;

        if (GameTaskManager.Instance != null)
        {
            GameTaskManager.Instance.BeginTasks();
        }
    }

    void BuildFnafStyleDialogueUI()
    {
        if (incomingCallPromptUI != null) return;

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("LoreCanvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        incomingCallPromptUI = CreateBorderedBox(
            canvas.transform,
            "IncomingCallPrompt",
            new Vector2(0.32f, 0.10f),
            new Vector2(0.68f, 0.18f)
        );
        TMP_Text callPromptText = CreateTextElement(
            incomingCallPromptUI.transform,
            "CallPromptText",
            "[E] Answer Incoming Call - Mom",
            22,
            TextAlignmentOptions.Center,
            Color.white
        );
        StretchFull(callPromptText.rectTransform, 8f, 8f, 4f, 4f);
        incomingCallPromptUI.SetActive(false);

        dialogueRoot = new GameObject("FnafDialogueRoot");
        dialogueRoot.transform.SetParent(canvas.transform, false);
        RectTransform rootRect = dialogueRoot.AddComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        GameObject mainBox = CreateBorderedBox(
            dialogueRoot.transform,
            "MainDialogueBox",
            new Vector2(0.14f, 0.05f),
            new Vector2(0.86f, 0.25f)
        );

        bodyText = CreateTextElement(
            mainBox.transform,
            "BodyText",
            "",
            25,
            TextAlignmentOptions.MidlineLeft,
            Color.white
        );
        StretchFull(bodyText.rectTransform, 32f, 32f, 34f, 26f);

        continueArrowText = CreateTextElement(
            mainBox.transform,
            "ContinueTriangle",
            "▼",
            18,
            TextAlignmentOptions.Bottom,
            Color.white
        );
        RectTransform arrowRect = continueArrowText.rectTransform;
        arrowRect.anchorMin = new Vector2(0.45f, 0.0f);
        arrowRect.anchorMax = new Vector2(0.55f, 0.22f);
        arrowRect.offsetMin = new Vector2(0f, 4f);
        arrowRect.offsetMax = Vector2.zero;

        GameObject nameBox = CreateBorderedBox(
            dialogueRoot.transform,
            "SpeakerNameBox",
            new Vector2(0.155f, 0.225f),
            new Vector2(0.355f, 0.295f)
        );

        speakerText = CreateTextElement(
            nameBox.transform,
            "SpeakerText",
            "Mom",
            23,
            TextAlignmentOptions.Center,
            Color.white
        );
        speakerText.fontStyle = FontStyles.Bold;
        StretchFull(speakerText.rectTransform, 10f, 10f, 4f, 4f);

        skipHintBox = CreateBorderedBox(
            canvas.transform,
            "SkipStoryHintBox",
            skipHintAnchorMin,
            skipHintAnchorMax
        );
        skipHintText = CreateTextElement(
            skipHintBox.transform,
            "SkipStoryHintText",
            skipHintLabel,
            skipHintFontSize,
            TextAlignmentOptions.Center,
            new Color(0.92f, 0.92f, 0.92f)
        );
        StretchFull(skipHintText.rectTransform, 10f, 10f, 4f, 4f);
        ApplySkipHintLayout();
        skipHintBox.SetActive(false);

        dialogueRoot.SetActive(false);
    }

    GameObject CreateBorderedBox(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject box = new GameObject(name);
        box.transform.SetParent(parent, false);

        Image bg = box.AddComponent<Image>();
        bg.color = new Color(0.02f, 0.02f, 0.02f, 0.96f);

        Outline border = box.AddComponent<Outline>();
        border.effectColor = Color.white;
        border.effectDistance = new Vector2(2.5f, -2.5f);

        RectTransform rect = box.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        return box;
    }

    TMP_Text CreateTextElement(Transform parent, string name, string content, float fontSize, TextAlignmentOptions align, Color color)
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

    void StretchFull(RectTransform rect, float left, float right, float top, float bottom)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    AudioClip CreatePhoneVibrationLoop(float duration, float volume)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.FloorToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            bool isBuzzing = (t >= 0.05f && t <= 0.45f) || (t >= 0.65f && t <= 1.05f);
            if (isBuzzing)
            {
                float motor = Mathf.Sin(2f * Mathf.PI * 145f * t) * 0.65f;
                float rattle = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 72f * t)) * 0.35f;
                samples[i] = (motor + rattle) * volume;
            }
            else
            {
                samples[i] = 0f;
            }
        }

        AudioClip clip = AudioClip.Create("FallbackPhoneBuzz", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip CreateBitCrushedBlip(float baseFreq, float duration, float volume, int crushStep, bool horrorMod)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.FloorToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        float heldSample = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            if (i % crushStep == 0)
            {
                float t = (float)i / sampleRate;
                float env = 1f - ((float)i / sampleCount);

                float phase = (baseFreq * t) % 1f;
                float pulse = phase < 0.25f ? 1f : -1f;

                if (horrorMod)
                {
                    float sub = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * (baseFreq * 0.47f) * t));
                    float grit = Random.Range(-0.45f, 0.45f);
                    pulse = Mathf.Clamp(pulse * 0.5f + sub * 0.5f + grit, -1f, 1f);
                }

                heldSample = pulse * volume * env;
            }
            samples[i] = heldSample;
        }

        AudioClip clip = AudioClip.Create("PixelBlip", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip CreatePhoneLineHumLoop(float duration, float volume)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.FloorToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        float heldNoise = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            if (i % 18 == 0)
            {
                heldNoise = Random.Range(-1f, 1f);
            }
            float hum = Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.35f;
            float crackle = (Random.value > 0.996f) ? Random.Range(-1f, 1f) * 1.8f : 0f;
            samples[i] = Mathf.Clamp((heldNoise * 0.45f + hum + crackle) * volume, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("PhoneHumLoop", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip CreateStaticBurst(float duration, float volume, int crushStep)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.FloorToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        float held = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            if (i % crushStep == 0)
            {
                float env = 1f - ((float)i / sampleCount);
                held = Random.Range(-1f, 1f) * volume * env;
            }
            samples[i] = held;
        }

        AudioClip clip = AudioClip.Create("StaticBurst", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}