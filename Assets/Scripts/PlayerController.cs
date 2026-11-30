using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float walkSpeed = 3.5f;
    public float sprintSpeed = 6.0f;
    public float crouchSpeed = 1.8f;
    public float jumpHeight = 1.1f;
    public float gravity = -20f;

    [Header("Over-the-Shoulder Camera")]
    public Transform cameraPivot;       // จุดหมุนระดับไหล่ (สร้าง Empty Object ลูกของ Player)
    public Transform mainCamera;        // ตัวกล้อง Main Camera (ลูกของ cameraPivot)
    public float mouseSensitivity = 2.0f;
    public float minPitch = -40f;
    public float maxPitch = 65f;

    [Header("Zoom Settings (จำกัดระยะซูมไม่ให้โกง)")]
    public bool enableZoom = true;
    public float zoomStepSpeed = 4f;     // ความเร็วตอนหมุนลูกกลิ้งซูม
    public float minZoomDistance = 1.0f; // ซูมเข้าใกล้สุด
    public float maxZoomDistance = 2.6f; // ถอยออกไกลสุด (จำกัดไม่ให้เห็นทั้งแมป)
    public float defaultZoomDistance = 1.8f;

    [Header("Camera Offset & Wall Collision")]
    public Vector3 shoulderDirectionOffset = new Vector3(0.55f, 0.15f, -1f); // ทิศทางเยื้องไหล่ขวา
    public LayerMask wallLayers;        // เลือก Layer ของกำแพง/ฉาก (ห้ามเลือก Layer ของ Player)
    public float cameraRadius = 0.25f;   // รัศมีกันกล้องชนขอบกำแพง
    public float cameraSmoothSpeed = 15f;

    private CharacterController controller;
    private Vector3 velocity;
    private float pitch = 0f;
    private float desiredZoomDistance;
    private float currentCamDistance;

    void Start()
    {
        controller = GetComponent<CharacterController>();

        if (mainCamera == null && Camera.main != null)
            mainCamera = Camera.main.transform;

        desiredZoomDistance = Mathf.Clamp(defaultZoomDistance, minZoomDistance, maxZoomDistance);
        currentCamDistance = desiredZoomDistance;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        HandleLook();
        HandleZoomInput();
        HandleMovement();
    }

    void LateUpdate()
    {
        HandleOverShoulderCamera();
    }

    void HandleLook()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        // หมุนตัวละครซ้าย-ขวาตามเมาส์
        transform.Rotate(Vector3.up * mouseX);

        // เงย-ก้มจุดหมุนที่ระดับไหล่
        pitch -= mouseY;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        if (cameraPivot != null)
        {
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }

    void HandleZoomInput()
    {
        if (!enableZoom) return;

        // หมุนลูกกลิ้งขึ้น (+scroll) = ซูมเข้า / หมุนลูกกลิ้งลง (-scroll) = ถอยออก
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.0001f)
        {
            desiredZoomDistance -= scroll * zoomStepSpeed;
            desiredZoomDistance = Mathf.Clamp(desiredZoomDistance, minZoomDistance, maxZoomDistance);
        }
    }

    void HandleMovement()
    {
        bool isGrounded = controller.isGrounded;

        if (isGrounded && velocity.y < 0f)
        {
            velocity.y = -2f;
        }

        // Left Shift = วิ่ง, Left Ctrl = ย่องเบา
        float currentSpeed = walkSpeed;
        if (Input.GetKey(KeyCode.LeftShift))
            currentSpeed = sprintSpeed;
        else if (Input.GetKey(KeyCode.LeftControl))
            currentSpeed = crouchSpeed;

        float moveX = Input.GetAxis("Horizontal");
        float moveZ = Input.GetAxis("Vertical");

        Vector3 moveDirection = transform.right * moveX + transform.forward * moveZ;
        if (moveDirection.sqrMagnitude > 1f)
            moveDirection.Normalize();

        controller.Move(moveDirection * currentSpeed * Time.deltaTime);

        // กระโดด
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        // แรงโน้มถ่วง
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    void HandleOverShoulderCamera()
    {
        if (cameraPivot == null || mainCamera == null) return;

        // 1. คำนวณจุดเป้าหมายตามระยะซูมและทิศทางไหล่
        Vector3 scaledOffset = shoulderDirectionOffset.normalized * desiredZoomDistance;
        Vector3 desiredWorldPos = cameraPivot.TransformPoint(scaledOffset);

        Vector3 toDesired = desiredWorldPos - cameraPivot.position;
        float maxDist = toDesired.magnitude;
        Vector3 dirToCam = maxDist > 0.0001f ? toDesired / maxDist : -cameraPivot.forward;

        float targetDist = maxDist;

        // 2. ใช้ SphereCast เช็กกำแพงจาก CameraPivot ไปยังกล้อง
        if (Physics.SphereCast(cameraPivot.position, cameraRadius, dirToCam, out RaycastHit hit, maxDist, wallLayers, QueryTriggerInteraction.Ignore))
        {
            targetDist = Mathf.Max(0.15f, hit.distance - 0.05f);
        }

        // ดึงระยะกล้องเข้าหาตัวละครไวขึ้นเมื่อชนกำแพง เพื่อกันทะลุไปอีกฝั่ง
        float lerpSpeed = targetDist < currentCamDistance ? cameraSmoothSpeed * 2f : cameraSmoothSpeed;
        currentCamDistance = Mathf.Lerp(currentCamDistance, targetDist, Time.deltaTime * lerpSpeed);

        Vector3 finalCamPos = cameraPivot.position + dirToCam * currentCamDistance;

        // 3. เช็กซ้ำจากจุดศูนย์กลางตัวละครไปที่ตำแหน่งกล้องสุดท้าย
        Vector3 playerCenter = transform.position + Vector3.up * (controller.height * 0.5f);
        Vector3 fromCenterToCam = finalCamPos - playerCenter;
        float centerToCamDist = fromCenterToCam.magnitude;

        if (centerToCamDist > 0.001f && Physics.Raycast(playerCenter, fromCenterToCam.normalized, out RaycastHit centerHit, centerToCamDist, wallLayers, QueryTriggerInteraction.Ignore))
        {
            finalCamPos = centerHit.point - fromCenterToCam.normalized * 0.12f;
        }

        mainCamera.position = finalCamPos;

        // ให้กล้องหันไปมองจุดด้านหน้าตัวละคร
        Vector3 lookTarget = cameraPivot.position + cameraPivot.forward * 10f;
        mainCamera.LookAt(lookTarget);
    }
}