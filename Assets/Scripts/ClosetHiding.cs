using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ClosetHiding : MonoBehaviour
{
    public bool IsPlayerInside { get; private set; } = false;

    [Header("Hide & Exit Positions")]
    public Transform hideSpot;
    public Transform exitSpot;

    [Header("First-Person Closet Camera Tuning")]
    public float eyeHeightFromFloor = 1.45f;
    public float forwardDoorOffset = 0.25f;
    public float exitDistanceFromFront = 1.6f;

    [Header("Look-Around Settings")]
    public float lookSensitivity = 2.2f;
    public float maxHorizontalAngle = 60f;
    public float maxVerticalAngle = 40f;

    [Header("Interaction & Flashlight Settings")]
    public KeyCode interactKey = KeyCode.E;
    public KeyCode closetFlashlightKey = KeyCode.F;
    public float interactRange = 4.0f;

    [Header("Optional Prompt UI")]
    public TMP_Text interactPromptText;

    private Transform playerTransform;
    private Camera mainPlayerCamera;
    private Camera closetFirstPersonCam;

    private PlayerController playerController;
    private CharacterController characterController;
    private MonoBehaviour flashlightController;

    private readonly List<Light> flashlightLights = new List<Light>();
    private readonly List<GameObject> flashlightLightObjects = new List<GameObject>();
    private Transform primaryLightTransform;
    private Transform savedLightParent;
    private Vector3 savedLightLocalPos;
    private Quaternion savedLightLocalRot;
    private bool manualClosetLightOn = false;
    private bool lightTransformCached = false;

    private Collider[] playerColliders;
    private Collider[] closetColliders;

    private readonly List<Renderer> hiddenPlayerRenderers = new List<Renderer>();
    private Vector3 savedOutsidePos;
    private Quaternion savedOutsideRot;
    private Vector3 cachedExitPos;
    private Quaternion cachedExitRot;

    private GameObject dedicatedPromptBox;
    private TMP_Text dedicatedPromptLabel;

    private float baseYaw;
    private float currentYawOffset;
    private float currentPitch;
    private bool playerInRange = false;
    private int lastToggleFrame = -10;

    void Start()
    {
        PlayerController pc = FindFirstObjectByType<PlayerController>();
        if (pc != null)
        {
            playerController = pc;
            playerTransform = pc.transform;
            characterController = pc.GetComponent<CharacterController>();
            playerColliders = pc.GetComponentsInChildren<Collider>(true);
            mainPlayerCamera = pc.GetComponentInChildren<Camera>(true);
        }

        if (mainPlayerCamera == null)
            mainPlayerCamera = Camera.main;

        CacheFlashlightReferences();

        closetColliders = GetComponentsInChildren<Collider>(true);

        if (hideSpot == null)
        {
            Transform foundIn = transform.Find("InsidePoint");
            if (foundIn != null) hideSpot = foundIn;
        }
        if (exitSpot == null)
        {
            Transform foundOut = transform.Find("ExitPoint");
            if (foundOut != null) exitSpot = foundOut;
        }

        GameObject camObj = new GameObject(name + "_FirstPersonCam");
        closetFirstPersonCam = camObj.AddComponent<Camera>();
        closetFirstPersonCam.nearClipPlane = 0.03f;
        closetFirstPersonCam.depth = 10f;
        closetFirstPersonCam.enabled = false;

        if (mainPlayerCamera != null)
        {
            closetFirstPersonCam.fieldOfView = mainPlayerCamera.fieldOfView;
            closetFirstPersonCam.cullingMask = mainPlayerCamera.cullingMask;
            closetFirstPersonCam.clearFlags = mainPlayerCamera.clearFlags;
            closetFirstPersonCam.backgroundColor = mainPlayerCamera.backgroundColor;
        }

        BuildDedicatedPromptUI();
    }

    void CacheFlashlightReferences()
    {
        flashlightLights.Clear();
        flashlightLightObjects.Clear();

        MonoBehaviour[] allBehaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (MonoBehaviour mb in allBehaviours)
        {
            if (mb != null && mb.GetType().Name == "FlashlightController")
            {
                flashlightController = mb;
                foreach (Light l in mb.GetComponentsInChildren<Light>(true))
                {
                    if (l != null && !flashlightLights.Contains(l))
                    {
                        flashlightLights.Add(l);
                        if (l.gameObject != mb.gameObject && !flashlightLightObjects.Contains(l.gameObject))
                            flashlightLightObjects.Add(l.gameObject);
                    }
                }
            }
        }

        if (playerTransform != null)
        {
            foreach (Light l in playerTransform.GetComponentsInChildren<Light>(true))
            {
                if (l != null && l.type == LightType.Spot && !flashlightLights.Contains(l))
                {
                    flashlightLights.Add(l);
                    if (!flashlightLightObjects.Contains(l.gameObject))
                        flashlightLightObjects.Add(l.gameObject);
                }
            }
        }

        if (flashlightLights.Count > 0)
        {
            primaryLightTransform = flashlightLights[0].transform;
        }
    }

    void BuildDedicatedPromptUI()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        dedicatedPromptBox = new GameObject("ClosetPromptUI");
        dedicatedPromptBox.transform.SetParent(canvas.transform, false);
        RectTransform rect = dedicatedPromptBox.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.36f, 0.42f);
        rect.anchorMax = new Vector2(0.64f, 0.48f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image bg = dedicatedPromptBox.AddComponent<Image>();
        bg.color = new Color(0.02f, 0.02f, 0.02f, 0.85f);

        GameObject txtObj = new GameObject("Label");
        txtObj.transform.SetParent(dedicatedPromptBox.transform, false);
        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = 20;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        RectTransform tRect = tmp.rectTransform;
        tRect.anchorMin = Vector2.zero;
        tRect.anchorMax = Vector2.one;
        tRect.offsetMin = Vector2.zero;
        tRect.offsetMax = Vector2.zero;

        dedicatedPromptLabel = tmp;
        dedicatedPromptBox.SetActive(false);
    }

    void Update()
    {
        if (MainMenuManager.Instance != null && MainMenuManager.Instance.IsInMainMenu)
            return;

        if (PauseMenuManager.Instance != null && PauseMenuManager.Instance.IsPaused)
            return;

        if (IntroLoreManager.Instance != null && !IntroLoreManager.Instance.IsCallFinished)
        {
            if (playerInRange)
            {
                playerInRange = false;
                SetPrompt("");
            }
            return;
        }

        if (playerTransform == null || Time.frameCount == lastToggleFrame)
            return;

        if (IsPlayerInside)
        {
            HandleClosetMouseLook();

            if (flashlightController != null && !flashlightController.enabled)
                flashlightController.enabled = true;

            if (Input.GetKeyDown(closetFlashlightKey))
            {
                manualClosetLightOn = !manualClosetLightOn;
                SyncFlashlightControllerState(manualClosetLightOn);
                ApplyClosetFlashlightState(manualClosetLightOn);
            }

            if (Input.GetKeyDown(interactKey))
            {
                lastToggleFrame = Time.frameCount;
                ExitCloset();
            }
            return;
        }

        Vector3 targetPoint = exitSpot != null ? exitSpot.position : GetWardrobeBounds().center;
        float dist = Vector2.Distance(
            new Vector2(playerTransform.position.x, playerTransform.position.z),
            new Vector2(targetPoint.x, targetPoint.z)
        );

        bool nowInRange = dist <= interactRange;
        if (nowInRange != playerInRange)
        {
            playerInRange = nowInRange;
            SetPrompt(playerInRange ? "[E] Hide in Wardrobe" : "");
        }

        if (playerInRange && Input.GetKeyDown(interactKey))
        {
            lastToggleFrame = Time.frameCount;
            EnterCloset();
        }
    }

    void LateUpdate()
    {
        if (!IsPlayerInside || closetFirstPersonCam == null) return;

        ApplyClosetFlashlightState(manualClosetLightOn);

        if (primaryLightTransform != null && manualClosetLightOn)
        {
            primaryLightTransform.position = closetFirstPersonCam.transform.position
                + closetFirstPersonCam.transform.right * 0.12f
                - closetFirstPersonCam.transform.up * 0.12f;
            primaryLightTransform.rotation = closetFirstPersonCam.transform.rotation;
        }
    }

    void ApplyClosetFlashlightState(bool enabledState)
    {
        // Always keep light GameObjects active so they can turn back on; toggle Light.enabled cleanly
        foreach (GameObject go in flashlightLightObjects)
        {
            if (go != null && !go.activeSelf)
                go.SetActive(true);
        }

        foreach (Light l in flashlightLights)
        {
            if (l != null)
            {
                if (!l.gameObject.activeSelf)
                    l.gameObject.SetActive(true);
                l.enabled = enabledState;
            }
        }
    }

    void SyncFlashlightControllerState(bool turnOn)
    {
        if (flashlightController == null) return;

        flashlightController.enabled = true;
        if (!flashlightController.gameObject.activeSelf)
            flashlightController.gameObject.SetActive(true);

        System.Type t = flashlightController.GetType();

        // Try common method hooks if your FlashlightController has them
        MethodInfo setClosetHidden = t.GetMethod("SetClosetHidden", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (setClosetHidden != null && setClosetHidden.GetParameters().Length == 1)
        {
            setClosetHidden.Invoke(flashlightController, new object[] { IsPlayerInside });
        }

        MethodInfo forceSetState = t.GetMethod("ForceSetState", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (forceSetState != null)
        {
            ParameterInfo[] p = forceSetState.GetParameters();
            if (p.Length == 2)
                forceSetState.Invoke(flashlightController, new object[] { turnOn, false });
            else if (p.Length == 1)
                forceSetState.Invoke(flashlightController, new object[] { turnOn });
        }

        // Sync common bool fields if present
        string[] stateFields = { "isOn", "flashlightOn", "isFlashlightOn" };
        foreach (string fieldName in stateFields)
        {
            FieldInfo fi = t.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (fi != null && fi.FieldType == typeof(bool))
            {
                fi.SetValue(flashlightController, turnOn);
            }
        }

        string[] lockFields = { "externalLock", "isLocked", "isHiddenInCloset", "blockFlashlight" };
        foreach (string lockName in lockFields)
        {
            FieldInfo fi = t.GetField(lockName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (fi != null && fi.FieldType == typeof(bool))
            {
                bool val = lockName == "isHiddenInCloset" ? IsPlayerInside : false;
                fi.SetValue(flashlightController, val);
            }
        }
    }

    void EnterCloset()
    {
        IsPlayerInside = true;
        savedOutsidePos = playerTransform.position;
        savedOutsideRot = playerTransform.rotation;

        if (flashlightLights.Count == 0)
            CacheFlashlightReferences();

        manualClosetLightOn = false;
        foreach (Light l in flashlightLights)
        {
            if (l != null && l.enabled && l.gameObject.activeInHierarchy)
            {
                manualClosetLightOn = true;
                break;
            }
        }

        Bounds bounds = GetWardrobeBounds();
        float floorY = bounds.min.y;

        Vector3 outwardDir;
        if (exitSpot != null && hideSpot != null)
        {
            outwardDir = exitSpot.position - hideSpot.position;
            outwardDir.y = 0f;
            outwardDir = outwardDir.sqrMagnitude > 0.001f ? outwardDir.normalized : transform.forward;
        }
        else if (exitSpot != null)
        {
            outwardDir = exitSpot.position - bounds.center;
            outwardDir.y = 0f;
            outwardDir = outwardDir.sqrMagnitude > 0.001f ? outwardDir.normalized : transform.forward;
        }
        else
        {
            Vector3 toPlayer = playerTransform.position - bounds.center;
            toPlayer.y = 0f;
            outwardDir = toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : transform.forward;
        }

        if (exitSpot != null)
        {
            cachedExitPos = exitSpot.position;
            cachedExitRot = Quaternion.LookRotation(outwardDir);
        }
        else
        {
            cachedExitPos = savedOutsidePos;
            cachedExitRot = savedOutsideRot;
        }

        SetWardrobeCollisionIgnored(true);

        if (playerController != null) playerController.enabled = false;
        if (characterController != null) characterController.enabled = false;

        Vector3 insidePos = hideSpot != null
            ? hideSpot.position
            : new Vector3(bounds.center.x, floorY, bounds.center.z);

        playerTransform.position = insidePos;
        playerTransform.rotation = Quaternion.LookRotation(outwardDir);

        SetPlayerRenderersVisible(false);

        Vector3 camBase = hideSpot != null
            ? new Vector3(hideSpot.position.x, floorY + eyeHeightFromFloor, hideSpot.position.z)
            : new Vector3(bounds.center.x, floorY + eyeHeightFromFloor, bounds.center.z);

        closetFirstPersonCam.transform.position = camBase + outwardDir * forwardDoorOffset;
        closetFirstPersonCam.transform.rotation = Quaternion.LookRotation(outwardDir);

        baseYaw = closetFirstPersonCam.transform.eulerAngles.y;
        currentYawOffset = 0f;
        currentPitch = 0f;

        if (primaryLightTransform != null && !lightTransformCached)
        {
            savedLightParent = primaryLightTransform.parent;
            savedLightLocalPos = primaryLightTransform.localPosition;
            savedLightLocalRot = primaryLightTransform.localRotation;
            lightTransformCached = true;
        }

        if (mainPlayerCamera != null) mainPlayerCamera.enabled = false;
        closetFirstPersonCam.enabled = true;

        SyncFlashlightControllerState(manualClosetLightOn);
        ApplyClosetFlashlightState(manualClosetLightOn);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SetPrompt("[E] Exit Wardrobe  |  [F] Flashlight");
    }

    void ExitCloset()
    {
        IsPlayerInside = false;

        if (primaryLightTransform != null && lightTransformCached && savedLightParent != null)
        {
            primaryLightTransform.SetParent(savedLightParent, false);
            primaryLightTransform.localPosition = savedLightLocalPos;
            primaryLightTransform.localRotation = savedLightLocalRot;
            lightTransformCached = false;
        }

        if (closetFirstPersonCam != null) closetFirstPersonCam.enabled = false;
        SetPlayerRenderersVisible(true);

        playerTransform.position = cachedExitPos;
        playerTransform.rotation = cachedExitRot;

        SetWardrobeCollisionIgnored(false);

        if (characterController != null) characterController.enabled = true;
        if (playerController != null) playerController.enabled = true;

        if (mainPlayerCamera != null) mainPlayerCamera.enabled = true;

        // Restore controller state & re-enable light output cleanly
        SyncFlashlightControllerState(manualClosetLightOn);
        ApplyClosetFlashlightState(manualClosetLightOn);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SetPrompt("");
    }

    void OnDisable()
    {
        if (IsPlayerInside)
        {
            IsPlayerInside = false;
            if (primaryLightTransform != null && lightTransformCached && savedLightParent != null)
            {
                primaryLightTransform.SetParent(savedLightParent, false);
                primaryLightTransform.localPosition = savedLightLocalPos;
                primaryLightTransform.localRotation = savedLightLocalRot;
                lightTransformCached = false;
            }
            SyncFlashlightControllerState(manualClosetLightOn);
            ApplyClosetFlashlightState(manualClosetLightOn);
        }
    }

    void HandleClosetMouseLook()
    {
        float mouseX = Input.GetAxisRaw("Mouse X");
        float mouseY = Input.GetAxisRaw("Mouse Y");

        if (Mathf.Approximately(mouseX, 0f) && Mathf.Approximately(mouseY, 0f) && UnityEngine.InputSystem.Mouse.current != null)
        {
            Vector2 delta = UnityEngine.InputSystem.Mouse.current.delta.ReadValue();
            mouseX = delta.x * 0.08f;
            mouseY = delta.y * 0.08f;
        }

        currentYawOffset = Mathf.Clamp(currentYawOffset + mouseX * lookSensitivity, -maxHorizontalAngle, maxHorizontalAngle);
        currentPitch = Mathf.Clamp(currentPitch - mouseY * lookSensitivity, -maxVerticalAngle, maxVerticalAngle);

        closetFirstPersonCam.transform.rotation = Quaternion.Euler(currentPitch, baseYaw + currentYawOffset, 0f);
    }

    Bounds GetWardrobeBounds()
    {
        Renderer[] rends = GetComponentsInChildren<Renderer>(true);
        if (rends.Length > 0)
        {
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++)
            {
                if (rends[i] != null) b.Encapsulate(rends[i].bounds);
            }
            return b;
        }

        return new Bounds(transform.position + Vector3.up, Vector3.one * 1.5f);
    }

    void SetWardrobeCollisionIgnored(bool ignore)
    {
        if (playerColliders == null || closetColliders == null) return;

        foreach (Collider pCol in playerColliders)
        {
            if (pCol == null) continue;
            foreach (Collider cCol in closetColliders)
            {
                if (cCol == null) continue;
                Physics.IgnoreCollision(pCol, cCol, ignore);
            }
        }
    }

    void SetPlayerRenderersVisible(bool visible)
    {
        if (!visible)
        {
            hiddenPlayerRenderers.Clear();
            Renderer[] allRends = playerTransform.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in allRends)
            {
                if (r != null && r.enabled)
                {
                    r.enabled = false;
                    hiddenPlayerRenderers.Add(r);
                }
            }
        }
        else
        {
            foreach (Renderer r in hiddenPlayerRenderers)
            {
                if (r != null) r.enabled = true;
            }
            hiddenPlayerRenderers.Clear();
        }
    }

    void SetPrompt(string text)
    {
        bool show = !string.IsNullOrEmpty(text);

        if (dedicatedPromptBox != null)
        {
            dedicatedPromptBox.SetActive(show);
            if (dedicatedPromptLabel != null) dedicatedPromptLabel.text = text;
        }
    }
}