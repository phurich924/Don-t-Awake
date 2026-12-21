using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float walkSpeed = 3.5f;
    public float sprintSpeed = 6.0f;
    public float crouchSpeed = 1.8f;
    public float jumpHeight = 1.1f;
    public float gravity = -20.0f;

    [Header("Over-the-Shoulder Camera")]
    public Transform cameraPivot;
    public Camera mainCamera;
    public float mouseSensitivity = 2.0f;
    public float minPitch = -40.0f;
    public float maxPitch = 65.0f;

    [Header("Animator & Character Visuals")]
    public Animator playerAnimator;
    public Transform characterModel;
    public float characterTurnSpeed = 12.0f;
    public string speedParameterName = "Speed";

    private CharacterController characterController;
    private float verticalVelocity;
    private float cameraPitch;
    private bool isFrozenForJumpscare = false;

    void Awake()
    {
        characterController = GetComponent<CharacterController>();

        isFrozenForJumpscare = false;

        if (characterController != null)
            characterController.enabled = true;

        if (mainCamera == null)
            mainCamera = GetComponentInChildren<Camera>();

        if (playerAnimator == null)
            playerAnimator = GetComponentInChildren<Animator>();

        if (characterModel == null && playerAnimator != null)
            characterModel = playerAnimator.transform;
    }

    void OnEnable()
    {
        if (characterController == null)
            characterController = GetComponent<CharacterController>();

        if (playerAnimator == null)
            playerAnimator = GetComponentInChildren<Animator>();

        if (characterModel == null && playerAnimator != null)
            characterModel = playerAnimator.transform;
    }

    void Update()
    {
        if (isFrozenForJumpscare)
            return;

        if (MainMenuManager.Instance != null &&
            MainMenuManager.Instance.IsInMainMenu)
        {
            UpdateAnimatorSpeed(0f);
            return;
        }

        HandleMouseLook();
        HandleMovement();
    }

    void HandleMouseLook()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        transform.Rotate(Vector3.up * mouseX);

        cameraPitch -= mouseY;
        cameraPitch = Mathf.Clamp(cameraPitch, minPitch, maxPitch);

        if (cameraPivot != null)
        {
            cameraPivot.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }
        else if (mainCamera != null)
        {
            mainCamera.transform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }
    }

    void HandleMovement()
    {
        if (characterController == null) return;

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 moveInput = new Vector3(horizontal, 0f, vertical);
        if (moveInput.sqrMagnitude > 1f)
            moveInput.Normalize();

        Vector3 moveDir = transform.TransformDirection(moveInput);

        bool isCrouching = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
        bool isSprinting = !isCrouching && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));

        float targetSpeed = walkSpeed;
        if (isCrouching)
            targetSpeed = crouchSpeed;
        else if (isSprinting)
            targetSpeed = sprintSpeed;

        if (characterController.isGrounded)
        {
            if (verticalVelocity < -2f)
                verticalVelocity = -2f;

            if (Input.GetButtonDown("Jump"))
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        Vector3 horizontalMove = moveDir * targetSpeed;
        Vector3 finalVelocity = horizontalMove + Vector3.up * verticalVelocity;

        characterController.Move(finalVelocity * Time.deltaTime);

        if (characterModel != null && horizontalMove.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(horizontalMove.normalized, Vector3.up);
            characterModel.rotation = Quaternion.Slerp(
                characterModel.rotation,
                targetRot,
                Time.deltaTime * characterTurnSpeed
            );
        }

        float currentSpeed = horizontalMove.magnitude;
        UpdateAnimatorSpeed(currentSpeed);
    }

    void UpdateAnimatorSpeed(float speedValue)
    {
        if (playerAnimator == null)
            playerAnimator = GetComponentInChildren<Animator>();

        if (playerAnimator != null && playerAnimator.enabled && playerAnimator.runtimeAnimatorController != null)
        {
            playerAnimator.SetFloat(speedParameterName, speedValue);
        }
    }

    public void FreezeForJumpscare()
    {
        if (isFrozenForJumpscare)
            return;

        isFrozenForJumpscare = true;
        verticalVelocity = 0f;

        if (characterController != null)
            characterController.enabled = false;

        if (playerAnimator != null)
        {
            playerAnimator.applyRootMotion = false;
            playerAnimator.SetFloat(speedParameterName, 0f);
        }

        Debug.Log("PLAYER FROZEN AT: " + transform.position);
    }


}