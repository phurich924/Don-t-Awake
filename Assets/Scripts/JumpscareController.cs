using UnityEngine;

public class JumpscareController : MonoBehaviour
{
    [Header("Cameras")]
    public Camera playerCamera;
    public Camera jumpscareCamera;

    [Header("Player")]
    public Transform playerRoot;
    public PlayerController playerController;

    [Header("Audio")]
    public AudioListener playerAudioListener;
    public AudioListener jumpscareAudioListener;
    public AudioSource jumpscareAudioSource;
    public AudioClip jumpscareSound;

    [Header("Ghost Animation")]
    public Animator ghostAnimator;
    public string jumpscareTrigger = "Jumpscare";

    [Header("Jumpscare Light")]
    public Light jumpscareLight;

    private bool hasStarted = false;
    private bool gameOverTriggered = false;

    void Start()
    {
        // หา Player Camera
        if (playerCamera == null)
            playerCamera = Camera.main;

        // หา Player จาก Inspector
        if (playerRoot != null && playerController == null)
            playerController = playerRoot.GetComponent<PlayerController>();

        // เตรียม Audio Listener
        if (playerCamera != null && playerAudioListener == null)
            playerAudioListener = playerCamera.GetComponent<AudioListener>();

        if (jumpscareCamera != null && jumpscareAudioListener == null)
            jumpscareAudioListener = jumpscareCamera.GetComponent<AudioListener>();

        // เปิดกล้องผู้เล่น
        if (playerCamera != null)
            playerCamera.enabled = true;

        if (jumpscareCamera != null)
            jumpscareCamera.enabled = false;

        if (playerAudioListener != null)
            playerAudioListener.enabled = true;

        if (jumpscareAudioListener != null)
            jumpscareAudioListener.enabled = false;

        if (jumpscareLight != null)
        {
            jumpscareLight.enabled = false;
        }
    }

    public void StartJumpscare()
    {
        if (hasStarted)
            return;

        hasStarted = true;

        // ตรวจสอบ Player
        if (playerRoot == null)
        {
            Debug.LogError("ไม่ได้กำหนด Player Root ใน Inspector");
            return;
        }

        Debug.Log("PLAYER BEFORE JUMPSCARE: " + playerRoot.position);

        // หยุดการควบคุม Player โดยไม่ย้ายตำแหน่ง
        if (playerController != null)
            playerController.FreezeForJumpscare();
        else
            Debug.LogError("ไม่พบ PlayerController");

        // ปิดกล้องผู้เล่น
        if (playerCamera != null)
            playerCamera.enabled = false;

        if (playerAudioListener != null)
            playerAudioListener.enabled = false;

        if (jumpscareLight != null)
        {
            jumpscareLight.enabled = true;
        }

        // เปิดกล้อง Jumpscare
        if (jumpscareCamera != null)
            jumpscareCamera.enabled = true;

        if (jumpscareAudioListener != null)
            jumpscareAudioListener.enabled = true;

        // เล่นเสียง
        if (jumpscareAudioSource != null && jumpscareSound != null)
            jumpscareAudioSource.PlayOneShot(jumpscareSound);
        else
            Debug.LogWarning("ยังไม่ได้กำหนด Jumpscare AudioSource หรือ AudioClip");

        // เล่น Animation ผี
        if (ghostAnimator != null)
            ghostAnimator.SetTrigger(jumpscareTrigger);
        else
        {
            Debug.LogError("ไม่พบ Ghost Animator");
            FinishJumpscare();
        }

        Debug.Log("PLAYER AFTER JUMPSCARE: " + playerRoot.position);
    }

    public void FinishJumpscare()
    {
        if (gameOverTriggered)
            return;

        gameOverTriggered = true;

        if (NightClockManager.Instance != null)
            NightClockManager.Instance.TriggerGameOver();
        else
            Debug.LogError("ไม่พบ NightClockManager");
    }
}