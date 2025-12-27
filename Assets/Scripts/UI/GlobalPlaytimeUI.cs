using UnityEngine;
using TMPro;
using Manager;

namespace UI
{
    /// <summary>
    /// Displays the total global playtime (combat time only).
    /// Shows time only when GlobalPlaytimeManager is active.
    /// </summary>
    public class GlobalPlaytimeUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private string timerPrefix = "Playtime: ";
        
        [Header("Display Options")]
        [SerializeField] private bool showMilliseconds = false;

        private void Awake()
        {
            if (timerText == null)
            {
                Debug.LogError("[GlobalPlaytimeUI] Timer Text is not assigned in Inspector!");
            }
        }

        private void Update()
        {
            UpdateTimerDisplay();
        }

        private void UpdateTimerDisplay()
        {
            if (timerText == null) return;

            // Check if GlobalPlaytimeManager exists
            if (GlobalPlaytimeManager.Instance == null)
            {
                timerText.text = $"{timerPrefix}--:--";
                return;
            }

            // Get total playtime from GlobalPlaytimeManager
            float totalPlaytime = GlobalPlaytimeManager.Instance.TotalPlaytime;
            
            // Format the time
            int minutes = Mathf.FloorToInt(totalPlaytime / 60f);
            int seconds = Mathf.FloorToInt(totalPlaytime % 60f);
            
            if (showMilliseconds)
            {
                int milliseconds = Mathf.FloorToInt((totalPlaytime * 1000f) % 1000f);
                timerText.text = $"{timerPrefix}{minutes:00}:{seconds:00}.{milliseconds:000}";
            }
            else
            {
                timerText.text = $"{timerPrefix}{minutes:00}:{seconds:00}";
            }
        }
    }
}

