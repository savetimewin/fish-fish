using UnityEngine;

namespace Manager
{
    /// <summary>
    /// Manages game pause functionality with ESC key.
    /// ESC toggles between paused and unpaused states.
    /// </summary>
    public class PauseManager : MonoBehaviour
    {
        public static PauseManager Instance { get; private set; }
        
        [Header("Pause UI")]
        [SerializeField] private GameObject pausePanel;
        
        private bool isPaused = false;
        
        public bool IsPaused => isPaused;
        
        private void Awake()
        {
            // Singleton pattern
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }
        }
        
        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
        
        private void Start()
        {
            // Ensure pause panel is hidden at start
            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }
        }
        
        private void Update()
        {
            // Check for ESC key press
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                // Don't allow pause if shop is open or game over screen is shown
                if (IsBlockedByOtherUI())
                {
                    return;
                }
                
                TogglePause();
            }
        }
        
        /// <summary>
        /// Toggles between paused and unpaused states.
        /// </summary>
        public void TogglePause()
        {
            if (isPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }
        
        /// <summary>
        /// Pauses the game and shows pause UI.
        /// </summary>
        public void Pause()
        {
            isPaused = true;
            Time.timeScale = 0f;
            
            if (pausePanel != null)
            {
                pausePanel.SetActive(true);
            }
            
            // Show cursor
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            
            Debug.Log("[PauseManager] Game paused");
        }
        
        /// <summary>
        /// Resumes the game and hides pause UI.
        /// </summary>
        public void Resume()
        {
            isPaused = false;
            Time.timeScale = 1f;
            
            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }
            
            Debug.Log("[PauseManager] Game resumed");
        }
        
        /// <summary>
        /// Checks if other UI systems are blocking pause functionality.
        /// </summary>
        private bool IsBlockedByOtherUI()
        {
            // Check if shop is open (IsShopOpen is static)
            if (Shop.RandomShopUI.IsShopOpen)
            {
                Debug.Log("[PauseManager] Cannot pause - Shop is open");
                return true;
            }
            
            // Check if game over screen is shown
            if (Time.timeScale == 0f && !isPaused)
            {
                // Another system has paused the game (likely game over or shop)
                Debug.Log("[PauseManager] Cannot pause - Another UI is active");
                return true;
            }
            
            return false;
        }
        
        /// <summary>
        /// Public method to set pause panel reference (if needed dynamically).
        /// </summary>
        public void SetPausePanel(GameObject panel)
        {
            pausePanel = panel;
        }
    }
}

