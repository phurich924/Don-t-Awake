using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameTaskManager : MonoBehaviour
{
    public static GameTaskManager Instance { get; private set; }

    [Header("Anomaly Apparition Settings")]
    public GameObject anomalyObject;
    [Tooltip("Place an empty GameObject behind the player / in the hallway where Anomaly appears after Task 01.")]
    public Transform firstSightingSpawnPoint;
    [Tooltip("Minimum angle (in degrees) the player must turn from where they picked up the bottle.")]
    public float minTurnAroundAngle = 100f;
    [Tooltip("How long Anomaly stays visible after you turn around and lock eyes with it.")]
    public float vanishDelayAfterSpotted = 1.1f;
    public float maxWaitBeforeRealHunt = 15f;

    [Header("Task Titles")]
    public string task01Title = "Grab water bottle down stairs";
    public string task02Title = "Hide";
    public string task03Title = "Pick Up battery";
    public string task04Title = "Grab a food";
    public string allDoneTitle = "Survive until 6:00 AM";

    [Header("Kid Inner Thought Lines")]
    [TextArea] public string line01 = "I'm so thirsty... I haven't had water yet, I need to drink water.";
    [TextArea] public string line02 = "What was that?! I guess I'm seeing things...";
    [TextArea] public string line03 = "The flashlight needs a battery... it should be downstairs.";
    [TextArea] public string line04 = "Hmm... I'm kinda hungry. I guess there's food downstairs if Mom left some for me.";

    [Header("Thought Box Timing")]
    public float charDelay = 0.038f;
    public float lineDisplayTime = 2.4f;

    public int CurrentTaskIndex { get; private set; } = -1;
    public bool AllTasksCompleted => CurrentTaskIndex >= 4;

    private ClosetHiding[] allClosets;
    private Transform playerTransform;
    private Camera playerCamera;
    private AnomalyPathFinding anomalyAI;

    private AudioSource voiceSource;
    private AudioClip kidPixelClip;
    private AudioClip taskCompleteClip;
    private AudioClip sightingStingClip;

    private GameObject objectivePanel;
    private TMP_Text objectiveText;

    private GameObject thoughtRoot;
    private TMP_Text speakerText;
    private TMP_Text bodyText;
    private Coroutine thoughtRoutine;
    private bool tasksStarted = false;
    private bool realHuntStarted = false;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (anomalyObject == null)
        {
            anomalyAI = FindFirstObjectByType<AnomalyPathFinding>(FindObjectsInactive.Include);
            if (anomalyAI != null) anomalyObject = anomalyAI.gameObject;
        }
        else
        {
            anomalyAI = anomalyObject.GetComponent<AnomalyPathFinding>();
        }

        if (anomalyObject != null)
        {
            anomalyObject.SetActive(false);
        }

        if (firstSightingSpawnPoint == null)
        {
            GameObject spot = GameObject.Find("FirstSightingSpot");
            if (spot != null) firstSightingSpawnPoint = spot.transform;
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
            playerCamera = playerObj.GetComponentInChildren<Camera>();
        }
        else
        {
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null)
            {
                playerTransform = pc.transform;
                playerCamera = pc.GetComponentInChildren<Camera>();
            }
        }
        if (playerCamera == null) playerCamera = Camera.main;

        allClosets = FindObjectsByType<ClosetHiding>(FindObjectsSortMode.None);

        voiceSource = gameObject.AddComponent<AudioSource>();
        voiceSource.spatialBlend = 0f;

        kidPixelClip = CreateBitCrushedBlip(480f, 0.035f, 0.24f, 14, false);
        taskCompleteClip = CreateBitCrushedBlip(720f, 0.14f, 0.28f, 10, false);
        sightingStingClip = CreateBitCrushedBlip(85f, 0.65f, 0.48f, 30, true);

        BuildTaskAndThoughtUI();
    }

    public void BeginTasks()
    {
        if (tasksStarted) return;
        tasksStarted = true;
        StartCoroutine(StartFirstTaskDelayed());
    }

    public void BeginFirstTaskAfterCall()
    {
        BeginTasks();
    }

    IEnumerator StartFirstTaskDelayed()
    {
        yield return new WaitForSeconds(0.5f);
        StartTask(0);
    }

    void Update()
    {
        if (MainMenuManager.Instance != null && MainMenuManager.Instance.IsInMainMenu)
        {
            if (objectivePanel != null && objectivePanel.activeSelf)
                objectivePanel.SetActive(false);
            return;
        }

        if (CurrentTaskIndex == 1 && IsPlayerInAnyCloset())
        {
            CompleteCurrentTask();
        }
    }

    public void StartTask(int index)
    {
        CurrentTaskIndex = index;
        if (objectivePanel != null) objectivePanel.SetActive(true);

        switch (index)
        {
            case 0:
                objectiveText.text = "TASK 01: " + task01Title;
                ShowKidThought(line01);
                break;
            case 1:
                objectiveText.text = "TASK 02: " + task02Title;
                ShowKidThought(line02);
                break;
            case 2:
                objectiveText.text = "TASK 03: " + task03Title;
                ShowKidThought(line03);
                break;
            case 3:
                objectiveText.text = "TASK 04: " + task04Title;
                ShowKidThought(line04);
                break;
            default:
                objectiveText.text = "OBJECTIVE: " + allDoneTitle;
                objectiveText.color = new Color(0.45f, 1f, 0.55f);
                if (NightClockManager.Instance != null)
                {
                    NightClockManager.Instance.StartSurvivalFrom1AM();
                }
                break;
        }
    }

    public void CompleteCurrentTask()
    {
        if (voiceSource != null && taskCompleteClip != null)
        {
            voiceSource.pitch = 1.1f;
            voiceSource.PlayOneShot(taskCompleteClip);
        }

        if (CurrentTaskIndex == 0)
        {
            StartCoroutine(FirstSightingApparitionSequence());
            if (GameSaveManager.Instance != null)
                GameSaveManager.Instance.TriggerAutosave();
            return;
        }

        if (CurrentTaskIndex == 1 && !realHuntStarted)
        {
            ActivateRealAnomalyHunt();
        }

        StartTask(CurrentTaskIndex + 1);

        if (GameSaveManager.Instance != null)
        {
            GameSaveManager.Instance.TriggerAutosave();
        }
    }

    IEnumerator FirstSightingApparitionSequence()
    {
        CurrentTaskIndex = 1;
        if (objectivePanel != null) objectivePanel.SetActive(true);

        if (anomalyObject != null && playerTransform != null)
        {
            Vector3 initialForward = playerCamera != null ? playerCamera.transform.forward : playerTransform.forward;
            initialForward.y = 0f;
            if (initialForward.sqrMagnitude < 0.001f) initialForward = Vector3.forward;
            initialForward.Normalize();

            if (firstSightingSpawnPoint != null)
            {
                anomalyObject.transform.position = firstSightingSpawnPoint.position;
            }
            else
            {
                Vector3 behindPos = playerTransform.position - (initialForward * 4.5f);
                behindPos.y = anomalyObject.transform.position.y;
                anomalyObject.transform.position = behindPos;
            }

            Vector3 lookAtPlayer = playerTransform.position - anomalyObject.transform.position;
            lookAtPlayer.y = 0f;
            if (lookAtPlayer.sqrMagnitude > 0.001f)
            {
                anomalyObject.transform.rotation = Quaternion.LookRotation(lookAtPlayer.normalized);
            }

            if (anomalyAI != null) anomalyAI.enabled = false;
            anomalyObject.SetActive(true);

            while (true)
            {
                Vector3 currentForward = playerCamera != null ? playerCamera.transform.forward : playerTransform.forward;
                currentForward.y = 0f;
                float turnedAngle = currentForward.sqrMagnitude > 0.001f
                    ? Vector3.Angle(initialForward, currentForward.normalized)
                    : 0f;

                if (turnedAngle >= minTurnAroundAngle && IsPlayerLookingAtAnomaly())
                {
                    break;
                }

                yield return null;
            }

            voiceSource.pitch = 0.82f;
            voiceSource.PlayOneShot(sightingStingClip);

            yield return new WaitForSeconds(vanishDelayAfterSpotted);

            anomalyObject.SetActive(false);
        }

        yield return new WaitForSeconds(0.4f);

        objectiveText.text = "TASK 02: " + task02Title;
        ShowKidThought(line02);

        yield return new WaitForSeconds(maxWaitBeforeRealHunt);
        if (!realHuntStarted)
        {
            ActivateRealAnomalyHunt();
        }
    }

    void ActivateRealAnomalyHunt()
    {
        if (realHuntStarted) return;
        realHuntStarted = true;

        if (anomalyObject != null)
        {
            anomalyObject.SetActive(true);
            if (anomalyAI != null) anomalyAI.enabled = true;
        }
    }

    public void LoadSavedTaskState(int savedIndex, bool wasAnomalyActive, Vector3 savedAnomalyPos)
    {
        StopAllCoroutines();
        tasksStarted = true;
        realHuntStarted = savedIndex >= 2 || wasAnomalyActive;

        if (anomalyObject != null)
        {
            anomalyObject.transform.position = savedAnomalyPos;
            anomalyObject.SetActive(wasAnomalyActive);
            if (anomalyAI != null) anomalyAI.enabled = wasAnomalyActive;
        }

        StartTask(savedIndex);
    }

    bool IsPlayerLookingAtAnomaly()
    {
        if (anomalyObject == null || playerCamera == null) return true;

        Vector3 targetPoint = anomalyObject.transform.position + Vector3.up * 1.1f;
        Vector3 viewportPos = playerCamera.WorldToViewportPoint(targetPoint);

        bool onScreen = viewportPos.z > 0.5f &&
                        viewportPos.x >= 0.25f && viewportPos.x <= 0.75f &&
                        viewportPos.y >= 0.15f && viewportPos.y <= 0.85f;

        if (!onScreen) return false;

        Vector3 camPos = playerCamera.transform.position;
        Vector3 dir = targetPoint - camPos;
        if (Physics.Raycast(camPos, dir.normalized, out RaycastHit hit, dir.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform != anomalyObject.transform && !hit.transform.IsChildOf(anomalyObject.transform))
            {
                return false;
            }
        }

        return true;
    }

    public void ShowKidThought(string message)
    {
        if (thoughtRoutine != null)
            StopCoroutine(thoughtRoutine);

        thoughtRoutine = StartCoroutine(TypeKidThought(message));
    }

    IEnumerator TypeKidThought(string message)
    {
        thoughtRoot.SetActive(true);
        speakerText.text = "You";
        bodyText.text = "";

        for (int i = 0; i < message.Length; i++)
        {
            char c = message[i];
            bodyText.text += c;

            if (c != ' ' && c != '.' && c != ',')
            {
                voiceSource.pitch = Random.Range(0.94f, 1.14f);
                voiceSource.PlayOneShot(kidPixelClip);
            }

            yield return new WaitForSeconds(charDelay);
        }

        yield return new WaitForSeconds(lineDisplayTime);
        thoughtRoot.SetActive(false);
    }

    bool IsPlayerInAnyCloset()
    {
        if (allClosets == null || allClosets.Length == 0)
            allClosets = FindObjectsByType<ClosetHiding>(FindObjectsSortMode.None);

        foreach (ClosetHiding closet in allClosets)
        {
            if (closet != null && closet.IsPlayerInside)
                return true;
        }
        return false;
    }

    void BuildTaskAndThoughtUI()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("TaskCanvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        objectivePanel = CreateBorderedBox(
            canvas.transform,
            "ObjectiveBox",
            new Vector2(0.02f, 0.78f),
            new Vector2(0.34f, 0.85f)
        );
        objectiveText = CreateTextElement(
            objectivePanel.transform,
            "ObjectiveText",
            "TASK 01: " + task01Title,
            19,
            TextAlignmentOptions.MidlineLeft,
            Color.white
        );
        objectiveText.fontStyle = FontStyles.Bold;
        StretchFull(objectiveText.rectTransform, 14f, 14f, 4f, 4f);
        objectivePanel.SetActive(false);

        thoughtRoot = new GameObject("KidThoughtRoot");
        thoughtRoot.transform.SetParent(canvas.transform, false);
        RectTransform rootRect = thoughtRoot.AddComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        GameObject mainBox = CreateBorderedBox(
            thoughtRoot.transform,
            "ThoughtMainBox",
            new Vector2(0.14f, 0.05f),
            new Vector2(0.86f, 0.23f)
        );

        bodyText = CreateTextElement(
            mainBox.transform,
            "ThoughtBodyText",
            "",
            24,
            TextAlignmentOptions.MidlineLeft,
            Color.white
        );
        StretchFull(bodyText.rectTransform, 32f, 32f, 30f, 20f);

        GameObject nameBox = CreateBorderedBox(
            thoughtRoot.transform,
            "ThoughtSpeakerBox",
            new Vector2(0.155f, 0.205f),
            new Vector2(0.285f, 0.275f)
        );

        speakerText = CreateTextElement(
            nameBox.transform,
            "ThoughtSpeakerText",
            "You",
            22,
            TextAlignmentOptions.Center,
            new Color(0.55f, 0.9f, 1f)
        );
        speakerText.fontStyle = FontStyles.Bold;
        StretchFull(speakerText.rectTransform, 8f, 8f, 4f, 4f);

        thoughtRoot.SetActive(false);
    }

    GameObject CreateBorderedBox(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject box = new GameObject(name);
        box.transform.SetParent(parent, false);

        Image bg = box.AddComponent<Image>();
        bg.color = new Color(0.02f, 0.02f, 0.02f, 0.94f);

        Outline border = box.AddComponent<Outline>();
        border.effectColor = Color.white;
        border.effectDistance = new Vector2(2f, -2f);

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

    AudioClip CreateBitCrushedBlip(float baseFreq, float duration, float volume, int crushStep, bool horrorMod)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.FloorToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        float held = 0f;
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

                held = pulse * volume * env;
            }
            samples[i] = held;
        }

        AudioClip clip = AudioClip.Create("PixelBlip", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}