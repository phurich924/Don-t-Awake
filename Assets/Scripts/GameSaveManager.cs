using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class GameSaveData
{
    public bool hasData;
    public string slotTitle;
    public string timestamp;
    public int taskIndex;
    public float playerPosX;
    public float playerPosY;
    public float playerPosZ;
    public float playerRotY;
    public float elapsedSurvivalTime;
    public bool isSurvivalTimerRunning;
    public bool anomalyActive;
    public float anomalyPosX;
    public float anomalyPosY;
    public float anomalyPosZ;
    public List<string> inventoryItems = new List<string>();
}

public class GameSaveManager : MonoBehaviour
{
    public static GameSaveManager Instance { get; private set; }

    // Slot 0 = Autosave, Slots 1-3 = Manual Save Slots
    private const string SaveKeyPrefix = "DontAwake_SaveSlot_";

    void Awake()
    {
        Instance = this;
    }

    public bool HasSaveInSlot(int slotIndex)
    {
        string json = PlayerPrefs.GetString(SaveKeyPrefix + slotIndex, "");
        if (string.IsNullOrEmpty(json)) return false;
        GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
        return data != null && data.hasData;
    }

    public GameSaveData GetSlotData(int slotIndex)
    {
        string json = PlayerPrefs.GetString(SaveKeyPrefix + slotIndex, "");
        if (string.IsNullOrEmpty(json)) return null;
        return JsonUtility.FromJson<GameSaveData>(json);
    }

    public void SaveToSlot(int slotIndex)
    {
        // Don't overwrite save data while still on the Main Menu or during the intro phone call
        if (MainMenuManager.Instance != null && MainMenuManager.Instance.IsInMainMenu)
            return;
        if (IntroLoreManager.Instance != null && !IntroLoreManager.Instance.IsCallFinished)
            return;

        GameSaveData data = new GameSaveData();
        data.hasData = true;
        data.timestamp = DateTime.Now.ToString("MM/dd HH:mm");

        // 1. Task Progress
        int tIndex = GameTaskManager.Instance != null ? GameTaskManager.Instance.CurrentTaskIndex : 0;
        data.taskIndex = Mathf.Max(0, tIndex);

        string taskLabel = GetTaskLabel(data.taskIndex);
        string clockLabel = (NightClockManager.Instance != null && NightClockManager.Instance.clockText != null)
            ? NightClockManager.Instance.clockText.text
            : "12:00 AM";

        data.slotTitle = $"{taskLabel}  ({clockLabel})";

        // 2. Player Position & Rotation
        PlayerController pc = FindFirstObjectByType<PlayerController>();
        if (pc != null)
        {
            data.playerPosX = pc.transform.position.x;
            data.playerPosY = pc.transform.position.y;
            data.playerPosZ = pc.transform.position.z;
            data.playerRotY = pc.transform.eulerAngles.y;
        }

        // 3. Clock State
        if (NightClockManager.Instance != null)
        {
            data.elapsedSurvivalTime = NightClockManager.Instance.GetElapsedSurvivalTime();
            data.isSurvivalTimerRunning = NightClockManager.Instance.IsSurvivalTimerRunning();
        }

        // 4. Anomaly State & Position
        AnomalyPathFinding anomaly = FindFirstObjectByType<AnomalyPathFinding>(FindObjectsInactive.Include);
        if (anomaly != null)
        {
            data.anomalyActive = anomaly.gameObject.activeInHierarchy;
            data.anomalyPosX = anomaly.transform.position.x;
            data.anomalyPosY = anomaly.transform.position.y;
            data.anomalyPosZ = anomaly.transform.position.z;
        }

        // 5. Inventory Items
        if (PauseMenuManager.Instance != null)
        {
            data.inventoryItems = new List<string>(PauseMenuManager.Instance.GetCollectedItems());
        }

        string json = JsonUtility.ToJson(data);
        PlayerPrefs.SetString(SaveKeyPrefix + slotIndex, json);
        PlayerPrefs.Save();
    }

    public void TriggerAutosave()
    {
        SaveToSlot(0);
    }

    public bool LoadFromSlot(int slotIndex)
    {
        GameSaveData data = GetSlotData(slotIndex);
        if (data == null || !data.hasData) return false;

        // 1. Skip the intro phone call since player already answered it
        if (IntroLoreManager.Instance != null)
        {
            IntroLoreManager.Instance.SkipIntroForLoadedSave();
        }

        // 2. Restore Player Position (temporarily disable CharacterController if present so Unity doesn't block teleport)
        PlayerController pc = FindFirstObjectByType<PlayerController>();
        if (pc != null)
        {
            CharacterController cc = pc.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            pc.transform.position = new Vector3(data.playerPosX, data.playerPosY, data.playerPosZ);
            pc.transform.rotation = Quaternion.Euler(0f, data.playerRotY, 0f);

            if (cc != null) cc.enabled = true;
        }

        // 3. Hide items already picked up in earlier tasks
        TaskInteractable[] allItems = FindObjectsByType<TaskInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (TaskInteractable item in allItems)
        {
            if (item != null && item.requiredTaskIndex < data.taskIndex)
            {
                item.gameObject.SetActive(false);
            }
        }

        // 4. Restore Inventory
        if (PauseMenuManager.Instance != null && data.inventoryItems != null && data.inventoryItems.Count > 0)
        {
            PauseMenuManager.Instance.SetCollectedItems(data.inventoryItems);
        }

        // 5. Restore Task State & Anomaly
        if (GameTaskManager.Instance != null)
        {
            GameTaskManager.Instance.LoadSavedTaskState(
                data.taskIndex,
                data.anomalyActive,
                new Vector3(data.anomalyPosX, data.anomalyPosY, data.anomalyPosZ)
            );
        }

        // 6. Restore Night Clock
        if (NightClockManager.Instance != null)
        {
            NightClockManager.Instance.LoadClockState(data.isSurvivalTimerRunning, data.elapsedSurvivalTime);
        }

        return true;
    }

    public int GetMostRecentSlot()
    {
        // Prefer Autosave (0) if available, otherwise check Slots 1-3
        if (HasSaveInSlot(0)) return 0;
        for (int i = 1; i <= 3; i++)
        {
            if (HasSaveInSlot(i)) return i;
        }
        return -1;
    }

    string GetTaskLabel(int index)
    {
        switch (index)
        {
            case 0: return "TASK 01: Water Bottle";
            case 1: return "TASK 02: Hide";
            case 2: return "TASK 03: Battery";
            case 3: return "TASK 04: Food";
            default: return "SURVIVE UNTIL 6 AM";
        }
    }

    void OnApplicationQuit()
    {
        // Auto-save automatically if player closes the window mid-game
        TriggerAutosave();
    }
}