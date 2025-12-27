using System;
using System.Collections.Generic;
using Player;
using UnityEngine;

namespace Shop
{
    /// <summary>
    /// ShopRoom specific controller. Activates portals immediately since there are no enemies.
    /// Also manages the upgrade system (business logic) and player trigger detection.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ShopContent : MonoBehaviour
    {
        [Header("UI Reference")]
        [SerializeField] private RandomShopUI shopUI;

        [Header("Upgrade System")]
        [SerializeField] private PlayerController playerController;

        [Header("Balance")]
        [SerializeField] private int baseCost = 10; // Base cost for level 0→1
        [SerializeField] private float costIncreasePerShopVisit = 1.02f; // Multiplier per shop visit (reduced from 1.1f)
        [SerializeField] private float levelCostMultiplier = 1.3f; // Multiplier per level (reduced from 2.0f)

        [Header("Rarity Weights")]
        [SerializeField] private int commonWeight = 50;
        [SerializeField] private int rareWeight = 30;
        [SerializeField] private int epicWeight = 15;
        [SerializeField] private int uniqueWeight = 4;
        [SerializeField] private int legendaryWeight = 1;

        [Header("Rarity Multipliers")]
        [SerializeField] private float commonMultiplier = 1.0f;
        [SerializeField] private float rareMultiplier = 1.5f;
        [SerializeField] private float epicMultiplier = 2.0f;
        [SerializeField] private float uniqueMultiplier = 2.5f;
        [SerializeField] private float legendaryMultiplier = 3.0f;

        [Header("Rarity Cost Surcharge")]
        [SerializeField] private int commonSurcharge = 0;
        [SerializeField] private int rareSurcharge = 1;
        [SerializeField] private int epicSurcharge = 2;
        [SerializeField] private int uniqueSurcharge = 3;
        [SerializeField] private int legendarySurcharge = 5;

        [Header("Base Stats for Level Calculation")]
        private  float baseMaxCastDistance = 4f;
        private float baseDamageMultiplier = 1f;
        private int baseMaxHealth = 3;
        private float baseMoveSpeed = 10f;
        private float baseMaxShootForce = 4f;

        [Header("Upgrade Increments (Base)")]
        private const float RangeIncrement = 2f;
        private const float DamageIncrement = 0.5f;
        private const int HealthIncrement = 1;
        private const float MoveSpeedIncrement = 0.3f;
        private const float LineSpeedIncrement = 0.1f;

        public enum Rarity
        {
            Common,
            Rare,
            Epic,
            Unique,
            Legendary
        }

        public enum UpgradeType
        {
            RodRange,
            Power,
            Health,
            MoveSpeed,
            LineSpeed
        }

        public struct Offer
        {
            public UpgradeType Type;
            public string Description;  // e.g., "Rod Range", "Power", "Health"
            public Func<bool> Purchase;
            public int Cost;
            public Rarity Rarity;
            public float EffectMultiplier;
        }

        private readonly List<Offer> currentOffers = new List<Offer>(5);
        private bool offersGenerated = false;
        private HashSet<UpgradeType> purchasedUpgradesThisVisit = new HashSet<UpgradeType>();
        private static int shopVisitCount = 0;

        public static void ResetShopVisits()
        {
            shopVisitCount = 0;
        }

        private void SetBaseStats()
        {
            EnsurePlayerRef();
            if (!playerController)
            {
                Debug.LogWarning("[ShopContent] PlayerController not found, cannot set base stats. Will retry in Start.");
                return;
            }
            
            baseMaxCastDistance = playerController.maxCastDistance;
            baseDamageMultiplier = playerController.damageMultiplier;
            baseMoveSpeed = playerController.moveSpeed;
            baseMaxHealth = playerController.maxHealth;
            baseMaxShootForce = playerController.maxShootForce;
        }

        private void Awake()
        {
            // Force baseCost to 10 to ensure correct pricing (ignore Inspector value)
            baseCost = 10;
        }


        private void Start()
        {
            var col = GetComponent<Collider2D>();
            if (col)
            {
                col.isTrigger = true;
            }

            if (!shopUI)
            {
                shopUI = GetComponentInChildren<RandomShopUI>(true);
            }

            // Ensure player reference is set before setting base stats
            EnsurePlayerRef();
            SetBaseStats();
        }
        
        private void OnEnable()
        {
            // When Shop Room is entered (activated), generate new offers
            purchasedUpgradesThisVisit.Clear();
            
            // Increment shop visit count
            shopVisitCount++;
            
            // Generate fresh offers when entering shop room
            GenerateAllOffers();
            
            Debug.Log($"[ShopContent] Shop Room entered. Generated new offers. Visit count: {shopVisitCount}");
        }
        
        private void OnDisable()
        {
            // When Shop Room is exited (deactivated), reset offer generation flag
            offersGenerated = false;
            Debug.Log("[ShopContent] Shop Room exited. Offers will be regenerated on next visit.");
        }

        // ===== UPGRADE SYSTEM PUBLIC API =====

        public List<Offer> GenerateAllOffers()
        {
            // Only generate offers once per shop room instance
            if (offersGenerated)
            {
                return currentOffers;
            }

            EnsurePlayerRef();
            currentOffers.Clear();

            // 1) Rod Range (maxCastDistance)
            int rangeLevel = GetRangeLevel();
            Rarity rangeRarity = RollRandomRarity();
            float rangeMultiplier = GetMultiplierForRarity(rangeRarity);
            int costRange = ComputeCost(rangeLevel, rangeRarity);
            currentOffers.Add(new Offer
            {
                Type = UpgradeType.RodRange,
                Description = "Rod Range",
                Purchase = () => UpgradeRange(costRange, rangeMultiplier),
                Cost = costRange,
                Rarity = rangeRarity,
                EffectMultiplier = rangeMultiplier
            });

            // 2) Power (damageMultiplier)
            int damageLevel = GetDamageLevel();
            Rarity damageRarity = RollRandomRarity();
            float damageMultiplier = GetMultiplierForRarity(damageRarity);
            int costDamage = ComputeCost(damageLevel, damageRarity);
            currentOffers.Add(new Offer
            {
                Type = UpgradeType.Power,
                Description = "Power",
                Purchase = () => UpgradeDamage(costDamage, damageMultiplier),
                Cost = costDamage,
                Rarity = damageRarity,
                EffectMultiplier = damageMultiplier
            });

            // 3) Health (maxHealth)
            int healthLevel = GetHealthLevel();
            Rarity healthRarity = RollRandomRarity();
            float healthMultiplier = GetMultiplierForRarity(healthRarity);
            int costHealth = ComputeCost(healthLevel, healthRarity);
            currentOffers.Add(new Offer
            {
                Type = UpgradeType.Health,
                Description = "Health",
                Purchase = () => UpgradeHealth(costHealth, healthMultiplier),
                Cost = costHealth,
                Rarity = healthRarity,
                EffectMultiplier = healthMultiplier
            });

            // 4) Move Speed (moveSpeed)
            int moveSpeedLevel = GetMoveSpeedLevel();
            Rarity moveSpeedRarity = RollRandomRarity();
            float moveSpeedMultiplier = GetMultiplierForRarity(moveSpeedRarity);
            int costMoveSpeed = ComputeCost(moveSpeedLevel, moveSpeedRarity);
            currentOffers.Add(new Offer
            {
                Type = UpgradeType.MoveSpeed,
                Description = "Move Speed",
                Purchase = () => UpgradeMoveSpeed(costMoveSpeed, moveSpeedMultiplier),
                Cost = costMoveSpeed,
                Rarity = moveSpeedRarity,
                EffectMultiplier = moveSpeedMultiplier
            });

            // 5) Line Speed (maxShootForce)
            int lineSpeedLevel = GetLineSpeedLevel();
            Rarity lineSpeedRarity = RollRandomRarity();
            float lineSpeedMultiplier = GetMultiplierForRarity(lineSpeedRarity);
            int costLineSpeed = ComputeCost(lineSpeedLevel, lineSpeedRarity);
            currentOffers.Add(new Offer
            {
                Type = UpgradeType.LineSpeed,
                Description = "Line Speed",
                Purchase = () => UpgradeLineSpeed(costLineSpeed, lineSpeedMultiplier),
                Cost = costLineSpeed,
                Rarity = lineSpeedRarity,
                EffectMultiplier = lineSpeedMultiplier
            });

            offersGenerated = true;
            Debug.Log("[ShopContent] Generated 5 offers for this shop room");
            return currentOffers;
        }

        public List<Offer> GetCurrentOffers()
        {
            return currentOffers;
        }

        public bool PurchaseUpgrade(int offerIndex)
        {
            EnsurePlayerRef();
            
            if (offerIndex < 0 || offerIndex >= currentOffers.Count)
            {
                Debug.LogWarning($"[ShopContent] Invalid offer index: {offerIndex}");
                return false;
            }

            var offer = currentOffers[offerIndex];
            
            // Multiple purchases allowed - removed the check for purchasedUpgradesThisVisit
            
            if (!playerController)
            {
                Debug.LogError("[ShopContent] PlayerController is null, cannot purchase upgrade");
                return false;
            }
            
            // Recalculate cost based on current level (cost increases with level)
            int currentLevel = GetLevelForType(offer.Type);
            int recalculatedCost = ComputeCost(currentLevel, offer.Rarity);
            
            // Update the offer's cost
            offer.Cost = recalculatedCost;
            currentOffers[offerIndex] = offer;
            
            // Check if player has enough coins before attempting purchase
            if (playerController.coins < recalculatedCost)
            {
                Debug.Log($"[ShopContent] Not enough coins. Required: {recalculatedCost}, Have: {playerController.coins}");
                return false;
            }
            
            // Call the upgrade method directly with recalculated cost
            bool purchaseResult = offer.Type switch
            {
                UpgradeType.RodRange => UpgradeRange(recalculatedCost, offer.EffectMultiplier),
                UpgradeType.Power => UpgradeDamage(recalculatedCost, offer.EffectMultiplier),
                UpgradeType.Health => UpgradeHealth(recalculatedCost, offer.EffectMultiplier),
                UpgradeType.MoveSpeed => UpgradeMoveSpeed(recalculatedCost, offer.EffectMultiplier),
                UpgradeType.LineSpeed => UpgradeLineSpeed(recalculatedCost, offer.EffectMultiplier),
                _ => false
            };
            
            if (purchaseResult)
            {
                // Update cost for the NEXT level so UI can display it
                int nextLevel = GetLevelForType(offer.Type);
                int nextCost = ComputeCost(nextLevel, offer.Rarity);
                offer.Cost = nextCost;
                currentOffers[offerIndex] = offer;

                // Multiple purchases allowed - not tracking purchased upgrades anymore
                Debug.Log($"[ShopContent] Successfully purchased: {offer.Type} for {recalculatedCost} coins. Remaining coins: {playerController.coins}");
                return true;
            }
            else
            {
                Debug.LogWarning($"[ShopContent] Purchase failed for {offer.Type}");
                return false;
            }
        }
        
        public bool IsUpgradePurchased(UpgradeType type)
        {
            return purchasedUpgradesThisVisit.Contains(type);
        }

        public int GetPlayerCoins()
        {
            return playerController != null ? playerController.coins : 0;
        }

        // ===== LEVEL CALCULATION =====

        public int GetLevelForType(UpgradeType type)
        {
            return type switch
            {
                UpgradeType.RodRange => GetRangeLevel(),
                UpgradeType.Power => GetDamageLevel(),
                UpgradeType.Health => GetHealthLevel(),
                UpgradeType.MoveSpeed => GetMoveSpeedLevel(),
                UpgradeType.LineSpeed => GetLineSpeedLevel(),
                _ => 0
            };
        }

        private int GetRangeLevel()
        {
            if (!playerController) return 0;
            float currentValue = playerController.maxCastDistance;
            return Mathf.RoundToInt((currentValue - baseMaxCastDistance) / RangeIncrement);
        }

        private int GetDamageLevel()
        {
            if (!playerController) return 0;
            float currentValue = playerController.damageMultiplier;
            return Mathf.RoundToInt((currentValue - baseDamageMultiplier) / DamageIncrement);
        }

        private int GetHealthLevel()
        {
            if (!playerController) return 0;
            int currentValue = playerController.maxHealth;
            return (currentValue - baseMaxHealth) / HealthIncrement;
        }

        private int GetMoveSpeedLevel()
        {
            if (!playerController) return 0;
            float currentValue = playerController.moveSpeed;
            return Mathf.RoundToInt((currentValue - baseMoveSpeed) / MoveSpeedIncrement);
        }

        private int GetLineSpeedLevel()
        {
            if (!playerController) return 0;
            float currentValue = playerController.maxShootForce;
            return Mathf.RoundToInt((currentValue - baseMaxShootForce) / LineSpeedIncrement);
        }

        // ===== UPGRADE METHODS =====

        private bool UpgradeRange(int cost, float multiplier)
        {
            if (!playerController) return false;
            if (playerController.coins < cost) return false;

            float actualIncrease = RangeIncrement * multiplier;
            playerController.maxCastDistance += actualIncrease;
            playerController.coins -= cost;

            Debug.Log($"[ShopContent] Upgraded Range by +{actualIncrease:F1} (x{multiplier:F1}) to {playerController.maxCastDistance}");
            return true;
        }

        private bool UpgradeDamage(int cost, float multiplier)
        {
            if (!playerController) return false;
            if (playerController.coins < cost) return false;

            float actualIncrease = DamageIncrement * multiplier;
            playerController.damageMultiplier += actualIncrease;
            playerController.coins -= cost;

            Debug.Log($"[ShopContent] Upgraded Damage by +{actualIncrease:F2} (x{multiplier:F1}) to {playerController.damageMultiplier}");
            return true;
        }

        private bool UpgradeHealth(int cost, float multiplier)
        {
            if (!playerController) return false;
            if (playerController.coins < cost) return false;

            int actualIncrease = Mathf.RoundToInt(HealthIncrement * multiplier);
            playerController.maxHealth += actualIncrease;
            playerController.health += actualIncrease;
            playerController.coins -= cost;

            Debug.Log($"[ShopContent] Upgraded Health by +{actualIncrease} (x{multiplier:F1}) to {playerController.maxHealth}");
            return true;
        }

        private bool UpgradeMoveSpeed(int cost, float multiplier)
        {
            if (!playerController) return false;
            if (playerController.coins < cost) return false;

            float actualIncrease = MoveSpeedIncrement * multiplier;
            playerController.moveSpeed += actualIncrease;
            playerController.coins -= cost;

            Debug.Log($"[ShopContent] Upgraded Move Speed by +{actualIncrease:F2} (x{multiplier:F1}) to {playerController.moveSpeed}");
            return true;
        }

        private bool UpgradeLineSpeed(int cost, float multiplier)
        {
            if (!playerController) return false;
            if (playerController.coins < cost) return false;

            float actualIncrease = LineSpeedIncrement * multiplier;
            playerController.maxShootForce += actualIncrease;
            playerController.coins -= cost;

            Debug.Log($"[ShopContent] Upgraded Line Speed by +{actualIncrease:F2} (x{multiplier:F1}) to {playerController.maxShootForce}");
            return true;
        }

        // ===== FREE UPGRADE METHODS (for rank rewards) =====

        /// <summary>
        /// Purchases an upgrade for free (used for rank rewards).
        /// </summary>
        public bool PurchaseUpgradeFree(UpgradeType type, float multiplier)
        {
            if (!playerController) return false;

            return type switch
            {
                UpgradeType.RodRange => UpgradeRangeFree(multiplier),
                UpgradeType.Power => UpgradeDamageFree(multiplier),
                UpgradeType.Health => UpgradeHealthFree(multiplier),
                UpgradeType.MoveSpeed => UpgradeMoveSpeedFree(multiplier),
                UpgradeType.LineSpeed => UpgradeLineSpeedFree(multiplier),
                _ => false
            };
        }

        private bool UpgradeRangeFree(float multiplier)
        {
            if (!playerController) return false;

            float actualIncrease = RangeIncrement * multiplier;
            playerController.maxCastDistance += actualIncrease;

            Debug.Log($"[ShopContent] FREE Upgraded Range by +{actualIncrease:F1} (x{multiplier:F1}) to {playerController.maxCastDistance}");
            return true;
        }

        private bool UpgradeDamageFree(float multiplier)
        {
            if (!playerController) return false;

            float actualIncrease = DamageIncrement * multiplier;
            playerController.damageMultiplier += actualIncrease;

            Debug.Log($"[ShopContent] FREE Upgraded Damage by +{actualIncrease:F2} (x{multiplier:F1}) to {playerController.damageMultiplier}");
            return true;
        }

        private bool UpgradeHealthFree(float multiplier)
        {
            if (!playerController) return false;

            int actualIncrease = Mathf.RoundToInt(HealthIncrement * multiplier);
            playerController.maxHealth += actualIncrease;
            playerController.health += actualIncrease;

            Debug.Log($"[ShopContent] FREE Upgraded Health by +{actualIncrease} (x{multiplier:F1}) to {playerController.maxHealth}");
            return true;
        }

        private bool UpgradeMoveSpeedFree(float multiplier)
        {
            if (!playerController) return false;

            float actualIncrease = MoveSpeedIncrement * multiplier;
            playerController.moveSpeed += actualIncrease;

            Debug.Log($"[ShopContent] FREE Upgraded Move Speed by +{actualIncrease:F2} (x{multiplier:F1}) to {playerController.moveSpeed}");
            return true;
        }

        private bool UpgradeLineSpeedFree(float multiplier)
        {
            if (!playerController) return false;

            float actualIncrease = LineSpeedIncrement * multiplier;
            playerController.maxShootForce += actualIncrease;

            Debug.Log($"[ShopContent] FREE Upgraded Line Speed by +{actualIncrease:F2} (x{multiplier:F1}) to {playerController.maxShootForce}");
            return true;
        }

        // ===== COST CALCULATION =====

        private int ComputeCost(int level, Rarity rarity)
        {
            // Force base cost to 10 (ignore Inspector value to ensure consistency)
            const int actualBaseCost = 10;
            
            // Level-based cost: now uses a more gradual multiplier (1.3x per level instead of 2x)
            // Level 0→1: 10, Level 1→2: 13, Level 2→3: 17, Level 3→4: 22, Level 4→5: 29
            var levelCost = actualBaseCost * Mathf.Pow(levelCostMultiplier, level);

            // Increase cost per shop visit - now much smaller (1.02x instead of 1.1x)
            // First visit: no multiplier, second visit: 1.02x, third visit: 1.0404x, etc.
            float shopVisitMultiplier = Mathf.Pow(costIncreasePerShopVisit, shopVisitCount - 1);
            
            // Don't add rarity surcharge - keep costs consistent based on level only
            var totalCost = Mathf.RoundToInt(levelCost * shopVisitMultiplier);
            return Mathf.Max(1, totalCost);
        }

        // ===== UTILITY =====

        private void EnsurePlayerRef()
        {
            if (!playerController)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p) playerController = p.GetComponent<PlayerController>();
            }

            if (!playerController)
            {
                Debug.LogError("[ShopRoomController] PlayerController not found!");
            }
        }

        // ===== RARITY SYSTEM =====

        private Rarity RollRandomRarity()
        {
            int totalWeight = commonWeight + rareWeight + epicWeight + uniqueWeight + legendaryWeight;
            int roll = UnityEngine.Random.Range(0, totalWeight);

            int cumulative = 0;
            cumulative += commonWeight;
            if (roll < cumulative) return Rarity.Common;

            cumulative += rareWeight;
            if (roll < cumulative) return Rarity.Rare;

            cumulative += epicWeight;
            if (roll < cumulative) return Rarity.Epic;

            cumulative += uniqueWeight;
            if (roll < cumulative) return Rarity.Unique;

            return Rarity.Legendary;
        }

        public float GetMultiplierForRarity(Rarity rarity)
        {
            return rarity switch
            {
                Rarity.Common => commonMultiplier,
                Rarity.Rare => rareMultiplier,
                Rarity.Epic => epicMultiplier,
                Rarity.Unique => uniqueMultiplier,
                Rarity.Legendary => legendaryMultiplier,
                _ => 1.0f
            };
        }

        private int GetSurchargeForRarity(Rarity rarity)
        {
            return rarity switch
            {
                Rarity.Common => commonSurcharge,
                Rarity.Rare => rareSurcharge,
                Rarity.Epic => epicSurcharge,
                Rarity.Unique => uniqueSurcharge,
                Rarity.Legendary => legendarySurcharge,
                _ => 0
            };
        }

        public Color GetColorForRarity(Rarity rarity)
        {
            return rarity switch
            {
                Rarity.Common => new Color(0.8f, 0.8f, 0.8f, 1f),  
                Rarity.Rare => new Color(0.2f, 0.6f, 1f, 1f),      
                Rarity.Epic => new Color(0.6f, 0.2f, 1f, 1f),      
                Rarity.Unique => new Color(1f, 0.6f, 0.2f, 1f),  
                Rarity.Legendary => new Color(1f, 0.9f, 0.2f, 1f),
                _ => Color.white
            };
        }

        // ===== TRIGGER =====

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            
            // Just open the UI - offers were already generated when entering the room
            if (shopUI)
            {
                shopUI.OpenShop();
            }
            else
            {
                Debug.LogWarning("[ShopRoomController] RandomShopUI not found!");
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            // Don't auto-close when leaving trigger - only close via exit button
            // This allows the game to stay paused until the player explicitly exits
            // if (!other.CompareTag("Player")) return;
            // if (shopUI)
            // {
            //     shopUI.CloseUI();
            // }
        }
    }
}
