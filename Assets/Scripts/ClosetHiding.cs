using UnityEngine;

public class ClosetHiding : MonoBehaviour
{
    [Header("Closet Points")]
    public Transform insidePoint;          // จุดยืน/จุดอ้างอิงในตู้
    public Transform exitPoint;            // จุดออกด้านหน้าตู้
    public Transform hideCameraPoint;      // จุดกล้อง First-Person ในตู้ (ลูกของ insidePoint)
    public KeyCode interactKey = KeyCode.E;

    [Header("Interaction & Inside Look")]
    public float interactRange = 5.0f;
    public float lookSensitivity = 2.0f;
    public float maxYawAngle = 55f;        // หันซ้าย-ขวาได้สูงสุดกี่องศาจากแนวหน้าตู้
    public float maxPitchAngle = 35f;      // ก้ม-เงยได้สูงสุดกี่องศา
    public float insideFOV = 52f;          // ซูมเข้าแบบ First-Person ตอนอยู่ในตู้
    public float transitionSpeed = 12f;

    [Header("Dynamic UI Prompt [E]")]
    public RectTransform promptUI;         // ลาก UI Image/Panel ปุ่ม E มาใส่
    public CanvasGroup promptCanvasGroup;  // ใส่ CanvasGroup ที่ปุ่ม E (ถ้าไม่มีสคริปต์จะเติมให้)
    public bool useScreenCenterPrompt = true;
    public Vector2 screenOffset = new Vector2(0f, -80f);
    public Vector3 promptWorldOffset = new Vector3(0f, 1.5f, 0f);
    public float promptPopSpeed = 14f;

    private bool isPlayerInside = false;
    public bool IsPlayerInside => isPlayerInside;

    private bool canInteractNow = false;

    private PlayerController playerController;
    private CharacterController characterController;
    private Transform playerTransform;
    private Camera mainCam;
    private Transform mainCamTransform;

    private Transform originalCamParent;
    private Vector3 originalCamLocalPos;
    private Quaternion originalCamLocalRot;
    private float originalCamFOV;

    private float insideYaw = 0f;
    private float insidePitch = 0f;
    private float currentPromptScale = 0f;

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
            playerController = playerObj.GetComponent<PlayerController>();
            characterController = playerObj.GetComponent<CharacterController>();
        }
        else
        {
            playerController = FindFirstObjectByType<PlayerController>();
            if (playerController != null)
            {
                playerTransform = playerController.transform;
                characterController = playerController.GetComponent<CharacterController>();
            }
        }

        mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCamTransform = mainCam.transform;
            originalCamFOV = mainCam.fieldOfView;
        }

        if (promptUI != null)
        {
            if (!promptUI.gameObject.activeSelf)
                promptUI.gameObject.SetActive(true);

            if (promptCanvasGroup == null)
            {
                promptCanvasGroup = promptUI.GetComponent<CanvasGroup>();
                if (promptCanvasGroup == null)
                    promptCanvasGroup = promptUI.gameObject.AddComponent<CanvasGroup>();
            }

            promptUI.localScale = Vector3.zero;
            promptCanvasGroup.alpha = 0f;
            promptCanvasGroup.blocksRaycasts = false;
            promptCanvasGroup.interactable = false;
        }
    }

    void Update()
    {
        if (playerTransform == null) return;

        if (!isPlayerInside)
        {
            Vector3 playerFlat = new Vector3(playerTransform.position.x, 0f, playerTransform.position.z);
            Vector3 closetFlat = new Vector3(transform.position.x, 0f, transform.position.z);
            float dist = Vector3.Distance(playerFlat, closetFlat);

            canInteractNow = dist <= interactRange;

            if (canInteractNow && Input.GetKeyDown(interactKey))
            {
                EnterCloset();
            }
        }
        else
        {
            canInteractNow = false;
            HandleInsideLook();

            if (Input.GetKeyDown(interactKey))
            {
                ExitCloset();
            }
        }

        UpdateDynamicPromptUI();
    }

    void EnterCloset()
    {
        if (insidePoint == null) return;

        isPlayerInside = true;
        insideYaw = 0f;
        insidePitch = 0f;

        if (characterController != null)
            characterController.enabled = false;

        if (playerController != null)
            playerController.enabled = false;

        playerTransform.position = insidePoint.position;
        playerTransform.rotation = insidePoint.rotation;

        if (mainCamTransform != null)
        {
            originalCamParent = mainCamTransform.parent;
            originalCamLocalPos = mainCamTransform.localPosition;
            originalCamLocalRot = mainCamTransform.localRotation;
            originalCamFOV = mainCam.fieldOfView;

            Transform targetCamHolder = hideCameraPoint != null ? hideCameraPoint : insidePoint;
            mainCamTransform.SetParent(targetCamHolder);
            mainCamTransform.localPosition = Vector3.zero;
            mainCamTransform.localRotation = Quaternion.identity;
        }
    }

    void HandleInsideLook()
    {
        if (mainCamTransform == null) return;

        float mouseX = Input.GetAxis("Mouse X") * lookSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * lookSensitivity;

        insideYaw += mouseX;
        insidePitch -= mouseY;

        insideYaw = Mathf.Clamp(insideYaw, -maxYawAngle, maxYawAngle);
        insidePitch = Mathf.Clamp(insidePitch, -maxPitchAngle, maxPitchAngle);

        Quaternion targetRot = Quaternion.Euler(insidePitch, insideYaw, 0f);
        mainCamTransform.localRotation = Quaternion.Slerp(mainCamTransform.localRotation, targetRot, Time.deltaTime * transitionSpeed);

        if (mainCam != null)
        {
            mainCam.fieldOfView = Mathf.Lerp(mainCam.fieldOfView, insideFOV, Time.deltaTime * transitionSpeed);
        }
    }

    void ExitCloset()
    {
        isPlayerInside = false;

        if (mainCam != null)
        {
            mainCam.fieldOfView = originalCamFOV;
        }

        if (mainCamTransform != null && originalCamParent != null)
        {
            mainCamTransform.SetParent(originalCamParent);
            mainCamTransform.localPosition = originalCamLocalPos;
            mainCamTransform.localRotation = originalCamLocalRot;
        }

        if (exitPoint != null)
        {
            playerTransform.position = exitPoint.position;
            playerTransform.rotation = exitPoint.rotation;
        }

        if (characterController != null)
            characterController.enabled = true;

        if (playerController != null)
            playerController.enabled = true;
    }

    void UpdateDynamicPromptUI()
    {
        if (promptUI == null) return;

        bool showPrompt = canInteractNow && !isPlayerInside;

        float targetScale = showPrompt ? 1f : 0f;
        float pulse = showPrompt ? 1f + Mathf.Sin(Time.time * 6f) * 0.06f : 0f;

        currentPromptScale = Mathf.Lerp(currentPromptScale, targetScale, Time.deltaTime * promptPopSpeed);
        promptUI.localScale = Vector3.one * (currentPromptScale * pulse);

        if (promptCanvasGroup != null)
        {
            float targetAlpha = showPrompt ? 1f : 0f;
            promptCanvasGroup.alpha = Mathf.Lerp(promptCanvasGroup.alpha, targetAlpha, Time.deltaTime * promptPopSpeed);
        }

        if (showPrompt || currentPromptScale > 0.01f)
        {
            if (useScreenCenterPrompt)
            {
                Vector3 centerPos = new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f) + (Vector3)screenOffset;
                promptUI.position = Vector3.Lerp(promptUI.position, centerPos, Time.deltaTime * 20f);
            }
            else if (mainCam != null)
            {
                Vector3 worldTarget = transform.position + promptWorldOffset;
                Vector3 screenPos = mainCam.WorldToScreenPoint(worldTarget);

                if (screenPos.z > 0f)
                {
                    promptUI.position = Vector3.Lerp(promptUI.position, screenPos, Time.deltaTime * 20f);
                }
                else if (promptCanvasGroup != null)
                {
                    promptCanvasGroup.alpha = 0f;
                }
            }
        }
    }
}