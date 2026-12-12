using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DoorController : MonoBehaviour
{
    [Header("Door State (Read by AnomalyPathFinding)")]
    public bool isOpen = false;

    [Header("Interaction & Swing")]
    public KeyCode interactKey = KeyCode.E;
    public float interactRange = 2.4f;
    public float openAngle = 90f;
    public float swingSpeed = 8f;

    [Header("Prompt Text")]
    public string openPromptMessage = "[E] Open Door";
    public string closePromptMessage = "[E] Close Door";

    private Transform playerTransform;
    private Camera playerCamera;
    private Collider doorCollider;
    private Quaternion closedRotation;
    private Quaternion openRotation;
    private Vector3 closedDoorCenter;
    private ClosetHiding[] allClosets;

    private GameObject doorPromptUI;
    private TMP_Text promptText;
    private GameObject closetPromptCache;
    private bool suppressedCloset = false;

    void Start()
    {
        closedRotation = transform.localRotation;
        openRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
        doorCollider = GetComponentInChildren<Collider>();
        closedDoorCenter = doorCollider != null ? doorCollider.bounds.center : transform.position;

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

        GameObject uiInteract = GameObject.Find("UI Interact");
        if (uiInteract != null && uiInteract.transform.childCount > 0)
        {
            closetPromptCache = uiInteract.transform.GetChild(0).gameObject;
        }

        BuildStandaloneDoorPrompt();
    }

    void BuildStandaloneDoorPrompt()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        doorPromptUI = new GameObject(gameObject.name + "_DoorPrompt");
        doorPromptUI.transform.SetParent(canvas.transform, false);

        Image bg = doorPromptUI.AddComponent<Image>();
        bg.color = new Color(0.02f, 0.02f, 0.02f, 0.90f);

        Outline border = doorPromptUI.AddComponent<Outline>();
        border.effectColor = Color.white;
        border.effectDistance = new Vector2(2f, -2f);

        RectTransform rect = doorPromptUI.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.38f, 0.44f);
        rect.anchorMax = new Vector2(0.62f, 0.50f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        GameObject textObj = new GameObject("PromptText");
        textObj.transform.SetParent(doorPromptUI.transform, false);
        promptText = textObj.AddComponent<TextMeshProUGUI>();
        promptText.text = openPromptMessage;
        promptText.fontSize = 20;
        promptText.fontStyle = FontStyles.Bold;
        promptText.alignment = TextAlignmentOptions.Center;
        promptText.color = Color.white;

        RectTransform textRect = promptText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(6f, 2f);
        textRect.offsetMax = new Vector2(-6f, -2f);

        doorPromptUI.SetActive(false);
    }

    void Update()
    {
        bool canInteractWithDoor = false;

        if (playerTransform != null && !IsPlayerInAnyCloset())
        {
            Vector2 doorFlat = new Vector2(closedDoorCenter.x, closedDoorCenter.z);
            Vector2 playerFlat = new Vector2(playerTransform.position.x, playerTransform.position.z);
            float distToDoor = Vector2.Distance(doorFlat, playerFlat);

            if (distToDoor <= interactRange)
            {
                Vector3 lookDir = playerCamera != null ? playerCamera.transform.forward : playerTransform.forward;
                lookDir.y = 0f;
                Vector3 toDoor = new Vector3(closedDoorCenter.x - playerTransform.position.x, 0f, closedDoorCenter.z - playerTransform.position.z);

                if (lookDir.sqrMagnitude > 0.001f && toDoor.sqrMagnitude > 0.001f)
                {
                    float dot = Vector3.Dot(lookDir.normalized, toDoor.normalized);
                    if (dot >= 0.45f)
                    {
                        canInteractWithDoor = true;
                    }
                }
            }
        }

        // Prevent ClosetHiding from stealing the E keypress or overlapping prompts while looking at the door
        SetClosetsPaused(canInteractWithDoor);

        if (doorPromptUI != null)
        {
            doorPromptUI.SetActive(canInteractWithDoor);
            if (canInteractWithDoor && promptText != null)
            {
                promptText.text = isOpen ? closePromptMessage : openPromptMessage;
            }
        }

        if (canInteractWithDoor && Input.GetKeyDown(interactKey))
        {
            isOpen = !isOpen;
        }

        if (doorCollider != null)
        {
            doorCollider.enabled = !isOpen;
        }

        Quaternion targetRot = isOpen ? openRotation : closedRotation;
        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRot, Time.deltaTime * swingSpeed);
    }

    void SetClosetsPaused(bool pause)
    {
        if (allClosets == null || allClosets.Length == 0)
            allClosets = FindObjectsByType<ClosetHiding>(FindObjectsSortMode.None);

        if (pause)
        {
            foreach (ClosetHiding closet in allClosets)
            {
                if (closet != null && !closet.IsPlayerInside && closet.enabled)
                    closet.enabled = false;
            }
            if (closetPromptCache != null && closetPromptCache.activeSelf)
                closetPromptCache.SetActive(false);

            suppressedCloset = true;
        }
        else if (suppressedCloset)
        {
            foreach (ClosetHiding closet in allClosets)
            {
                if (closet != null && !closet.enabled)
                    closet.enabled = true;
            }
            suppressedCloset = false;
        }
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
}