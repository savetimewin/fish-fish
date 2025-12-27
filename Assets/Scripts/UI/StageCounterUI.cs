using TMPro;
using UnityEngine;
using Rooms;

namespace UI
{
    /// <summary>
    /// Displays the current stage number based on cleared enemy rooms.
    /// Shows "Stage 0" in tutorial and starting room, "Stage 1" for first room, etc.
    /// </summary>
    public class StageCounterUI : MonoBehaviour
    {
        [Header("UI References")]
    [SerializeField] private TMP_Text stageText;
    [SerializeField] private string stagePrefix = "Stage ";
    [SerializeField] private string separator = " - ";
    [SerializeField] private string levelPrefix = "Level ";
        
        [Header("Settings")]
        [SerializeField] private bool showZeroInTutorial = true;
        [SerializeField] private bool showZeroInStartingRoom = true;
        
        private RoomSequenceManager roomSequenceManager;
        private Tutorial.TutorialController tutorialController;
    private bool isInTutorial = false;
    private bool isInStartingRoom = true;
    private int lastKnownStage = 0;
    private int lastKnownLevel = 0;

        private void Awake()
        {
            EnsureTextReference();
        }

        private void Start()
        {
            FindReferences();
            if (roomSequenceManager != null)
            {
                lastKnownStage = roomSequenceManager.CurrentStage;
                lastKnownLevel = roomSequenceManager.CurrentLevel;
                UpdateStageDisplay(lastKnownStage, lastKnownLevel);
            }
            else
            {
                UpdateStageDisplay(0, 0);
            }

            CheckTutorialState();
        }

        private void OnEnable()
        {
            FindReferences();
            RoomSequenceManager.OnStageProgressed += HandleStageChanged;
        }

        private void OnDisable()
        {
            RoomSequenceManager.OnStageProgressed -= HandleStageChanged;
        }

        private void FindReferences()
        {
            if (roomSequenceManager == null)
            {
                roomSequenceManager = FindFirstObjectByType<RoomSequenceManager>();
            }
            
            if (tutorialController == null)
            {
                tutorialController = FindFirstObjectByType<Tutorial.TutorialController>();
            }
        }

        private void CheckTutorialState()
        {
            if (tutorialController != null)
            {
                isInTutorial = tutorialController.gameObject.activeInHierarchy;
            }
            
            if (roomSequenceManager != null)
            {
                var startingRoom = FindFirstObjectByType<StartingRoom.StartingRoomController>();
                isInStartingRoom = startingRoom != null && startingRoom.gameObject.activeInHierarchy;
            }
        }

        private void EnsureTextReference()
        {
            if (stageText == null)
            {
                stageText = GetComponent<TMP_Text>();
                if (stageText == null)
                {
                    stageText = GetComponentInChildren<TMP_Text>();
                }
            }
        }

        private void HandleStageChanged(int newStage, int newLevel)
        {
            CheckTutorialState();
            lastKnownStage = newStage;
            lastKnownLevel = newLevel;
            UpdateStageDisplay(newStage, newLevel);
        }

        private void UpdateStageDisplay(int stage, int level)
        {
            EnsureTextReference();
            
            if (stageText == null)
            {
                Debug.LogWarning("StageCounterUI: Stage text reference is null!", this);
                return;
            }

            int displayStage = stage;
            int displayLevel = level;
            
            // Tutorial mode: show current room number
            if (isInTutorial && tutorialController != null)
            {
                int currentTutorialRoom = tutorialController.CurrentRoom;
                displayStage = 0; // Tutorial is "Stage 0"
                displayLevel = currentTutorialRoom; // Room number (1-6)
            }
            else if (isInTutorial && showZeroInTutorial)
            {
                displayStage = 0;
                displayLevel = 0;
            }
            else if (isInStartingRoom && showZeroInStartingRoom)
            {
                displayStage = 0;
                displayLevel = 0;
            }

            string stageLabel = stagePrefix ?? string.Empty;
            string separatorLabel = separator ?? string.Empty;
            string levelLabel = levelPrefix ?? string.Empty;

            stageText.text = $"{stageLabel}{displayStage}{separatorLabel}{levelLabel}{Mathf.Max(displayLevel, 0)}";
        }

        private void Update()
        {
            // Tutorial mode: update based on tutorial room changes
            if (isInTutorial && tutorialController != null)
            {
                int currentTutorialRoom = tutorialController.CurrentRoom;
                if (currentTutorialRoom != lastKnownLevel)
                {
                    lastKnownStage = 0; // Tutorial is Stage 0
                    lastKnownLevel = currentTutorialRoom;
                    UpdateStageDisplay(lastKnownStage, lastKnownLevel);
                }
            }
            // Main game mode: update based on room sequence manager
            else if (roomSequenceManager != null && !isInTutorial && !isInStartingRoom)
            {
                int currentStage = roomSequenceManager.CurrentStage;
                int currentLevel = roomSequenceManager.CurrentLevel;

                if (currentStage != lastKnownStage || currentLevel != lastKnownLevel)
                {
                    lastKnownStage = currentStage;
                    lastKnownLevel = currentLevel;
                    UpdateStageDisplay(currentStage, currentLevel);
                }
            }
            
            CheckTutorialState();
        }
    }
}
