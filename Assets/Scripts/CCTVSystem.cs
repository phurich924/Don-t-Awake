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

    [Header("Controls")]
    public KeyCode interactKey = KeyCode.E;

    private bool isViewing;
    private bool isNearTerminal;
    private int currentCamera;

    private GUIStyle promptStyle;
    private GUIStyle exitHintStyle;

    void Start()
    {
        if (cctvCameras != null)
        {
            foreach (Camera cam in cctvCameras)
            {
                if (cam != null)
                    cam.enabled = false;
            }
        }

        if (cctvLights != null)
        {
            foreach (Light light in cctvLights)
            {
                if (light != null)
                    light.enabled = false;
            }
        }

        if (playerCamera != null)
            playerCamera.enabled = true;
    }

    void Update()
    {
        if (!isViewing)
        {
            if (player == null) return;

            float distance = Vector3.Distance(player.position, transform.position);
            isNearTerminal = distance <= interactDistance;

            if (isNearTerminal && Input.GetKeyDown(interactKey))
                OpenCCTV();

            return;
        }

        if (Input.GetKeyDown(interactKey) || Input.GetKeyDown(KeyCode.Escape))
        {
            CloseCCTV();
            return;
        }

        if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            SwitchCamera(1);

        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            SwitchCamera(-1);
    }

    void OnGUI()
    {
        InitStyles();

        if (!isViewing && isNearTerminal)
        {
            Rect rect = new Rect((Screen.width - 440f) / 2f, Screen.height * 0.38f, 440f, 56f);
            GUI.color = new Color(0.2f, 0.2f, 0.2f, 0.9f);
            GUI.Box(rect, GUIContent.none);
            GUI.color = Color.white;
            GUI.Label(rect, $"[{interactKey}] Open Security Cameras", promptStyle);
        }
        else if (isViewing)
        {
            Rect hintRect = new Rect((Screen.width - 480f) / 2f, Screen.height - 65f, 480f, 40f);
            GUI.color = new Color(0.1f, 0.1f, 0.1f, 0.75f);
            GUI.Box(hintRect, GUIContent.none);
            GUI.color = Color.white;
            GUI.Label(hintRect, $"CAM {currentCamera + 1}/{cctvCameras.Length}  |  [A / D] Switch  |  [{interactKey}] Exit", exitHintStyle);
        }
    }

    void InitStyles()
    {
        if (promptStyle == null)
        {
            promptStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleCenter
            };
            promptStyle.normal.textColor = Color.white;
        }

        if (exitHintStyle == null)
        {
            exitHintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter
            };
            exitHintStyle.normal.textColor = Color.white;
        }
    }

    public void OpenCCTV()
    {
        if (cctvCameras == null || cctvCameras.Length == 0)
            return;

        isViewing = true;
        currentCamera = 0;

        if (playerCamera != null)
            playerCamera.enabled = false;

        if (playerMovement != null)
            playerMovement.enabled = false;

        SetCameraActive(currentCamera, true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void CloseCCTV()
    {
        SetCameraActive(currentCamera, false);

        if (playerCamera != null)
            playerCamera.enabled = true;

        if (playerMovement != null)
            playerMovement.enabled = true;

        isViewing = false;
        isNearTerminal = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void SwitchCamera(int direction)
    {
        if (cctvCameras == null || cctvCameras.Length == 0)
            return;

        SetCameraActive(currentCamera, false);

        currentCamera = (currentCamera + direction + cctvCameras.Length) % cctvCameras.Length;

        SetCameraActive(currentCamera, true);
    }

    void SetCameraActive(int index, bool active)
    {
        if (cctvCameras == null || index < 0 || index >= cctvCameras.Length)
            return;

        if (cctvCameras[index] != null)
            cctvCameras[index].enabled = active;

        if (cctvLights != null && index < cctvLights.Length && cctvLights[index] != null)
            cctvLights[index].enabled = active;
    }
}