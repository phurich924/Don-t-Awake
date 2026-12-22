using UnityEngine;

[DisallowMultipleComponent]
public class FlashlightController : MonoBehaviour
{
    public static FlashlightController Instance { get; private set; }

    [Header("Light & Visuals")]
    public Light flashlightLight;
    public GameObject flashlightMeshRoot;
    public KeyCode toggleKey = KeyCode.F;
    public bool startOn = false;

    [Header("Battery (Optional)")]
    public bool useBattery = false;
    public float battery = 100f;
    public float drainPerSecond = 1.2f;

    [Header("Audio (Optional)")]
    public AudioSource audioSource;
    public AudioClip toggleClip;

    [Header("State")]
    public bool isOn = false;
    public bool isHiddenInCloset = false;
    public bool externalLock = false;

    void Awake()
    {
        Instance = this;

        if (flashlightLight == null)
            flashlightLight = GetComponentInChildren<Light>(true);

        isOn = startOn;
        SyncVisualState();
    }

    void OnEnable()
    {
        // Always recover cleanly when re-enabled (e.g., after scene or menu transitions).
        SyncVisualState();
    }

    void Update()
    {
        if (MainMenuManager.Instance != null && MainMenuManager.Instance.IsInMainMenu)
        {
            ApplyLightOutput(false);
            return;
        }

        if (!externalLock && Input.GetKeyDown(toggleKey))
        {
            ToggleFlashlight();
        }

        if (isOn && useBattery)
        {
            battery = Mathf.Max(0f, battery - drainPerSecond * Time.deltaTime);
            if (battery <= 0f)
                isOn = false;
        }

        SyncVisualState();
    }

    public void ToggleFlashlight()
    {
        if (externalLock)
            return;

        if (useBattery && battery <= 0f && !isOn)
            return;

        isOn = !isOn;
        PlayToggleSfx();
        SyncVisualState();
    }

    /// <summary>
    /// Call from ClosetHiding when entering/exiting a closet.
    /// Does NOT wipe out the player's isOn choice, and always restores input on exit.
    /// </summary>
    public void SetClosetHidden(bool hidden)
    {
        isHiddenInCloset = hidden;
        if (!hidden)
        {
            externalLock = false;
            enabled = true;
        }
        SyncVisualState();
    }

    public void ForceSetState(bool on, bool playSound = false)
    {
        isOn = on;
        if (playSound)
            PlayToggleSfx();
        SyncVisualState();
    }

    public void SyncVisualState()
    {
        bool shouldShine = isOn && !externalLock && (!useBattery || battery > 0f);
        ApplyLightOutput(shouldShine);

        if (flashlightMeshRoot != null && !flashlightMeshRoot.activeSelf)
            flashlightMeshRoot.SetActive(true);
    }

    void ApplyLightOutput(bool enabledState)
    {
        if (flashlightLight != null && flashlightLight.enabled != enabledState)
            flashlightLight.enabled = enabledState;
    }

    void PlayToggleSfx()
    {
        if (audioSource != null && toggleClip != null)
            audioSource.PlayOneShot(toggleClip);
    }
}