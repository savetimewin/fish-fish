using UnityEngine;
using Manager;

namespace UI
{
    /// <summary>
    /// Manages the GlobalPlaytimeUI GameObject activation.
    /// Shows the timer when GlobalPlaytimeManager is active (during combat).
    /// </summary>
    public class GlobalPlaytimeUIManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GlobalPlaytimeUI playtimeUI;
        
        [Header("Settings")]
        [SerializeField] private bool alwaysShow = true; // If true, always show UI (will display "--:--" when not active)

        private void Awake()
        {
            if (playtimeUI == null)
            {
                Debug.LogError("[GlobalPlaytimeUIManager] GlobalPlaytimeUI reference is not assigned!");
            }
        }

        private void Update()
        {
            if (playtimeUI == null) return;

            // Determine if we should show the UI
            bool shouldShow = ShouldShowUI();

            // Activate/deactivate UI GameObject
            if (playtimeUI.gameObject.activeSelf != shouldShow)
            {
                playtimeUI.gameObject.SetActive(shouldShow);
                
                if (shouldShow)
                {
                    Debug.Log("[GlobalPlaytimeUIManager] Activated GlobalPlaytimeUI");
                }
                else
                {
                    Debug.Log("[GlobalPlaytimeUIManager] Deactivated GlobalPlaytimeUI");
                }
            }
        }

        private bool ShouldShowUI()
        {
            // If always show, return true
            if (alwaysShow)
            {
                return true;
            }

            // Otherwise, only show when GlobalPlaytimeManager exists and is active
            if (GlobalPlaytimeManager.Instance == null)
            {
                return false;
            }

            return GlobalPlaytimeManager.Instance.IsTimerActive;
        }
    }
}

