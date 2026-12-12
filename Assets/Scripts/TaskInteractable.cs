using UnityEngine;
using TMPro;

public class TaskInteractable : MonoBehaviour
{
    [Header("Which Task Does This Complete?")]
    [Tooltip("0 = Task 01 (Water Bottle), 2 = Task 03 (Battery), 3 = Task 04 (Food)")]
    public int requiredTaskIndex = 0;

    [Header("Interaction Settings")]
    public KeyCode interactKey = KeyCode.E;
    public float interactRange = 2.8f;
    public string promptMessage = "[E] Grab Water Bottle";

    private Transform playerTransform;
    private GameObject itemPromptUI;
    private TMP_Text promptText;
    private bool pickedUp = false;

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }
        else
        {
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) playerTransform = pc.transform;
        }

        SetupDedicatedPrompt();
    }

    void SetupDedicatedPrompt()
    {
        GameObject uiRoot = GameObject.Find("UI Interact");
        if (uiRoot != null && uiRoot.transform.childCount > 0)
        {
            GameObject template = uiRoot.transform.GetChild(0).gameObject;
            itemPromptUI = Instantiate(template, uiRoot.transform);
            itemPromptUI.name = gameObject.name + "_Prompt";
            promptText = itemPromptUI.GetComponentInChildren<TMP_Text>(true);
            if (promptText != null) promptText.text = promptMessage;
            itemPromptUI.SetActive(false);
        }
    }

    void Update()
    {
        if (pickedUp || playerTransform == null || GameTaskManager.Instance == null)
            return;

        // Only allow interaction when this item's task is the active objective
        bool isCurrentObjective = GameTaskManager.Instance.CurrentTaskIndex == requiredTaskIndex;
        if (!isCurrentObjective)
        {
            if (itemPromptUI != null && itemPromptUI.activeSelf)
                itemPromptUI.SetActive(false);
            return;
        }

        float dist = Vector2.Distance(
            new Vector2(transform.position.x, transform.position.z),
            new Vector2(playerTransform.position.x, playerTransform.position.z)
        );

        bool inRange = dist <= interactRange;

        if (itemPromptUI != null)
        {
            itemPromptUI.SetActive(inRange);
        }

        if (inRange && Input.GetKeyDown(interactKey))
        {
            pickedUp = true;
            if (itemPromptUI != null)
                Destroy(itemPromptUI);

            if (PauseMenuManager.Instance != null)
                PauseMenuManager.Instance.AddItemToInventory(gameObject.name);

            GameTaskManager.Instance.CompleteCurrentTask();
            gameObject.SetActive(false);
        }
    }
}