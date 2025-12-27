using UnityEngine;

namespace Manager
{
    /// <summary>
    /// Tracks total active combat playtime across all rooms.
    /// Pauses during shop visits, portal selection, and reward collection.
    /// </summary>
    public class GlobalPlaytimeManager : MonoBehaviour
    {
        public static GlobalPlaytimeManager Instance;
        
        private float totalPlaytime = 0f;
        private float sessionStartTime = 0f;
        private bool isTimerActive = false;
        
        public float TotalPlaytime => totalPlaytime + (isTimerActive ? Time.time - sessionStartTime : 0f);
        public bool IsTimerActive => isTimerActive;
        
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
        /// Starts the timer when entering combat.
        /// </summary>
        public void StartTimer()
        {
            if (isTimerActive)
            {
                Debug.LogWarning("[GlobalPlaytimeManager] Timer is already active!");
                return;
            }
            
            sessionStartTime = Time.time;
            isTimerActive = true;
            Debug.Log("[GlobalPlaytimeManager] Timer started");
        }
        
        /// <summary>
        /// Pauses the timer (called when entering shop, portal selection, etc.)
        /// </summary>
        public void PauseTimer()
        {
            if (!isTimerActive)
            {
                return;
            }
            
            float sessionDuration = Time.time - sessionStartTime;
            totalPlaytime += sessionDuration;
            isTimerActive = false;
            
            Debug.Log($"[GlobalPlaytimeManager] Timer paused. Session duration: {sessionDuration:F2}s, Total: {totalPlaytime:F2}s");
        }
        
        /// <summary>
        /// Resumes the timer (called when re-entering combat)
        /// </summary>
        public void ResumeTimer()
        {
            if (isTimerActive)
            {
                Debug.LogWarning("[GlobalPlaytimeManager] Timer is already active!");
                return;
            }
            
            sessionStartTime = Time.time;
            isTimerActive = true;
            Debug.Log($"[GlobalPlaytimeManager] Timer resumed. Total playtime so far: {totalPlaytime:F2}s");
        }
        
        /// <summary>
        /// Stops the timer completely and returns final playtime (called on game over)
        /// </summary>
        public float StopTimer()
        {
            if (isTimerActive)
            {
                PauseTimer();
            }
            
            Debug.Log($"[GlobalPlaytimeManager] Timer stopped. Final playtime: {totalPlaytime:F2}s");
            return totalPlaytime;
        }
        
        /// <summary>
        /// Resets the timer (called when starting a new game)
        /// </summary>
        public void ResetTimer()
        {
            totalPlaytime = 0f;
            sessionStartTime = 0f;
            isTimerActive = false;
            Debug.Log("[GlobalPlaytimeManager] Timer reset");
        }
        
        /// <summary>
        /// Gets formatted playtime string (MM:SS)
        /// </summary>
        public string GetFormattedPlaytime()
        {
            float time = TotalPlaytime;
            int minutes = Mathf.FloorToInt(time / 60f);
            int seconds = Mathf.FloorToInt(time % 60f);
            return $"{minutes:00}:{seconds:00}";
        }
        
        /// <summary>
        /// Gets formatted playtime string with milliseconds (MM:SS.mmm)
        /// </summary>
        public string GetFormattedPlaytimeDetailed()
        {
            float time = TotalPlaytime;
            int minutes = Mathf.FloorToInt(time / 60f);
            int seconds = Mathf.FloorToInt(time % 60f);
            int milliseconds = Mathf.FloorToInt((time * 1000f) % 1000f);
            return $"{minutes:00}:{seconds:00}.{milliseconds:000}";
        }
    }
}

