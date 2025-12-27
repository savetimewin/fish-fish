using UnityEngine;

namespace Manager
{
    /// <summary>
    /// Ultra-simple tutorial integration - just add this to any GameObject in your scene
    /// No setup required, automatically creates everything needed
    /// </summary>
    public class SimpleTutorialIntegration : MonoBehaviour
    {
        private UI.TutorialUI tutorialUI;

        private void Start()
        {
            // Create tutorial UI directly in code (no prefab needed)
            // CreateTutorialUI();
        }

        private void Update()
        {
            // Global T key listener so toggle works even when panel is inactive
            // if (Input.GetKeyDown(KeyCode.T) && tutorialUI != null)
            // {
            //     tutorialUI.ToggleTutorial();
            // }
        }

        private void CreateTutorialUI()
        {
            // Ensure Canvas exists (create if missing)
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (!canvas)
            {
                GameObject canvasGO = new GameObject("Canvas");
                canvas = canvasGO.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 1f; // prefer height
                canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            }

            // Ensure EventSystem exists (create if missing)
            if (!FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>())
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            // Create tutorial panel
            GameObject tutorialPanel = new GameObject("TutorialPanel");
            tutorialPanel.transform.SetParent(canvas.transform, false);
            
            // Add RectTransform
            RectTransform rectTransform = tutorialPanel.AddComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.sizeDelta = new Vector2(800, 600);
            rectTransform.anchoredPosition = Vector2.zero;

            // Add background
            UnityEngine.UI.Image background = tutorialPanel.AddComponent<UnityEngine.UI.Image>();
            background.color = new Color(0, 0, 0, 0.8f);

            // Add TutorialUI component
            tutorialUI = tutorialPanel.AddComponent<UI.TutorialUI>();
            
            // Set up the tutorial UI references
            tutorialUI.SetTutorialPanel(tutorialPanel);

            // Create title
            GameObject title = new GameObject("Title");
            title.transform.SetParent(tutorialPanel.transform, false);
            RectTransform titleRect = title.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0, 1);
            titleRect.anchorMax = new Vector2(1, 1);
            titleRect.anchoredPosition = new Vector2(0, -30);
            titleRect.sizeDelta = new Vector2(0, 50);
            
            TMPro.TextMeshProUGUI titleText = title.AddComponent<TMPro.TextMeshProUGUI>();
            titleText.text = "TUTORIAL - CONTROLS & REWARDS";
            titleText.fontSize = 32; // ~10% smaller
            titleText.enableAutoSizing = true;
            titleText.fontSizeMin = 20;
            titleText.fontSizeMax = 44;
            titleText.fontStyle = TMPro.FontStyles.Bold;
            titleText.alignment = TMPro.TextAlignmentOptions.Center;
            titleText.color = Color.white;

            // Create controls text
            GameObject controlsText = new GameObject("ControlsText");
            controlsText.transform.SetParent(tutorialPanel.transform, false);
            RectTransform controlsRect = controlsText.AddComponent<RectTransform>();
            controlsRect.anchorMin = new Vector2(0, 0.5f);
            controlsRect.anchorMax = new Vector2(0.5f, 1);
            controlsRect.anchoredPosition = new Vector2(0, -50);
            controlsRect.sizeDelta = new Vector2(-10, -100);
            
            TMPro.TextMeshProUGUI controlsTextComponent = controlsText.AddComponent<TMPro.TextMeshProUGUI>();
            controlsTextComponent.text = @"CONTROLS:
• WASD - Move around
• Mouse - Aim fishing rod
• Left Click + Hold - Charge fishing cast
• Left Click Release - Cast bobber
• Space - Reel in fish (during minigame)
• Right Click / ESC - Cancel fishing
• T - Toggle this tutorial";
            controlsTextComponent.fontSize = 20;
            controlsTextComponent.enableAutoSizing = true;
            controlsTextComponent.fontSizeMin = 14;
            controlsTextComponent.fontSizeMax = 28;
            controlsTextComponent.color = Color.white;

            // Create rewards text
            GameObject rewardsText = new GameObject("RewardsText");
            rewardsText.transform.SetParent(tutorialPanel.transform, false);
            RectTransform rewardsRect = rewardsText.AddComponent<RectTransform>();
            rewardsRect.anchorMin = new Vector2(0.5f, 0.5f);
            rewardsRect.anchorMax = new Vector2(1, 1);
            rewardsRect.anchoredPosition = new Vector2(0, -50);
            rewardsRect.sizeDelta = new Vector2(-10, -100);
            
            TMPro.TextMeshProUGUI rewardsTextComponent = rewardsText.AddComponent<TMPro.TextMeshProUGUI>();
            rewardsTextComponent.text = @"FISH REWARDS:
• Goldfish - 3 Coins, 1 EXP
• Bass - 6 Coins, 3 EXP
• Shark - 10 Coins, 5 EXP

Higher tier fish give better rewards!
Use coins to upgrade your fishing rod.";
            rewardsTextComponent.fontSize = 20;
            rewardsTextComponent.enableAutoSizing = true;
            rewardsTextComponent.fontSizeMin = 14;
            rewardsTextComponent.fontSizeMax = 28;
            rewardsTextComponent.fontStyle = TMPro.FontStyles.Bold;
            rewardsTextComponent.color = Color.white;

            // Set up TutorialUI references
            tutorialUI.SetControlsText(controlsTextComponent);
            tutorialUI.SetRewardsText(rewardsTextComponent);

            // Initially hide the tutorial
            tutorialPanel.SetActive(false);

            Debug.Log("Simple Tutorial Integration Complete! Press T to open tutorial.");
        }
    }
}
