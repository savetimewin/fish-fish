using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Rooms;

namespace Manager
{
    /// <summary>
    /// Manages leaderboard data: saving to and loading from Firebase.
    /// </summary>
    public class LeaderboardManager : MonoBehaviour
    {
        public static LeaderboardManager Instance;
        
        private const string LEADERBOARD_URL = "https://behind-the-scenes-f1a6a-default-rtdb.firebaseio.com/leaderboard";
        private const int MAX_LEADERBOARD_ENTRIES = 100; // Store top 100 entries
        
        private List<LeaderboardEntry> cachedLeaderboard = new List<LeaderboardEntry>();
        private bool isLoading = false;
        
        public event Action<List<LeaderboardEntry>> OnLeaderboardLoaded;
        public event Action<bool> OnEntrySaved;
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
        
        /// <summary>
        /// Submits a new leaderboard entry to Firebase.
        /// </summary>
        public void SubmitScore(string playerName, int stageReached, int levelReached, int totalRoomsCleared, float playtime, int coins)
        {
            if (string.IsNullOrWhiteSpace(playerName))
            {
                playerName = "Anonymous";
            }
            
            LeaderboardEntry entry = new LeaderboardEntry(playerName, stageReached, levelReached, totalRoomsCleared, playtime, coins);
            StartCoroutine(SubmitScoreCoroutine(entry));
        }
        
        /// <summary>
        /// Loads the leaderboard from Firebase.
        /// </summary>
        public void LoadLeaderboard()
        {
            if (isLoading)
            {
                Debug.LogWarning("[LeaderboardManager] Already loading leaderboard...");
                return;
            }
            
            StartCoroutine(LoadLeaderboardCoroutine());
        }
        
        /// <summary>
        /// Gets the cached leaderboard data.
        /// </summary>
        public List<LeaderboardEntry> GetCachedLeaderboard()
        {
            return new List<LeaderboardEntry>(cachedLeaderboard);
        }
        
        private IEnumerator SubmitScoreCoroutine(LeaderboardEntry entry)
        {
            string jsonData = JsonUtility.ToJson(entry);
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            
            UnityWebRequest request = new UnityWebRequest(LEADERBOARD_URL + ".json", "POST");
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            
            Debug.Log($"[LeaderboardManager] Submitting score for {entry.playerName}: Stage {entry.stageReached}-{entry.levelReached}, Time: {entry.GetFormattedPlaytime()}");
            
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("[LeaderboardManager] Score submitted successfully!");
                OnEntrySaved?.Invoke(true);
                
                // Reload leaderboard after submitting
                LoadLeaderboard();
            }
            else
            {
                Debug.LogError($"[LeaderboardManager] Error submitting score: {request.error}");
                OnEntrySaved?.Invoke(false);
            }
            
            request.Dispose();
        }
        
        private IEnumerator LoadLeaderboardCoroutine()
        {
            isLoading = true;

            // Firebase query to get all entries, ordered by stage reached (descending)
            string url = LEADERBOARD_URL + ".json?orderBy=%22stageReached%22";

            UnityWebRequest request = UnityWebRequest.Get(url);
            
            Debug.Log("[LeaderboardManager] Loading leaderboard from Firebase...");
            
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                string jsonResponse = request.downloadHandler.text;
                Debug.Log($"[LeaderboardManager] Raw response: {jsonResponse}");
                
                cachedLeaderboard.Clear();
                
                if (!string.IsNullOrEmpty(jsonResponse) && jsonResponse != "null")
                {
                    try
                    {
                        // Parse Firebase response (dictionary of entries)
                        var responseDict = MiniJSON.Json.Deserialize(jsonResponse) as Dictionary<string, object>;
                        
                        if (responseDict != null)
                        {
                            foreach (var kvp in responseDict)
                            {
                                string entryJson = MiniJSON.Json.Serialize(kvp.Value);
                                LeaderboardEntry entry = JsonUtility.FromJson<LeaderboardEntry>(entryJson);
                                
                                if (entry != null)
                                {
                                    cachedLeaderboard.Add(entry);
                                }
                            }
                            
                            // Sort leaderboard by stage reached (descending), then by playtime (ascending)
                            cachedLeaderboard.Sort((a, b) =>
                            {
                                // First, compare by total rooms cleared (higher is better)
                                int roomsComparison = b.totalRoomsCleared.CompareTo(a.totalRoomsCleared);
                                if (roomsComparison != 0)
                                    return roomsComparison;
                                
                                // If same rooms, compare by playtime (lower is better)
                                return a.playtime.CompareTo(b.playtime);
                            });
                            
                            // Limit to top entries
                            if (cachedLeaderboard.Count > MAX_LEADERBOARD_ENTRIES)
                            {
                                cachedLeaderboard.RemoveRange(MAX_LEADERBOARD_ENTRIES, cachedLeaderboard.Count - MAX_LEADERBOARD_ENTRIES);
                            }
                            
                            Debug.Log($"[LeaderboardManager] Loaded {cachedLeaderboard.Count} entries from Firebase");
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"[LeaderboardManager] Error parsing leaderboard data: {e.Message}");
                    }
                }
                else
                {
                    Debug.Log("[LeaderboardManager] Leaderboard is empty");
                }
                
                OnLeaderboardLoaded?.Invoke(cachedLeaderboard);
            }
            else
            {
                Debug.LogError($"[LeaderboardManager] Error loading leaderboard: {request.error}");
                OnLeaderboardLoaded?.Invoke(new List<LeaderboardEntry>());
            }
            
            request.Dispose();
            isLoading = false;
        }
    }
}

