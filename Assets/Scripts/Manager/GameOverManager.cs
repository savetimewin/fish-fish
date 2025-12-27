using Player;
using UnityEngine;
using UI;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Rooms;

namespace Manager
{
    public class GameOverManager : MonoBehaviour
    {
        [Header("Game Over")]
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button mainMenuButton;
        // [SerializeField] private Button quitButton;
        
        [Header("Name Input")]
        [SerializeField] private GameObject nameInputPanel;
        [SerializeField] private TMP_InputField nameInputField;
        [SerializeField] private Button submitButton;
        [SerializeField] private TextMeshProUGUI statsText;
        
        [Header("Leaderboard")]
        [SerializeField] private LeaderboardUI leaderboardUI;
        
        private bool scoreSubmitted = false;

        private void Start()
        {
            if (gameOverPanel) gameOverPanel.SetActive(false);
            if (nameInputPanel) nameInputPanel.SetActive(false);
            
            // Setup retry button
            if (retryButton != null)
            {
                retryButton.onClick.AddListener(OnRetryPressed);
            }

            // Setup main menu button
            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.AddListener(OnMainMenuPressed);
            }

            // Setup submit button
            if (submitButton != null)
            {
                submitButton.onClick.AddListener(OnSubmitScore);
            }
            
            // Setup leaderboard UI reference
            if (leaderboardUI == null)
            {
                leaderboardUI = FindFirstObjectByType<LeaderboardUI>();
            }

            Debug.Log("GameOverManager initialized");
        }
        public void GameOver()
        {
            Time.timeScale = 0f;
            scoreSubmitted = false;

            // Stop and log final playtime
            float finalPlaytime = 0f;
            if (GlobalPlaytimeManager.Instance != null)
            {
                finalPlaytime = GlobalPlaytimeManager.Instance.StopTimer();
                string formattedTime = GlobalPlaytimeManager.Instance.GetFormattedPlaytimeDetailed();
                Debug.Log($"[GameOverManager] Game Over! Total Combat Playtime: {formattedTime} ({finalPlaytime:F2}s)");
            }

            // Get stage info
            int stageReached = 0;
            int levelReached = 0;
            int totalRoomsCleared = 0;
            
            var roomSequenceManager = FindFirstObjectByType<RoomSequenceManager>();
            if (roomSequenceManager != null)
            {
                stageReached = roomSequenceManager.CurrentStage;
                levelReached = roomSequenceManager.CurrentLevel;
                totalRoomsCleared = (stageReached - 1) * 3 + levelReached; // Approximate calculation
            }
            
            // Get coins
            int coins = 0;
            var player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                coins = player.coins;
            }

            // Hide game over panel initially
            if (gameOverPanel)
                gameOverPanel.SetActive(false);
            
            // Show name input panel
            if (nameInputPanel)
            {
                nameInputPanel.SetActive(true);
                
                // Display stats
                if (statsText != null)
                {
                    statsText.text = $"<b>Game Over!</b>\n\n" +
                                   $"Stage Reached: <color=#FFD700>{stageReached}-{levelReached}</color>\n" +
                                   $"Rooms Cleared: <color=#FFD700>{totalRoomsCleared}</color>\n" +
                                   $"Coins Collected: <color=#FFD700>{coins}</color>\n" +
                                   $"Time: <color=#FFD700>{GlobalPlaytimeManager.Instance?.GetFormattedPlaytime() ?? "00:00"}</color>\n\n" +
                                   $"Enter your name for the leaderboard:";
                }
                
                // Focus on input field
                if (nameInputField != null)
                {
                    nameInputField.text = "";
                    nameInputField.Select();
                    nameInputField.ActivateInputField();
                }
            }

            // Log session end for analytics
            if (AnalyticsManager.Instance != null)
            {
                AnalyticsManager.Instance.LogSessionEndEvent();
            }

            Debug.Log("Game Over");
        }

        public void OnRetryPressed()
        {
            // Reset global playtime timer for new game
            if (GlobalPlaytimeManager.Instance != null)
            {
                GlobalPlaytimeManager.Instance.ResetTimer();
            }
            
            Debug.Log("[GameOverManager] Retry pressed — reloading gameplay scene");

            // Refresh session ID before restarting
            SessionID.Refresh();

            var currentScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(currentScene.buildIndex);
            
            Debug.Log($"Reload Scene (Icx: {currentScene.buildIndex}, Name: {currentScene.name})");
            Time.timeScale = 1f;
        }

        /// <summary>
        /// Called when the Main Menu button is pressed.
        /// </summary>
        public void OnMainMenuPressed()
        {
            Debug.Log("[GameOverManager] Main Menu pressed — loading Lobby scene");
            Time.timeScale = 1f;
            SceneManager.LoadScene("Scenes/Lobby");
        }

        /// <summary>
        /// Called when the Quit button is pressed.
        /// Quits the game (or stops Play mode in the editor).
        /// </summary>
        public void OnQuitPressed()
        {
            Debug.Log("[GameOverManager] Quit pressed — exiting game");

            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #else
            Application.Quit();
            #endif
        }
        
        /// <summary>
        /// Called when player submits their name for the leaderboard.
        /// </summary>
        public void OnSubmitScore()
        {
            if (scoreSubmitted)
            {
                Debug.LogWarning("[GameOverManager] Score already submitted!");
                return;
            }
            
            string playerName = nameInputField != null ? nameInputField.text : "Anonymous";
            
            if (string.IsNullOrWhiteSpace(playerName))
            {
                playerName = "Anonymous";
            }
            
            // Get game stats
            float playtime = GlobalPlaytimeManager.Instance?.TotalPlaytime ?? 0f;
            
            int stageReached = 0;
            int levelReached = 0;
            int totalRoomsCleared = 0;
            int coins = 0;
            
            var roomSequenceManager = FindFirstObjectByType<RoomSequenceManager>();
            if (roomSequenceManager != null)
            {
                stageReached = roomSequenceManager.CurrentStage;
                levelReached = roomSequenceManager.CurrentLevel;
                totalRoomsCleared = (stageReached - 1) * 3 + levelReached;
            }
            
            var player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                coins = player.coins;
            }
            
            // Submit to leaderboard
            if (LeaderboardManager.Instance != null)
            {
                LeaderboardManager.Instance.SubmitScore(playerName, stageReached, levelReached, totalRoomsCleared, playtime, coins);
                scoreSubmitted = true;
                
                Debug.Log($"[GameOverManager] Submitted score: {playerName} - Stage {stageReached}-{levelReached}, Time: {playtime:F2}s");
                
                // Subscribe to save completion
                LeaderboardManager.Instance.OnEntrySaved += OnScoreSaved;
            }
            else
            {
                Debug.LogError("[GameOverManager] LeaderboardManager instance not found!");
                ShowGameOverPanel();
            }
        }
        
        /// <summary>
        /// Called when score is saved to Firebase.
        /// </summary>
        private void OnScoreSaved(bool success)
        {
            LeaderboardManager.Instance.OnEntrySaved -= OnScoreSaved;
            
            if (success)
            {
                Debug.Log("[GameOverManager] Score saved successfully!");
            }
            else
            {
                Debug.LogWarning("[GameOverManager] Failed to save score, but continuing...");
            }
            
            // Show leaderboard
            ShowLeaderboard();
        }
        
        /// <summary>
        /// Shows the leaderboard after score submission.
        /// </summary>
        private void ShowLeaderboard()
        {
            // Hide name input panel
            if (nameInputPanel)
            {
                nameInputPanel.SetActive(false);
            }
            
            // Show leaderboard
            if (leaderboardUI != null)
            {
                leaderboardUI.OpenLeaderboard();
            }
            else
            {
                Debug.LogWarning("[GameOverManager] LeaderboardUI not found, showing game over panel instead");
                ShowGameOverPanel();
            }
        }
        
        /// <summary>
        /// Shows the game over panel with retry button.
        /// </summary>
        private void ShowGameOverPanel()
        {
            if (nameInputPanel)
            {
                nameInputPanel.SetActive(false);
            }
            
            if (gameOverPanel)
            {
                gameOverPanel.SetActive(true);
            }
            
            // // Hide quit button
            // if (quitButton != null)
            // {
            //     quitButton.gameObject.SetActive(false);
            // }
        }
        
        /// <summary>
        /// Shows the game over panel when called from leaderboard (public access).
        /// </summary>
        public void ShowGameOverPanelFromLeaderboard()
        {
            ShowGameOverPanel();
        }
    }
}