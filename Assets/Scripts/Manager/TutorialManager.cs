using UnityEngine;
using UI;

namespace Manager
{
    /// <summary>
    /// Simple tutorial manager that can be added to any scene
    /// Handles T key input and shows tutorial UI
    /// </summary>
    public class TutorialManager : MonoBehaviour
    {
        [Header("Tutorial UI")]
        [SerializeField] private GameObject tutorialPanelPrefab;
        [SerializeField] private UI.TutorialUI tutorialUI;
        public Canvas mainCanvas;
        
        private GameObject tutorialPanelInstance;

        private void Start()
        {
            // Create tutorial panel if prefab is assigned
            if (tutorialPanelPrefab && !tutorialPanelInstance)
            {
                CreateTutorialPanel();
            }
        }

        private void CreateTutorialPanel()
        {
            // Instantiate tutorial panel
            tutorialPanelInstance = Instantiate(tutorialPanelPrefab, mainCanvas.transform);
            tutorialUI = tutorialPanelInstance.GetComponent<UI.TutorialUI>();
            
            if (!tutorialUI)
            {
                // Add TutorialUI component if it doesn't exist
                tutorialUI = tutorialPanelInstance.AddComponent<UI.TutorialUI>();
            }

            Debug.Log("Tutorial system initialized! Press T to open tutorial.");
        }

        private void Update()
        {
            // T key to toggle tutorial
            if (Input.GetKeyDown(KeyCode.T))
            {
                if (tutorialUI)
                {
                    tutorialUI.ToggleTutorial();
                }
                else
                {
                    Debug.LogWarning("TutorialUI not found! Make sure tutorial panel is properly set up.");
                }
            }
        }
    }
}
