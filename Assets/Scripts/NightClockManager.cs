using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class NightClockManager : MonoBehaviour
{
    public static NightClockManager Instance { get; private set; }

    [Header("Clock Settings")]
    public TMP_Text clockText;
    public int startHour = 0;          // 0 = เที่ยงคืน (12:00 AM)
    public int endHour = 6;            // 6 = 06:00 AM (ชนะเมื่อถึงชั่วโมงนี้)
    public float realSecondsPerHour = 25f; // กี่วินาทีจริงต่อ 1 ชั่วโมงในเกม (25s x 6 = 150s ~ 2.5 นาที)

    [Header("End Game UI")]
    public GameObject winPanel;
    public GameObject gameOverPanel;

    private float hourTimer = 0f;
    private int currentHour;
    private bool isGameEnded = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        currentHour = startHour;
        if (winPanel != null) winPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        UpdateClockUI();
    }

    void Update()
    {
        if (isGameEnded) return;

        hourTimer += Time.deltaTime;
        if (hourTimer >= realSecondsPerHour)
        {
            hourTimer -= realSecondsPerHour;
            currentHour++;

            if (currentHour >= endHour)
            {
                currentHour = endHour;
                UpdateClockUI();
                TriggerWin();
                return;
            }

            UpdateClockUI();
        }
    }

    void UpdateClockUI()
    {
        if (clockText == null) return;
        string period = currentHour < 12 ? "AM" : "PM";
        int displayHour = currentHour % 12;
        if (displayHour == 0) displayHour = 12;
        clockText.text = $"{displayHour:00}:00 {period}";
    }

    public void TriggerWin()
    {
        if (isGameEnded) return;
        isGameEnded = true;
        UnlockCursor();
        if (winPanel != null) winPanel.SetActive(true);
    }

    public void TriggerGameOver()
    {
        if (isGameEnded) return;
        isGameEnded = true;
        UnlockCursor();
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
    }

    public void RestartScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}