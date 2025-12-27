using Rooms;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Shop
{
    public class RandomShopUI : MonoBehaviour
    {
        public static bool IsShopOpen { get; private set; } = false;
        
        [Header("UI Elements - 5 Buttons")]
        [SerializeField] private Button button1;
        [SerializeField] private TMP_Text description1;
        [SerializeField] private TMP_Text title1;
        [SerializeField] private TMP_Text cost1;

        [SerializeField] private Button button2;
        [SerializeField] private TMP_Text description2;
        [SerializeField] private TMP_Text title2;
        [SerializeField] private TMP_Text cost2;

        [SerializeField] private Button button3;
        [SerializeField] private TMP_Text description3;
        [SerializeField] private TMP_Text title3;
        [SerializeField] private TMP_Text cost3;

        [SerializeField] private Button button4;
        [SerializeField] private TMP_Text description4;
        [SerializeField] private TMP_Text title4;
        [SerializeField] private TMP_Text cost4;

        [SerializeField] private Button button5;
        [SerializeField] private TMP_Text description5;
        [SerializeField] private TMP_Text title5;
        [SerializeField] private TMP_Text cost5;

        [Header("References")]
        [SerializeField] private ShopContent shopContent;
        [SerializeField] private TMP_Text coinDisplayText;
        [SerializeField] private Button exitButton;
        [SerializeField] private Canvas mainUICanvas; // Main canvas to parent shop UI to when opening
        
        private RectTransform rectTransform;
        private Transform originalParent;
        private int originalSiblingIndex;
        private Vector2 originalAnchorMin;
        private Vector2 originalAnchorMax;
        private Vector2 originalAnchoredPos;
        
        private float lastClickTime;
        private const float CLICK_COOLDOWN = 0.2f;
        
        // Store current offers for button callbacks
        private ShopContent.Offer[] currentOffers = new ShopContent.Offer[5];

        private void Update()
        {
            if (!IsShopOpen) return;

            // 1. Force Cursor Visible
            if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }

            // 2. ESC key to close shop
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Debug.Log("[RandomShopUI] ESC pressed - closing shop");
                OnExitButtonPressed();
                return;
            }

            // 3. Manual Click Detection (Fallback for broken EventSystem)
            if (Input.GetMouseButtonDown(0))
            {
                ManualClickCheck();
            }
        }

        private void ManualClickCheck()
        {
            Vector2 mousePos = Input.mousePosition;

            // Check Upgrade Buttons
            for (int i = 0; i < 5; i++)
            {
                Button btn = GetButton(i);
                if (btn != null && btn.gameObject.activeInHierarchy && btn.interactable)
                {
                    RectTransform rt = btn.GetComponent<RectTransform>();
                    if (rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, mousePos))
                    {
                        Debug.Log($"[RandomShopUI] Manual click detected on Upgrade Button {i}");
                        OnUpgradeButtonClicked(i);
                        return; // Prevent multiple clicks
                    }
                }
            }

            // Check Exit Button
            if (exitButton != null && exitButton.gameObject.activeInHierarchy && exitButton.interactable)
            {
                RectTransform rt = exitButton.GetComponent<RectTransform>();
                if (rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, mousePos))
                {
                    Debug.Log("[RandomShopUI] Manual click detected on Exit Button");
                    OnExitButtonPressed();
                    return;
                }
            }
        }

        private void Awake()
        {
            // Store original transform info for restoration
            rectTransform = GetComponent<RectTransform>();
            originalParent = transform.parent;
            originalSiblingIndex = transform.GetSiblingIndex();
            if (rectTransform != null)
            {
                originalAnchorMin = rectTransform.anchorMin;
                originalAnchorMax = rectTransform.anchorMax;
                originalAnchoredPos = rectTransform.anchoredPosition;
            }

            gameObject.SetActive(false);
            IsShopOpen = false;
            
            // Setup exit button
            if (exitButton != null)
            {
                exitButton.onClick.RemoveAllListeners();
                exitButton.onClick.AddListener(OnExitButtonPressed);
            }
            
            // Setup upgrade buttons listeners once
            SetupButtonListener(button1, 0);
            SetupButtonListener(button2, 1);
            SetupButtonListener(button3, 2);
            SetupButtonListener(button4, 3);
            SetupButtonListener(button5, 4);
        }

        private void SetupButtonListener(Button btn, int index)
        {
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnUpgradeButtonClicked(index));
            }
        }
        
        public void OpenShop()
        {
            if (!shopContent)
            {
                shopContent = GetComponentInParent<ShopContent>();
                if (!shopContent)
                {
                    Debug.LogError("[RandomShopUI] ShopContent not found!");
                    return;
                }
            }

            // 1. Move UI to Main Canvas to ensure it is on top and clickable
            // Use assigned canvas, or find one if not assigned
            Canvas targetCanvas = mainUICanvas;
            if (targetCanvas == null)
            {
                Debug.LogWarning("[RandomShopUI] Main UI Canvas not assigned in Inspector! Attempting to find one...");
                targetCanvas = FindMainUICanvas();
            }
            
            if (targetCanvas != null)
            {
                // Ensure Canvas settings for proper interaction
                if (targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                {
                    targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                }
                
                // Add GraphicRaycaster if missing
                if (targetCanvas.GetComponent<GraphicRaycaster>() == null)
                {
                    targetCanvas.gameObject.AddComponent<GraphicRaycaster>();
                }

                // Re-parent to main canvas
                if (transform.parent != targetCanvas.transform)
                {
                    transform.SetParent(targetCanvas.transform, true);
                }
                transform.SetAsLastSibling(); // Bring to front
                
                // Force Sorting Order to be on very top
                Canvas uiCanvas = targetCanvas;
                if (uiCanvas != null)
                {
                    // If the canvas doesn't have sorting order override, we might need to add a child canvas or just rely on order
                    // But here we just ensure sorting order is high if possible, or add a Canvas to this object
                    Canvas myCanvas = GetComponent<Canvas>();
                    if (myCanvas == null) myCanvas = gameObject.AddComponent<Canvas>();
                    myCanvas.overrideSorting = true;
                    myCanvas.sortingOrder = 32000; // Very high sorting order
                    
                    if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();
                }
                
                // Center on screen
            if (rectTransform != null)
                {
                    rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                    rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    rectTransform.anchoredPosition = Vector2.zero;
                    
                    // Reset scale just in case
                    rectTransform.localScale = Vector3.one;
                }
            }
            else
            {
                Debug.LogError("[RandomShopUI] No Canvas found in scene! UI might not be visible.");
            }

            // 2. Ensure EventSystem exists and works with TimeScale=0
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                GameObject es = new GameObject("EventSystem");
                eventSystem = es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
            
            var inputModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (inputModule != null)
            {
                inputModule.forceModuleActive = true;
            }

            IsShopOpen = true;
            gameObject.SetActive(true);

            // 3. Load Offers
            var offers = shopContent.GetCurrentOffers();
            if (offers != null && offers.Count >= 5)
            {
                for(int i=0; i<5; i++) currentOffers[i] = offers[i];
            }

            // 4. Update UI Elements
            UpdateButtonUI();
            UpdateCoinDisplay();

            // 5. Pause Game
            Time.timeScale = 0f;

            // 6. Force Cursor
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            Debug.Log($"[RandomShopUI] Shop Opened. Parent: {transform.parent.name}");
        }
        
        private void DisableTextRaycast(TMP_Text text)
        {
            if (text != null) text.raycastTarget = false;
        }
        
        private void UpdateButtonUI()
        {
            if (shopContent == null) return;
            
            for (int i = 0; i < 5; i++)
            {
                if (i >= currentOffers.Length) continue;
                var offer = currentOffers[i];
                
                Button btn = GetButton(i);
                TMP_Text title = GetTitle(i);
                TMP_Text desc = GetDesc(i);
                TMP_Text cost = GetCost(i);
                
                if (btn == null) continue;

                // Disable Raycast on texts so they don't block button clicks
                DisableTextRaycast(title);
                DisableTextRaycast(desc);
                DisableTextRaycast(cost);

                // Force activation
                btn.gameObject.SetActive(true);
                btn.enabled = true;
                btn.interactable = true;
                
                // Check purchase status & affordability
                bool purchased = shopContent.IsUpgradePurchased(offer.Type);
                bool canAfford = shopContent.GetPlayerCoins() >= offer.Cost;

                if (purchased)
                {
                    btn.interactable = false;
                    if (cost != null) 
                    {
                        cost.text = "PURCHASED";
                        cost.color = Color.gray;
                    }
                }
                else
                {
                    btn.interactable = canAfford;
                    if (cost != null) 
                    {
                        cost.text = $"{offer.Cost} Coins";
                        // Reset color if needed, or use rarity color
                        cost.color = shopContent.GetColorForRarity(offer.Rarity);
                    }
                }

                Color c = shopContent.GetColorForRarity(offer.Rarity);

                // Set Text
                if (title != null) 
                {
                    title.text = offer.Description;
                    title.color = c;
                }
                if (desc != null) 
                {
                    int lv = shopContent.GetLevelForType(offer.Type);
                    desc.text = $"Lv.{lv + 1} [{offer.Rarity}]";
                    desc.color = c;
                }
            }
        }
        
        private Button GetButton(int i) => i switch { 0=>button1, 1=>button2, 2=>button3, 3=>button4, 4=>button5, _=>null };
        private TMP_Text GetTitle(int i) => i switch { 0=>title1, 1=>title2, 2=>title3, 3=>title4, 4=>title5, _=>null };
        private TMP_Text GetDesc(int i) => i switch { 0=>description1, 1=>description2, 2=>description3, 3=>description4, 4=>description5, _=>null };
        private TMP_Text GetCost(int i) => i switch { 0=>cost1, 1=>cost2, 2=>cost3, 3=>cost4, 4=>cost5, _=>null };
        
        private void UpdateCoinDisplay()
        {
            if (coinDisplayText != null && shopContent != null)
                coinDisplayText.text = $"Coins: {shopContent.GetPlayerCoins()}";
        }
        
        private void OnExitButtonPressed()
        {
            CloseUI();
        }

        private void OnUpgradeButtonClicked(int index)
        {
            if (!IsShopOpen) return;
            
            // Prevent multiple purchases per click
            if (Time.unscaledTime - lastClickTime < CLICK_COOLDOWN) return;
            lastClickTime = Time.unscaledTime;
            
            Debug.Log($"[RandomShopUI] Clicked Button {index}");
            
            // Attempt purchase
            if (shopContent.PurchaseUpgrade(index))
            {
                // Refresh offers to get updated costs
                var offers = shopContent.GetCurrentOffers();
                if (offers != null)
                {
                    for (int i = 0; i < currentOffers.Length && i < offers.Count; i++)
                    {
                        currentOffers[i] = offers[i];
                    }
                }

                UpdateCoinDisplay();
                UpdateButtonUI();
            }
        }

        public void CloseUI()
        {
            IsShopOpen = false;
            gameObject.SetActive(false);
            Time.timeScale = 1f;
            
            // Remove dynamically added components to prevent layout issues
            // NOTE: Must destroy GraphicRaycaster BEFORE Canvas because GraphicRaycaster depends on Canvas
            GraphicRaycaster raycaster = GetComponent<GraphicRaycaster>();
            if (raycaster != null)
            {
                Destroy(raycaster);
            }
            
            Canvas myCanvas = GetComponent<Canvas>();
            if (myCanvas != null)
            {
                Destroy(myCanvas);
            }
            
            // Restore parent if we moved it
            if (originalParent != null && transform.parent != originalParent)
            {
                transform.SetParent(originalParent, true);
                transform.SetSiblingIndex(originalSiblingIndex);
                if (rectTransform != null)
                {
                    rectTransform.anchorMin = originalAnchorMin;
                    rectTransform.anchorMax = originalAnchorMax;
                    rectTransform.anchoredPosition = originalAnchoredPos;
                    rectTransform.localScale = Vector3.one;
                }
            }
        }
        
        /// <summary>
        /// Finds the main UI canvas, excluding canvases that are part of door prefabs.
        /// </summary>
        private Canvas FindMainUICanvas()
        {
            Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            
            foreach (Canvas canvas in allCanvases)
            {
                // Skip canvases that are children of doors or world-space canvases
                if (canvas.renderMode == RenderMode.WorldSpace)
                {
                    continue;
                }
                
                // Skip canvases that are part of door prefabs
                if (canvas.transform.IsChildOf(transform))
                {
                    continue; // Don't use ourselves
                }
                
                // Check if this canvas is part of a door hierarchy
                Transform parent = canvas.transform;
                bool isPartOfDoor = false;
                while (parent != null)
                {
                    if (parent.name.Contains("Door", System.StringComparison.OrdinalIgnoreCase))
                    {
                        isPartOfDoor = true;
                        break;
                    }
                    parent = parent.parent;
                }
                
                if (isPartOfDoor)
                {
                    continue;
                }
                
                // This should be the main UI canvas
                return canvas;
            }
            
            // Fallback: create a new main canvas if none found
            Debug.LogWarning("[RandomShopUI] No suitable main canvas found, creating one...");
            GameObject canvasGO = new GameObject("MainCanvas");
            Canvas newCanvas = canvasGO.AddComponent<Canvas>();
            newCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGO.AddComponent<GraphicRaycaster>();
            
            // Add CanvasScaler for proper scaling
            var scaler = canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            
            return newCanvas;
        }
    }
}
