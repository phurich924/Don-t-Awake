using UnityEngine;
using TMPro;

[DisallowMultipleComponent]
public class DoorController : MonoBehaviour
{
    [Header("Pivot & Motion")]
    [Tooltip("Assign the hinge pivot that holds the door mesh & handle. Falls back to this transform.")]
    public Transform doorPivot;
    public Vector3 hingeAxis = Vector3.up;
    public float closedAngle = 0f;
    public float openAngle = 90f;
    public float swingSpeedDegPerSec = 220f;
    public bool isOpen = false;
    public bool lockWhenClosed = false;

    [Header("Swing-Path Obstruction")]
    public bool blockCloseWhenPlayerInWay = true;
    public float swingClearancePadding = 0.35f;
    public string blockedCloseLabel = "Step out of the way to close";
    public AudioClip blockedSfx;

    [Header("Interaction")]
    public KeyCode interactKey = KeyCode.E;
    public float interactDistance = 3.5f;
    public bool requireCrosshairHit = false;
    public LayerMask interactableLayers = ~0;

    [Header("Prompt UI (Closet-Matched)")]
    public GameObject promptRoot;
    public TMP_Text promptText;
    public GameObject closetPromptTemplate;
    public string openLabel = "[E] Open Door";
    public string closeLabel = "[E] Close Door";
    public string lockedLabel = "Locked";

    [Header("Blocked Prompt Size")]
    public RectTransform blockedSizeTarget;
    public Vector2 blockedPromptSizeDelta = new Vector2(560f, 90f);
    public float blockedScaleMultiplier = 1.2f;
    public float blockedFontSizeMultiplier = 1.15f;
    public bool useScaleFallbackWhenAnchored = true;

    [Header("Audio (Optional)")]
    public AudioSource audioSource;
    public AudioClip openSfx;
    public AudioClip closeSfx;
    public AudioClip lockedSfx;

    [Header("Void Safety Net (Optional)")]
    public Transform safeReturnPoint;
    public float voidYThreshold = -15f;

    private Transform _player;
    private CharacterController _playerCc;
    private Camera _playerCam;
    private Collider[] _doorLeafColliders;
    private Quaternion _closedRot;
    private Quaternion _openRot;
    private bool _inRange;
    private bool _promptVisible;
    private bool _lastOpenState;
    private bool _isBlockedByPlayer;

    private RectTransform _promptRect;
    private Vector2 _defaultSizeDelta;
    private Vector3 _defaultLocalScale;
    private float _defaultFontSize;
    private bool _capturedPromptDefaults;

    void Awake()
    {
        if (doorPivot == null)
            doorPivot = transform;

        _doorLeafColliders = doorPivot.GetComponentsInChildren<Collider>(true);

        Vector3 axis = hingeAxis.sqrMagnitude > 0.0001f ? hingeAxis.normalized : Vector3.up;
        _closedRot = Quaternion.AngleAxis(closedAngle, axis);
        _openRot = Quaternion.AngleAxis(openAngle, axis);
        doorPivot.localRotation = isOpen ? _openRot : _closedRot;
        _lastOpenState = isOpen;
    }

    void Start()
    {
        ResolvePlayerRefs();
        InitPrompt();
        SetPromptVisible(false);
    }

    void Update()
    {
        if (_player == null)
            ResolvePlayerRefs();

        if (MainMenuManager.Instance != null && MainMenuManager.Instance.IsInMainMenu)
        {
            SetPromptVisible(false);
            return;
        }

        _inRange = EvaluateInteraction();
        SetPromptVisible(_inRange);

        if (_inRange && Input.GetKeyDown(interactKey))
            Interact();

        StepDoorRotation();
        CheckVoidFallback();
    }

    void StepDoorRotation()
    {
        if (!isOpen && blockCloseWhenPlayerInWay && IsPlayerInDoorPath())
        {
            _isBlockedByPlayer = true;
            if (_inRange)
                RefreshPromptText();
            return;
        }

        _isBlockedByPlayer = false;

        Quaternion target = isOpen ? _openRot : _closedRot;
        doorPivot.localRotation = Quaternion.RotateTowards(
            doorPivot.localRotation,
            target,
            swingSpeedDegPerSec * Time.deltaTime
        );
    }

    bool EvaluateInteraction()
    {
        if (_player == null)
            return false;

        Vector3 checkOrigin = doorPivot != null ? doorPivot.position : transform.position;
        float dist = Vector3.Distance(_player.position, checkOrigin);
        if (dist > interactDistance)
            return false;

        if (!requireCrosshairHit)
            return true;

        if (_playerCam == null || !_playerCam.isActiveAndEnabled)
            return false;

        Ray ray = new Ray(_playerCam.transform.position, _playerCam.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactableLayers, QueryTriggerInteraction.Ignore))
            return false;

        return hit.transform == transform
            || hit.transform.IsChildOf(transform)
            || (doorPivot != null && (hit.transform == doorPivot || hit.transform.IsChildOf(doorPivot)));
    }

    public void Interact()
    {
        if (lockWhenClosed && !isOpen)
        {
            PlayClip(lockedSfx);
            RefreshPromptText();
            return;
        }

        if (isOpen && blockCloseWhenPlayerInWay && IsPlayerInDoorPath())
        {
            _isBlockedByPlayer = true;
            PlayClip(blockedSfx);
            RefreshPromptText();
            return;
        }

        _isBlockedByPlayer = false;
        SetOpen(!isOpen);
    }

    public void SetOpen(bool open)
    {
        if (_lastOpenState == open)
            return;

        isOpen = open;
        _lastOpenState = open;
        _isBlockedByPlayer = false;
        PlayClip(isOpen ? openSfx : closeSfx);
        RefreshPromptText();
    }

    bool IsPlayerInDoorPath()
    {
        if (_player == null)
            return false;

        Vector3 playerPos = _playerCc != null ? _playerCc.bounds.center : _player.position;
        float radius = (_playerCc != null ? _playerCc.radius : 0.4f) + swingClearancePadding;

        if (_doorLeafColliders != null)
        {
            foreach (Collider col in _doorLeafColliders)
            {
                if (col == null || !col.enabled || col.isTrigger)
                    continue;

                Vector3 closest = col.ClosestPoint(playerPos);
                closest.y = playerPos.y;
                if (Vector3.Distance(closest, playerPos) <= radius)
                    return true;
            }
        }

        Vector3 pivotPos = doorPivot != null ? doorPivot.position : transform.position;
        Vector3 leafCenter = pivotPos + (doorPivot != null ? doorPivot.forward * 1.2f : transform.forward * 1.2f);
        Vector3 segClosest = ClosestPointOnSegment(pivotPos, leafCenter, playerPos);
        segClosest.y = playerPos.y;

        return Vector3.Distance(segClosest, playerPos) <= radius + 0.35f;
    }

    static Vector3 ClosestPointOnSegment(Vector3 a, Vector3 b, Vector3 point)
    {
        Vector3 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq < 0.0001f)
            return a;

        float t = Mathf.Clamp01(Vector3.Dot(point - a, ab) / lenSq);
        return a + ab * t;
    }

    [ContextMenu("Debug Toggle Door")]
    void DebugToggleDoor()
    {
        _isBlockedByPlayer = false;
        SetOpen(!isOpen);
    }

    void ResolvePlayerRefs()
    {
        PlayerController pc = FindFirstObjectByType<PlayerController>();
        if (pc != null)
        {
            _player = pc.transform;
            _playerCc = pc.GetComponent<CharacterController>();
            _playerCam = pc.mainCamera != null ? pc.mainCamera : pc.GetComponentInChildren<Camera>();
        }

        if (_playerCam == null)
            _playerCam = Camera.main;
    }

    void InitPrompt()
    {
        if (promptRoot == null && closetPromptTemplate != null)
        {
            GameObject clone = Instantiate(closetPromptTemplate, closetPromptTemplate.transform.parent);
            clone.name = $"{gameObject.name}_Prompt";
            clone.SetActive(false);
            promptRoot = clone;
        }

        if (promptRoot != null && promptText == null)
            promptText = promptRoot.GetComponentInChildren<TMP_Text>(true);

        CachePromptDefaults();
    }

    void CachePromptDefaults()
    {
        if (_capturedPromptDefaults)
            return;

        _promptRect = blockedSizeTarget != null
            ? blockedSizeTarget
            : (promptRoot != null ? promptRoot.GetComponent<RectTransform>() : null);

        if (_promptRect != null)
        {
            _defaultSizeDelta = _promptRect.sizeDelta;
            _defaultLocalScale = _promptRect.localScale;
        }

        if (promptText != null)
            _defaultFontSize = promptText.fontSize;

        _capturedPromptDefaults = _promptRect != null || promptText != null;
    }

    void ApplyPromptSizing(bool blocked)
    {
        CachePromptDefaults();

        if (_promptRect != null)
        {
            bool isStretched = !Mathf.Approximately(_promptRect.anchorMin.x, _promptRect.anchorMax.x)
                || !Mathf.Approximately(_promptRect.anchorMin.y, _promptRect.anchorMax.y);

            if (isStretched && useScaleFallbackWhenAnchored)
            {
                _promptRect.localScale = blocked
                    ? _defaultLocalScale * blockedScaleMultiplier
                    : _defaultLocalScale;
            }
            else
            {
                _promptRect.sizeDelta = blocked ? blockedPromptSizeDelta : _defaultSizeDelta;
            }
        }

        if (promptText != null && _defaultFontSize > 0f)
        {
            promptText.fontSize = blocked
                ? _defaultFontSize * blockedFontSizeMultiplier
                : _defaultFontSize;
        }
    }

    void SetPromptVisible(bool visible)
    {
        if (promptRoot == null)
            return;

        if (visible)
            RefreshPromptText();

        if (_promptVisible != visible || promptRoot.activeSelf != visible)
        {
            promptRoot.SetActive(visible);
            _promptVisible = visible;
        }
    }

    void RefreshPromptText()
    {
        ApplyPromptSizing(_isBlockedByPlayer);

        if (promptText == null)
            return;

        if (_isBlockedByPlayer)
            promptText.text = blockedCloseLabel;
        else if (lockWhenClosed && !isOpen)
            promptText.text = lockedLabel;
        else
            promptText.text = isOpen ? closeLabel : openLabel;
    }

    void CheckVoidFallback()
    {
        if (_player == null || safeReturnPoint == null)
            return;

        if (safeReturnPoint.IsChildOf(transform))
            return;

        if (_player.position.y < voidYThreshold)
        {
            bool wasEnabled = _playerCc != null && _playerCc.enabled;
            if (wasEnabled) _playerCc.enabled = false;

            _player.position = safeReturnPoint.position;

            if (wasEnabled) _playerCc.enabled = true;
        }
    }

    void OnDisable()
    {
        _isBlockedByPlayer = false;
        ApplyPromptSizing(false);
        SetPromptVisible(false);
    }

    void PlayClip(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }
}