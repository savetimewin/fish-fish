using UnityEngine;
using UI;

namespace Manager
{
    /// <summary>
    /// Quick setup script to add tutorial functionality to any scene
    /// Just add this component to any GameObject in the scene
    /// </summary>
    public class QuickTutorialSetup : MonoBehaviour
    {
        [Header("Tutorial Setup")]
        [SerializeField] private GameObject tutorialPanelPrefab;
        
        private TutorialManager tutorialManager;

        private void Start()
        {
            SetupTutorial();
        }

        private void SetupTutorial()
        {
            // Create tutorial manager
            GameObject tutorialManagerObj = new GameObject("TutorialManager");
            tutorialManager = tutorialManagerObj.AddComponent<TutorialManager>();
            
            // Set the prefab reference
            if (tutorialPanelPrefab)
            {
                tutorialManager.GetType().GetField("tutorialPanelPrefab", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    ?.SetValue(tutorialManager, tutorialPanelPrefab);
            }
            else
            {
                // Try to find the prefab automatically
                tutorialPanelPrefab = Resources.Load<GameObject>("TutorialPanel");
                if (tutorialPanelPrefab)
                {
                    tutorialManager.GetType().GetField("tutorialPanelPrefab", 
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                        ?.SetValue(tutorialManager, tutorialPanelPrefab);
                }
            }

            Debug.Log("Quick Tutorial Setup Complete! Press T to open tutorial.");
        }
    }
}
