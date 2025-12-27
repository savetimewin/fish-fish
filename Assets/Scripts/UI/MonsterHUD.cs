using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Player;
using System.Collections;
using System.Collections.Generic;

public class MonsterHUD : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private Image backgroundImage; // 배경 이미지 (Inspector에서 직접 할당)
    [SerializeField] private TextMeshProUGUI monsterNameText;
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Image healthSliderFill; // Slider의 Fill Area > Fill 이미지
    
    [Header("Background Settings")]
    [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.7f); // 반투명 검은색
    [SerializeField] private bool showBackground = true;
    
    [Header("Player Reference")]
    [SerializeField] private PlayerController playerController;
    
    [Header("Health Bar Colors")]
    [SerializeField] private Color healthBarColorHigh = new Color(0.2f, 0.8f, 0.2f); // Green
    [SerializeField] private Color healthBarColorMid = new Color(1f, 0.6f, 0f); // Orange
    [SerializeField] private Color healthBarColorLow = new Color(0.8f, 0.2f, 0.2f); // Red
    [SerializeField] private float colorTransitionThresholdHigh = 0.6f; // 60% 이상이면 초록
    [SerializeField] private float colorTransitionThresholdMid = 0.3f; // 30% 이상이면 주황
    
    [Header("Animation Settings")]
    [SerializeField] private float fadeInDuration = 0.3f;
    [SerializeField] private float fadeOutDuration = 0.2f;
    [SerializeField] private float scaleAnimationDuration = 0.2f;
    [SerializeField] private AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    
    [Header("Monster Name Mapping")]
    [SerializeField] private List<MonsterNameEntry> monsterNameMap = new List<MonsterNameEntry>();
    
    [System.Serializable]
    public class MonsterNameEntry
    {
        public string gameObjectNameContains; // GameObject 이름에 포함된 문자열
        public string displayName; // 표시할 이름
    }
    
    private IEnemy currentMonster;
    private float maxHealth;
    private bool isInitialized = false;
    private CanvasGroup canvasGroup;
    private Coroutine fadeCoroutine;
    private Dictionary<string, string> nameCache = new Dictionary<string, string>();

    private void OnEnable()
    {
        // Try to find PlayerController if not assigned
        if (playerController == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerController = playerObj.GetComponent<PlayerController>();
            }
        }
        
        // Subscribe to events
        SubscribeToPlayerEvents();
    }

    private void OnDisable()
    {
        UnsubscribeFromPlayerEvents();
        // Unsubscribe from current monster's health event
        UnsubscribeFromMonster();
    }

    private void Start()
    {
        // Get or add CanvasGroup for fade animation
        canvasGroup = hudPanel.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = hudPanel.AddComponent<CanvasGroup>();
        }
        
        // Hide HUD initially
        if (hudPanel != null)
        {
            hudPanel.SetActive(false);
            canvasGroup.alpha = 0f;
        }
        
        // Initialize name cache from monster name map
        InitializeNameCache();
        
        // Try to find PlayerController if not assigned (in case OnEnable didn't find it)
        if (playerController == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerController = playerObj.GetComponent<PlayerController>();
                // Subscribe after finding it
                SubscribeToPlayerEvents();
            }
        }
        else
        {
            // Make sure we're subscribed
            SubscribeToPlayerEvents();
        }
        
        // Find health slider fill image if not assigned
        if (healthSliderFill == null && healthSlider != null)
        {
            Transform fillArea = healthSlider.transform.Find("Fill Area");
            if (fillArea != null)
            {
                Transform fill = fillArea.Find("Fill");
                if (fill != null)
                {
                    healthSliderFill = fill.GetComponent<Image>();
                }
            }
        }
        
        // Setup background image
        if (backgroundImage != null)
        {
            backgroundImage.color = backgroundColor;
            backgroundImage.enabled = showBackground;
        }
    }

    private void InitializeNameCache()
    {
        nameCache.Clear();
        foreach (var entry in monsterNameMap)
        {
            if (!string.IsNullOrEmpty(entry.gameObjectNameContains) && !string.IsNullOrEmpty(entry.displayName))
            {
                nameCache[entry.gameObjectNameContains.ToLower()] = entry.displayName;
            }
        }
    }

    private void SubscribeToPlayerEvents()
    {
        if (playerController != null)
        {
            playerController.OnReelStart += HandleReelStart;
            playerController.OnReelEnd += HandleReelEnd;
            Debug.Log("[MonsterHUD] Subscribed to PlayerController events");
        }
        else
        {
            Debug.LogWarning("[MonsterHUD] PlayerController is null, cannot subscribe to events!");
        }
    }

    private void UnsubscribeFromPlayerEvents()
    {
        if (playerController != null)
        {
            playerController.OnReelStart -= HandleReelStart;
            playerController.OnReelEnd -= HandleReelEnd;
        }
    }

    private void HandleReelStart(float duration)
    {
        Debug.Log($"[MonsterHUD] HandleReelStart called with duration: {duration}");
        
        if (playerController == null)
        {
            Debug.LogError("[MonsterHUD] PlayerController is null in HandleReelStart!");
            return;
        }
        
        // Get the hooked fish from PlayerController
        currentMonster = playerController.GetHookedFish();
        Debug.Log($"[MonsterHUD] GetHookedFish returned: {(currentMonster != null ? currentMonster.GetTransform().gameObject.name : "null")}");
        
        if (currentMonster != null)
        {
            // Get monster name - use improved name mapping
            string monsterName = GetMonsterDisplayName(currentMonster.GetTransform().gameObject.name);
            
            // Get max health and current health
            maxHealth = currentMonster.GetMaxHealth();
            float initialHealth = currentMonster.GetCurrentHealth();
            isInitialized = true;
            
            Debug.Log($"[MonsterHUD] Monster: {monsterName}, MaxHP: {maxHealth}, CurrentHP: {initialHealth}");
            
            // Update UI
            if (monsterNameText != null)
            {
                monsterNameText.text = monsterName;
            }
            
            UpdateHealthDisplay(initialHealth);
            
            // Show HUD with animation
            ShowHUD();
            
            // Subscribe to health changes
            currentMonster.OnHealthChanged += OnMonsterHealthChanged;
            
            Debug.Log($"[MonsterHUD] Started displaying HUD for {monsterName} (HP: {initialHealth}/{maxHealth})");
        }
        else
        {
            Debug.LogWarning("[MonsterHUD] Reel started but no hooked fish found!");
        }
    }

    private void HandleReelEnd()
    {
        // Hide HUD with animation
        HideHUD();
        
        // Unsubscribe from monster
        UnsubscribeFromMonster();
        
        currentMonster = null;
        isInitialized = false;
        
        Debug.Log("[MonsterHUD] HUD hidden - Reel ended");
    }

    private void OnMonsterHealthChanged(float newHealth)
    {
        UpdateHealthDisplay(newHealth);
    }

    private string GetMonsterDisplayName(string gameObjectName)
    {
        // Remove "(Clone)" suffix if present
        string cleanName = gameObjectName.Replace("(Clone)", "").Trim();
        
        // Check name cache first
        string lowerName = cleanName.ToLower();
        foreach (var kvp in nameCache)
        {
            if (lowerName.Contains(kvp.Key))
            {
                return kvp.Value;
            }
        }
        
        // If no mapping found, try to extract a clean name
        // Remove common suffixes like "Model", "Model2", etc.
        string[] parts = cleanName.Split(' ');
        if (parts.Length > 0)
        {
            // Take the first meaningful word
            string firstPart = parts[0];
            // Capitalize first letter
            if (firstPart.Length > 0)
            {
                return char.ToUpper(firstPart[0]) + firstPart.Substring(1).ToLower();
            }
        }
        
        // Fallback: return cleaned name
        return cleanName;
    }

    private void UpdateHealthDisplay(float currentHealth)
    {
        // Clamp health values
        currentHealth = Mathf.Max(0, currentHealth);
        if (isInitialized && maxHealth > 0)
        {
            currentHealth = Mathf.Min(currentHealth, maxHealth);
        }
        
        // Calculate health percentage
        float healthPercentage = 0f;
        if (isInitialized && maxHealth > 0)
        {
            healthPercentage = (currentHealth / maxHealth) * 100f;
        }
        
        // Update health text as percentage (e.g., "100%")
        if (healthText != null)
        {
            if (isInitialized && maxHealth > 0)
            {
                healthText.text = $"{Mathf.RoundToInt(healthPercentage)}%";
            }
            else
            {
                healthText.text = "0%";
            }
        }
        
        // Update health slider
        if (healthSlider != null)
        {
            if (isInitialized && maxHealth > 0)
            {
                healthSlider.maxValue = maxHealth;
                healthSlider.value = currentHealth;
            }
            else
            {
                // Fallback: use current health as max if not initialized
                if (healthSlider.maxValue < currentHealth)
                {
                    healthSlider.maxValue = currentHealth;
                }
                healthSlider.value = currentHealth;
            }
        }
        
        // Update health bar color and text color based on health percentage
        UpdateHealthBarColor(currentHealth);
        UpdateHealthTextColor(healthPercentage);
    }

    private void UpdateHealthBarColor(float currentHealth)
    {
        if (healthSliderFill == null || !isInitialized || maxHealth <= 0) return;
        
        float healthPercentage = currentHealth / maxHealth;
        Color targetColor = GetHealthColor(healthPercentage);
        healthSliderFill.color = targetColor;
    }

    private void UpdateHealthTextColor(float healthPercentage)
    {
        if (healthText == null || !isInitialized || maxHealth <= 0) return;
        
        // Convert percentage to 0-1 range
        float normalizedPercentage = healthPercentage / 100f;
        Color targetColor = GetHealthColor(normalizedPercentage);
        healthText.color = targetColor;
    }

    private Color GetHealthColor(float healthPercentage)
    {
        // healthPercentage is 0-1 range
        Color targetColor;
        
        if (healthPercentage >= colorTransitionThresholdHigh)
        {
            // High health - green
            targetColor = healthBarColorHigh;
        }
        else if (healthPercentage >= colorTransitionThresholdMid)
        {
            // Mid health - interpolate between green and orange
            float t = (healthPercentage - colorTransitionThresholdMid) / (colorTransitionThresholdHigh - colorTransitionThresholdMid);
            targetColor = Color.Lerp(healthBarColorMid, healthBarColorHigh, t);
        }
        else
        {
            // Low health - interpolate between orange and red
            float t = healthPercentage / colorTransitionThresholdMid;
            targetColor = Color.Lerp(healthBarColorLow, healthBarColorMid, t);
        }
        
        return targetColor;
    }


    private void ShowHUD()
    {
        if (hudPanel == null) return;
        
        // Stop any existing fade coroutine
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }
        
        hudPanel.SetActive(true);
        fadeCoroutine = StartCoroutine(FadeInAnimation());
    }

    private void HideHUD()
    {
        if (hudPanel == null) return;
        
        // Stop any existing fade coroutine
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }
        
        fadeCoroutine = StartCoroutine(FadeOutAnimation());
    }

    private IEnumerator FadeInAnimation()
    {
        if (canvasGroup == null) yield break;
        
        float elapsed = 0f;
        Vector3 startScale = Vector3.zero;
        Vector3 endScale = Vector3.one;
        
        // Set initial state
        canvasGroup.alpha = 0f;
        hudPanel.transform.localScale = startScale;
        
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fadeInDuration;
            float curveValue = fadeCurve.Evaluate(t);
            
            // Fade in
            canvasGroup.alpha = curveValue;
            
            // Scale animation
            hudPanel.transform.localScale = Vector3.Lerp(startScale, endScale, curveValue);
            
            yield return null;
        }
        
        // Ensure final state
        canvasGroup.alpha = 1f;
        hudPanel.transform.localScale = endScale;
        fadeCoroutine = null;
    }

    private IEnumerator FadeOutAnimation()
    {
        if (canvasGroup == null) yield break;
        
        float elapsed = 0f;
        Vector3 startScale = hudPanel.transform.localScale;
        Vector3 endScale = Vector3.zero;
        float startAlpha = canvasGroup.alpha;
        
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fadeOutDuration;
            float curveValue = fadeCurve.Evaluate(t);
            
            // Fade out
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, curveValue);
            
            // Scale animation
            hudPanel.transform.localScale = Vector3.Lerp(startScale, endScale, curveValue);
            
            yield return null;
        }
        
        // Ensure final state
        canvasGroup.alpha = 0f;
        hudPanel.transform.localScale = endScale;
        hudPanel.SetActive(false);
        fadeCoroutine = null;
    }

    private void UnsubscribeFromMonster()
    {
        if (currentMonster != null)
        {
            currentMonster.OnHealthChanged -= OnMonsterHealthChanged;
            currentMonster = null;
        }
    }
}
