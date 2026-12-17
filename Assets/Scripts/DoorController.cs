using UnityEngine;
using TMPro;

public class DoorController : MonoBehaviour
{
    [Header("Door Hinge & Swing")]
    public Transform doorPivot;
    public float openAngle = 90f;
    public float closedAngle = 0f;
    public float swingSpeed = 90f;
    public bool isOpen = false;
    public bool blockWhenClosed = true;
    public float doorBlockPadding = 0.25f;

    [Header("Interaction & Closet Prompt Style")]
    public KeyCode interactKey = KeyCode.E;
    public float interactDistance = 3.5f;
    public GameObject interactPromptRoot;
    public TMP_Text interactPromptText;
    public GameObject closetPromptSource;
    public string openPromptMessage = "Press [E] to Open Door";
    public string closePromptMessage = "Press [E] to Close Door";

    [Header("Anti-Void & Out-of-Bounds Safety")]
    public Transform safeReturnPoint;
    public float minAllowedY = -10f;
    public float maxDistanceFromSafePoint = 12f;

    private Camera playerCam;
    private Transform playerTransform;
    private CharacterController playerCC;
    private Collider[] doorColliders;
    private bool isNearDoor;
    private bool wasShowingPrompt;

    void Start()
    {
        if (doorPivot == null)
            doorPivot = transform;

        doorColliders = GetComponentsInChildren<Collider>(true);
        foreach (Collider col in doorColliders)
        {
            if (col != null)
            {
                col.enabled = true;
                col.isTrigger = false;
            }
        }

        CachePlayerReferences();
        SetupClosetStylePromptAtStart();

        if (interactPromptRoot != null)
            interactPromptRoot.SetActive(false);

        wasShowingPrompt = false;
    }

    void CachePlayerReferences()
    {
        PlayerController pc = FindFirstObjectByType<PlayerController>();
        if (pc != null)
        {
            playerTransform = pc.transform;
            playerCC = pc.GetComponent<CharacterController>();
            playerCam = pc.mainCamera != null ? pc.mainCamera : pc.GetComponentInChildren<Camera>();
        }

        if (playerCam == null && Camera.main != null)
            playerCam = Camera.main;
    }

    void SetupClosetStylePromptAtStart()
    {
        GameObject sourceObj = closetPromptSource;

        if (sourceObj == null)
        {
            ClosetHiding closet = FindFirstObjectByType<ClosetHiding>(FindObjectsInactive.Include);
            if (closet != null)
            {
                foreach (Transform t in closet.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.ToLower().Contains("prompt") || t.name.ToLower().Contains("interact") || t.name.ToLower().Contains("button"))
                    {
                        sourceObj = t.gameObject;
                        break;
                    }
                }
            }
        }

        if (sourceObj == null)
        {
            GameObject uiInteract = GameObject.Find("UI Interact");
            if (uiInteract != null)
            {
                foreach (Transform child in uiInteract.transform)
                {
                    if (child.gameObject.activeSelf || child.name.ToLower().Contains("closet") || child.name.ToLower().Contains("prompt"))
                    {
                        sourceObj = child.gameObject;
                        break;
                    }
                }
            }
        }

        if (interactPromptRoot == null && sourceObj != null)
        {
            GameObject cloned = Instantiate(sourceObj, sourceObj.transform.parent);
            cloned.name = gameObject.name + "_ClosetStylePrompt";
            cloned.SetActive(false);
            interactPromptRoot = cloned;
        }

        if (interactPromptRoot != null && interactPromptText == null)
        {
            interactPromptText = interactPromptRoot.GetComponentInChildren<TMP_Text>(true);
        }

        if (interactPromptRoot == null && interactPromptText != null)
        {
            interactPromptRoot = interactPromptText.gameObject;
        }
    }

    public void ToggleDoor()
    {
        isOpen = !isOpen;
        RefreshPromptText();
    }

    void Update()
    {
        if (playerTransform == null || playerCC == null)
            CachePlayerReferences();

        if (MainMenuManager.Instance != null && MainMenuManager.Instance.IsInMainMenu)
        {
            SetPromptVisible(false);
            return;
        }

        UpdateDoorPrompt();

        if (isNearDoor && Input.GetKeyDown(interactKey))
        {
            ToggleDoor();
        }

        if (doorPivot != null)
        {
            float targetY = isOpen ? openAngle : closedAngle;
            Quaternion targetRot = Quaternion.Euler(0f, targetY, 0f);
            doorPivot.localRotation = Quaternion.RotateTowards(
                doorPivot.localRotation,
                targetRot,
                swingSpeed * Time.deltaTime
            );
        }

        if (blockWhenClosed && !isOpen)
        {
            PreventWalkingThroughClosedDoor();
        }

        CheckPlayerOutOfBounds();
    }

    void PreventWalkingThroughClosedDoor()
    {
        if (playerTransform == null || playerCC == null || !playerCC.enabled) return;

        Bounds combinedBounds = new Bounds(transform.position, Vector3.zero);
        bool hasBounds = false;

        if (doorColliders != null)
        {
            foreach (Collider col in doorColliders)
            {
                if (col != null && col.enabled && !col.isTrigger)
                {
                    if (!hasBounds)
                    {
                        combinedBounds = col.bounds;
                        hasBounds = true;
                    }
                    else
                    {
                        combinedBounds.Encapsulate(col.bounds);
                    }
                }
            }
        }

        if (!hasBounds)
        {
            combinedBounds = new Bounds(transform.position, new Vector3(1.5f, 2.5f, 1.5f));
        }

        combinedBounds.Expand(doorBlockPadding);

        Vector3 playerPos = playerTransform.position;
        if (combinedBounds.Contains(playerPos))
        {
            Vector3 closestEdge = combinedBounds.ClosestPoint(playerPos);
            Vector3 pushDir = playerPos - closestEdge;
            pushDir.y = 0f;

            if (pushDir.sqrMagnitude < 0.0001f)
            {
                pushDir = playerPos - combinedBounds.center;
                pushDir.y = 0f;
                if (pushDir.sqrMagnitude < 0.0001f)
                    pushDir = transform.forward;
            }

            Vector3 targetPos = new Vector3(closestEdge.x, playerPos.y, closestEdge.z) + pushDir.normalized * (playerCC.radius + 0.1f);
            Vector3 delta = targetPos - playerPos;
            delta.y = 0f;
            playerCC.Move(delta);
        }
    }

    void UpdateDoorPrompt()
    {
        bool shouldShow = false;

        if (playerTransform != null)
        {
            float distToDoor = Vector3.Distance(playerTransform.position, transform.position);
            if (distToDoor <= interactDistance)
            {
                shouldShow = true;
            }
        }

        isNearDoor = shouldShow;
        SetPromptVisible(shouldShow);
    }

    void SetPromptVisible(bool visible)
    {
        if (interactPromptRoot == null) return;

        if (visible)
        {
            RefreshPromptText();
            if (!wasShowingPrompt || !interactPromptRoot.activeSelf)
            {
                interactPromptRoot.SetActive(true);
            }
        }
        else
        {
            if (wasShowingPrompt || interactPromptRoot.activeSelf)
            {
                interactPromptRoot.SetActive(false);
            }
        }

        wasShowingPrompt = visible;
    }

    void RefreshPromptText()
    {
        if (interactPromptText != null)
        {
            interactPromptText.text = isOpen ? closePromptMessage : openPromptMessage;
        }
    }

    void CheckPlayerOutOfBounds()
    {
        if (playerTransform == null || safeReturnPoint == null) return;

        float dist = Vector3.Distance(playerTransform.position, safeReturnPoint.position);
        bool outOfBounds = playerTransform.position.y < minAllowedY || dist > maxDistanceFromSafePoint;

        if (outOfBounds)
        {
            bool wasEnabled = playerCC != null && playerCC.enabled;
            if (wasEnabled) playerCC.enabled = false;

            playerTransform.position = safeReturnPoint.position;

            if (wasEnabled) playerCC.enabled = true;
        }
    }

    void OnDisable()
    {
        if (interactPromptRoot != null)
        {
            interactPromptRoot.SetActive(false);
        }
        wasShowingPrompt = false;
    }
}