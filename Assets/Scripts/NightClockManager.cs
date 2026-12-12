using UnityEngine;
using TMPro;

public class NightClockManager : MonoBehaviour
{
    public static NightClockManager Instance { get; private set; }

    [Header("Clock Settings")]
    public TMP_Text clockText;
    public int startHour = 0;
    public int endHour = 6;
    [Tooltip("How many real-world seconds each in-game hour (1 AM -> 6 AM) takes.")]
    public float realSecondsPerHour = 25f;

    [Header("End Game UI")]
    public GameObject winPanel;
    public GameObject gameOverPanel;

    private float elapsedSurvivalTime = 0f;
    private bool isSurvivalTimerRunning = false;
    private bool gameEnded = false;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    void Start()
    {
        if (winPanel != null) winPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        // Start frozen at 12:00 AM while player completes Tasks 01 - 04
        UpdateClockDisplay(startHour);
    }

    void Update()
    {
        if (gameEnded) return;

        // Automatically start ticking from 1:00 AM once all 4 tasks are done
        if (!isSurvivalTimerRunning)
        {
            if (GameTaskManager.Instance != null && GameTaskManager.Instance.AllTasksCompleted)
            {
                StartSurvivalFrom1AM();
            }
            return;
        }

        elapsedSurvivalTime += Time.deltaTime;
        int hoursPassed = Mathf.FloorToInt(elapsedSurvivalTime / realSecondsPerHour);
        int currentHour = 1 + hoursPassed;

        if (currentHour >= endHour)
        {
            UpdateClockDisplay(endHour);
            TriggerWin();
        }
        else
        {
            UpdateClockDisplay(currentHour);
        }
    }

    public void StartSurvivalFrom1AM()
    {
        if (isSurvivalTimerRunning) return;
        isSurvivalTimerRunning = true;
        elapsedSurvivalTime = 0f;
        UpdateClockDisplay(1); // Immediately jump from 12:00 AM to 1:00 AM
    }

    void UpdateClockDisplay(int hour)
    {
        if (clockText == null) return;

        int displayHour = (hour == 0) ? 12 : hour;
        clockText.text = displayHour + ":00 AM";
    }

    public void TriggerWin()
    {
        if (gameEnded) return;
        gameEnded = true;

        // Disable Anomaly so it can't kill the player after 6:00 AM
        AnomalyPathFinding anomaly = FindFirstObjectByType<AnomalyPathFinding>();
        if (anomaly != null) anomaly.gameObject.SetActive(false);

        if (winPanel != null) winPanel.SetActive(true);

        UnlockCursorAndPause();
    }

    public void TriggerGameOver()
    {
        if (gameEnded) return;
        gameEnded = true;

        if (gameOverPanel != null) gameOverPanel.SetActive(true);

        UnlockCursorAndPause();
    }

    void UnlockCursorAndPause()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;
    }
}