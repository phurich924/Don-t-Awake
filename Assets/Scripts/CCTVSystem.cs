
using UnityEngine;

public class CCTVSystem : MonoBehaviour
{
    [Header("Camera Settings")]
    public Camera playerCamera;
    public Camera[] cctvCameras;

    [Header("CCTV Lights")]
    public Light[] cctvLights;

    [Header("Player Settings")]
    public Transform player;
    public MonoBehaviour playerMovement;

    public float interactDistance = 2.5f;

    private bool isViewing = false;
    private bool isNearNotebook = false;
    private int currentCamera = 0;

    void Start()
    {
        // ปิดกล้อง CCTV ทั้งหมด
        foreach (Camera cam in cctvCameras)
        {
            if (cam != null)
                cam.enabled = false;
        }

        // ปิดไฟ CCTV ทั้งหมด
        foreach (Light light in cctvLights)
        {
            if (light != null)
                light.enabled = false;
        }

        if (playerCamera != null)
            playerCamera.enabled = true;
    }

    void Update()
    {
        if (!isViewing)
        {
            if (player == null) return;

            float distance = Vector3.Distance(
                player.position,
                transform.position
            );

            isNearNotebook = distance <= interactDistance;

            if (isNearNotebook && Input.GetKeyDown(KeyCode.E))
                OpenCCTV();

            return;
        }

        if (Input.GetKeyDown(KeyCode.D))
            NextCamera();

        if (Input.GetKeyDown(KeyCode.A))
            PreviousCamera();

        if (Input.GetKeyDown(KeyCode.Escape))
            CloseCCTV();
    }

    void OnGUI()
    {
        if (isNearNotebook && !isViewing)
        {
            float width = 440f;
            float height = 56f;

            Rect rect = new Rect(
                (Screen.width - width) / 2,
                Screen.height * 0.38f,
                width,
                height
            );

            GUI.color = new Color(0.2f, 0.2f, 0.2f, 0.9f);
            GUI.Box(rect, "");

            GUI.color = Color.white;

            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.fontSize = 16;
            style.alignment = TextAnchor.MiddleCenter;
            style.normal.textColor = Color.white;

            GUI.Label(rect, "[E] Open Security Cameras", style);
        }
    }

    // เปิดกล้อง
    void OpenCCTV()
    {
        if (cctvCameras == null ||
            cctvCameras.Length == 0)
            return;

        isViewing = true;
        currentCamera = 0;

        if (playerCamera != null)
            playerCamera.enabled = false;

        if (playerMovement != null)
            playerMovement.enabled = false;

        EnableCamera(currentCamera);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // เปิดกล้องและไฟของกล้องที่เลือก
    void EnableCamera(int index)
    {
        if (index < 0 || index >= cctvCameras.Length)
            return;

        if (cctvCameras[index] != null)
            cctvCameras[index].enabled = true;

        if (cctvLights != null &&
            index < cctvLights.Length &&
            cctvLights[index] != null)
        {
            cctvLights[index].enabled = true;
        }
    }

    // ปิดกล้องและไฟของกล้องที่เลือก
    void DisableCamera(int index)
    {
        if (index < 0 || index >= cctvCameras.Length)
            return;

        if (cctvCameras[index] != null)
            cctvCameras[index].enabled = false;

        if (cctvLights != null &&
            index < cctvLights.Length &&
            cctvLights[index] != null)
        {
            cctvLights[index].enabled = false;
        }
    }

    // กล้องถัดไป
    void NextCamera()
    {
        DisableCamera(currentCamera);

        currentCamera++;

        if (currentCamera >= cctvCameras.Length)
            currentCamera = 0;

        EnableCamera(currentCamera);
    }

    // กล้องก่อนหน้า
    void PreviousCamera()
    {
        DisableCamera(currentCamera);

        currentCamera--;

        if (currentCamera < 0)
            currentCamera = cctvCameras.Length - 1;

        EnableCamera(currentCamera);
    }

    // ออกจากกล้อง
    void CloseCCTV()
    {
        DisableCamera(currentCamera);

        if (playerCamera != null)
            playerCamera.enabled = true;

        if (playerMovement != null)
            playerMovement.enabled = true;

        isViewing = false;
        isNearNotebook = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
