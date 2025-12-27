using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace UI
{
    /// <summary>
    /// Tutorial UI that shows controls and fish rewards when pressing T
    /// </summary>
    public class TutorialUI : MonoBehaviour
    {
        [Header("Tutorial Panel")]
        [SerializeField] private GameObject tutorialPanel;
        [SerializeField] private Button closeButton;
        
        [Header("Controls Section")]
        [SerializeField] private TMP_Text controlsText;
        
        [Header("Rewards Section")]
        [SerializeField] private TMP_Text rewardsText;
        
        private bool isTutorialOpen = false;
        
        // Public methods to set references programmatically
        public void SetTutorialPanel(GameObject panel) { tutorialPanel = panel; }
        public void SetControlsText(TMP_Text text) { controlsText = text; }
        public void SetRewardsText(TMP_Text text) { rewardsText = text; }

        private void Start()
        {
            // if (tutorialPanel) tutorialPanel.SetActive(false);
            //
            // if (closeButton) closeButton.onClick.AddListener(CloseTutorial);
            //
            // SetupTutorialContent();
        }

        private void Update()
        {
            // T key to toggle tutorial
            // if (Input.GetKeyDown(KeyCode.T))
            // {
            //     Debug.Log($"T key pressed! Tutorial currently open: {isTutorialOpen}");
            //     ToggleTutorial();
            // }
        }

        private void SetupTutorialContent()
        {
            if (controlsText)
            {
                controlsText.text = @"CONTROLS:
• WASD - Move around
• Mouse - Aim fishing rod
• Left Click + Hold - Charge fishing cast
• Left Click Release - Cast bobber
• Space - Reel in fish (during minigame)
• Right Click / ESC - Cancel fishing
• T - Toggle this tutorial";
            }

            if (rewardsText)
            {
                rewardsText.text = @"FISH REWARDS:
• Goldfish - 3 Coins, 1 EXP
• Bass - 6 Coins, 3 EXP  
• Shark - 10 Coins, 5 EXP

Higher tier fish give better rewards!
Use coins to upgrade your fishing rod.";
            }
        }

        public void ToggleTutorial()
        {
            Debug.Log($"ToggleTutorial called. Current state: {isTutorialOpen}, Panel exists: {tutorialPanel != null}");
            if (isTutorialOpen)
            {
                CloseTutorial();
            }
            else
            {
                OpenTutorial();
            }
        }

        public void OpenTutorial()
        {
            Debug.Log("OpenTutorial called");
            if (tutorialPanel)
            {
                tutorialPanel.SetActive(true);
                isTutorialOpen = true;
                Time.timeScale = 0f; // Pause game
                Debug.Log("Tutorial opened successfully");
            }
            else
            {
                Debug.LogError("Tutorial panel is null! Cannot open tutorial.");
            }
        }

        public void CloseTutorial()
        {
            Debug.Log("CloseTutorial called");
            if (tutorialPanel)
            {
                tutorialPanel.SetActive(false);
                isTutorialOpen = false;
                Time.timeScale = 1f; // Resume game
                Debug.Log("Tutorial closed successfully");
            }
            else
            {
                Debug.LogError("Tutorial panel is null! Cannot close tutorial.");
            }
        }
    }
}
