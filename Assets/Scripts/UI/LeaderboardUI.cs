using System.Collections.Generic;
using Manager;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Displays the leaderboard UI with top scores.
    /// Shows player name, stage reached, and playtime.
    /// </summary>
    public class LeaderboardUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject leaderboardPanel;
        [SerializeField] private Transform leaderboardContent;
        [SerializeField] private GameObject leaderboardEntryPrefab;
        [SerializeField] private Button closeButton;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI loadingText;
        
        [Header("Game Over")]
        [SerializeField] private bool ingameMode = false;
        [SerializeField] private Manager.GameOverManager gameOverManager;
        
        [Header("Settings")]
        [SerializeField] private int maxDisplayedEntries = 10;
        [SerializeField] private Color highlightColor = Color.yellow;

        private Color[] colors = new Color[]
        {
            new Color(0f, 0f, 0f, 0f),                       
            new Color(1.00f, 0.84f, 0.00f),  // Gold
            new Color(0.90f, 0.90f, 0.95f),  // Silver
            new Color(0.80f, 0.50f, 0.20f)  // Bronze
        };
        private List<GameObject> spawnedEntries = new List<GameObject>();
        private string currentSessionId;
        
        private void Start()
        {
            if (leaderboardPanel != null)
            {
                leaderboardPanel.SetActive(false);
            }
            
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(CloseLeaderboard);
            }
            
            // Subscribe to leaderboard loaded event
            if (LeaderboardManager.Instance != null)
            {
                LeaderboardManager.Instance.OnLeaderboardLoaded += DisplayLeaderboard;
            }
            
            // Find GameOverManager if not assigned
            if (ingameMode && gameOverManager == null)
            {
                gameOverManager = FindFirstObjectByType<Manager.GameOverManager>();
            } 
            
            currentSessionId = SessionID.Get();

            if (!ingameMode) {
                OpenLeaderboard();
            }
        }
        
        private void OnDestroy()
        {
            if (LeaderboardManager.Instance != null)
            {
                LeaderboardManager.Instance.OnLeaderboardLoaded -= DisplayLeaderboard;
            }
        }
        
        /// <summary>
        /// Opens the leaderboard and loads data from Firebase.
        /// </summary>
        public void OpenLeaderboard()
        {
            if (leaderboardPanel != null)
            {
                leaderboardPanel.SetActive(true);
            }
            
            if (loadingText != null)
            {
                loadingText.gameObject.SetActive(true);
                loadingText.text = "Loading leaderboard...";
            }
            
            // Clear existing entries
            ClearLeaderboard();
            
            // Load leaderboard from Firebase
            if (LeaderboardManager.Instance != null)
            {
                LeaderboardManager.Instance.LoadLeaderboard();
            }
            else
            {
                Debug.LogError("[LeaderboardUI] LeaderboardManager instance not found!");
                if (loadingText != null)
                {
                    loadingText.text = "Error: Leaderboard Manager not found";
                }
            }
        }
        
        /// <summary>
        /// Closes the leaderboard panel and shows the game over screen.
        /// </summary>
        public void CloseLeaderboard()
        {
            if (leaderboardPanel != null)
            {
                leaderboardPanel.SetActive(false);
            }

            // Show game over panel with Retry button
            if (ingameMode)
            {
                if (gameOverManager != null)
                {
                    gameOverManager.ShowGameOverPanelFromLeaderboard();
                    Debug.Log("[LeaderboardUI] Closed leaderboard and showing game over panel");
                }
                else
                {
                    Debug.LogError("[LeaderboardUI] GameOverManager not found! Cannot show game over panel.");
                }
            }
            else {
                SceneManager.LoadScene("Scenes/Lobby");
            }

        }
        
        /// <summary>
        /// Displays the loaded leaderboard data.
        /// </summary>
        private void DisplayLeaderboard(List<LeaderboardEntry> entries)
        {
            if (loadingText != null)
            {
                loadingText.gameObject.SetActive(false);
            }
            
            ClearLeaderboard();
            
            if (entries == null || entries.Count == 0)
            {
                Debug.Log("[LeaderboardUI] No entries to display");
                
                if (loadingText != null)
                {
                    loadingText.gameObject.SetActive(true);
                    loadingText.text = "No scores yet. Be the first!";
                }
                return;
            }
            
            // Display up to maxDisplayedEntries
            int displayCount = Mathf.Min(entries.Count, maxDisplayedEntries);
            
            for (int i = 0; i < displayCount; i++)
            {
                CreateLeaderboardEntry(i + 1, entries[i]);
            }
            
            Debug.Log($"[LeaderboardUI] Displayed {displayCount} entries");
        }
        
        /// <summary>
        /// Creates a single leaderboard entry UI element.
        /// </summary>
        private void CreateLeaderboardEntry(int rank, LeaderboardEntry entry)
        {
            if (leaderboardEntryPrefab == null || leaderboardContent == null)
            {
                Debug.LogError("[LeaderboardUI] Leaderboard entry prefab or content not assigned!");
                return;
            }
            
            GameObject entryObj = Instantiate(leaderboardEntryPrefab, leaderboardContent);
            spawnedEntries.Add(entryObj);
            
            // Find text components (assume they're named: RankText, NameText, StageText, TimeText)
            TextMeshProUGUI rankText = entryObj.transform.Find("Rank Text")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI nameText = entryObj.transform.Find("Name Text")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI stageText = entryObj.transform.Find("Stage Text")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI timeText = entryObj.transform.Find("Time Text")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI coinText = entryObj.transform.Find("Coin Text")?.GetComponent<TextMeshProUGUI>();

            //Debug.Log($"[LeaderboardUI] Creating entry for Rank #{rank}, Player: {entry.playerName}, Stage: {entry.stageReached}-{entry.levelReached}, Time: {entry.GetFormattedPlaytime()}");
            // Set text values
            if (rankText != null)
            {
                rankText.text = $"#{rank}";
            }
            
            if (nameText != null)
            {
                nameText.text = entry.playerName;
            }
            
            if (stageText != null)
            {
                stageText.text = $"Stage {entry.stageReached}-{entry.levelReached} ({entry.totalRoomsCleared} rooms)";
            }
            
            if (timeText != null)
            {
                timeText.text = entry.GetFormattedPlaytime();
            }

            if (coinText != null)
            {
                coinText.text = "" + entry.coins;
            }

            if (rank <= 3)
            {
                HighlightEntry(entryObj, colors[rank]);
            }
            else {
                HighlightEntry(entryObj, colors[0]);
            }


            // Highlight current player's entry
            if (entry.sessionId == currentSessionId)
            {
                HighlightEntry(entryObj, highlightColor);
            }
        }
        
        /// <summary>
        /// Highlights an entry (e.g., the current player's score).
        /// </summary>
        private void HighlightEntry(GameObject entryObj, Color color)
        {
            Image background = entryObj.GetComponent<Image>();
            if (background != null)
            {
                background.color = color;
            }
            
            // Make text bold
            TextMeshProUGUI[] texts = entryObj.GetComponentsInChildren<TextMeshProUGUI>();
            foreach (var text in texts)
            {
                if (text != null)
                {
                    text.fontStyle = FontStyles.Bold;
                }
            }
        }
        
        /// <summary>
        /// Clears all displayed leaderboard entries.
        /// </summary>
        private void ClearLeaderboard()
        {
            foreach (var entry in spawnedEntries)
            {
                if (entry != null)
                {
                    Destroy(entry);
                }
            }
            spawnedEntries.Clear();
        }
    }
}

