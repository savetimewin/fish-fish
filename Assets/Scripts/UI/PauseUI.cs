using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Manager;

namespace UI
{
    /// <summary>
    /// Pause UI that displays pause menu with Resume, Restart, and Quit buttons.
    /// </summary>
    public class PauseUI : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button quitButton;
        
        private void Start()
        {
            // Setup button listeners
            if (resumeButton != null)
            {
                resumeButton.onClick.AddListener(OnResumePressed);
            }
            
            if (restartButton != null)
            {
                restartButton.onClick.AddListener(OnRestartPressed);
            }
            
            if (quitButton != null)
            {
                quitButton.onClick.AddListener(OnQuitPressed);
            }
            
            // Set title text
            if (titleText != null)
            {
                titleText.text = "PAUSED";
            }
            
            // Hide pause panel at start
            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }
        }
        
        /// <summary>
        /// Called when Resume button is pressed.
        /// </summary>
        private void OnResumePressed()
        {
            Debug.Log("[PauseUI] Resume button pressed");
            
            if (PauseManager.Instance != null)
            {
                PauseManager.Instance.Resume();
            }
        }
        
        /// <summary>
        /// Called when Restart button is pressed.
        /// </summary>
        private void OnRestartPressed()
        {
            Debug.Log("[PauseUI] Restart button pressed");
            
            // Reset time scale before reloading scene
            Time.timeScale = 1f;
            
            // Reset global playtime timer for new game
            if (GlobalPlaytimeManager.Instance != null)
            {
                GlobalPlaytimeManager.Instance.ResetTimer();
            }
            
            // Reload current scene
            var currentScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(currentScene.buildIndex);
        }
        
        /// <summary>
        /// Called when Quit button is pressed.
        /// </summary>
        private void OnQuitPressed()
        {
            Debug.Log("[PauseUI] Quit button pressed");
            
            // Reset time scale
            Time.timeScale = 1f;
            
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #else
            Application.Quit();
            #endif
        }
        
        /// <summary>
        /// Public method to set references programmatically if needed.
        /// </summary>
        public void SetPausePanel(GameObject panel)
        {
            pausePanel = panel;
        }
    }
}

