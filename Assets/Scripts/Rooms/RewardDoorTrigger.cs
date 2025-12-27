using Player;
using UnityEngine;
using Manager;

namespace Rooms
{
    public class RewardDoorTrigger : MonoBehaviour
    {
        [SerializeField] private RoomSequenceManager.RoomRewardType rewardType;
        [SerializeField] private bool destroyAfterUse = true;
        [SerializeField] private Collider2D triggerCollider;

        private bool locked;
        private bool hasBeenUsed = false; // Prevent multiple triggers

        public RoomSequenceManager.RoomRewardType RewardType => rewardType;

        private void Awake()
        {
            if (triggerCollider == null)
            {
                triggerCollider = GetComponent<Collider2D>();
            }

            ApplyColliderState();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (locked || hasBeenUsed)
            {
                return;
            }

            if (!other.CompareTag("Player"))
                return;

            var player = other.GetComponent<PlayerController>() ??
                         other.GetComponentInParent<PlayerController>();
            if (player == null)
                return;
            
            // Mark as used immediately to prevent multiple triggers
            hasBeenUsed = true;

            var sequenceManager = FindFirstObjectByType<RoomSequenceManager>();
            if (sequenceManager == null)
            {
                Debug.LogWarning("RewardDoorTrigger: RoomSequenceManager not found.");
                return;
            }

            string portalType = rewardType == RoomSequenceManager.RoomRewardType.CoinReward ? "coin" : 
                               rewardType == RoomSequenceManager.RoomRewardType.HealthReward ? "health" : 
                               rewardType == RoomSequenceManager.RoomRewardType.Shop ? "shop" : "unknown";

            if (AnalyticsManager.Instance != null)
            {
                AnalyticsManager.Instance.LogPortalChoiceEvent(portalType);
            }
            
            // Give reward immediately when entering portal
            GiveImmediateReward(player, rewardType);
            
            sequenceManager.RequestRewardRoom(rewardType, player);

            player.OnDoorEnter();

            if (destroyAfterUse)
                Destroy(gameObject);
        }

        public void Initialize(RoomSequenceManager manager, PlayerController player)
        {
            // Intentionally left blank for future customization; allows RoomRewardController to pass cached refs.
        }

        public void SetLocked(bool value)
        {
            locked = value;
            ApplyColliderState();
        }

        private void ApplyColliderState()
        {
            if (triggerCollider != null)
            {
                triggerCollider.enabled = !locked;
            }
        }
        
        /// <summary>
        /// Gives the reward immediately when player enters the portal.
        /// </summary>
        private void GiveImmediateReward(PlayerController player, RoomSequenceManager.RoomRewardType type)
        {
            if (player == null) return;
            
            switch (type)
            {
                case RoomSequenceManager.RoomRewardType.CoinReward:
                    // Give 3 coins immediately
                    int coinReward = 3;
                    int newCoinTotal = player.coins + coinReward;
                    player.SetCoins(newCoinTotal);
                    
                    // Log coin collection event
                    if (AnalyticsManager.Instance != null)
                    {
                        AnalyticsManager.Instance.LogCoinCollectEvent(coinReward, newCoinTotal);
                    }
                    
                    Debug.Log($"[RewardDoorTrigger] Gave {coinReward} coins immediately. Total: {newCoinTotal}");
                    break;
                    
                case RoomSequenceManager.RoomRewardType.HealthReward:
                    // Heal 1 HP immediately (only if not at full health)
                    if (player.health < player.maxHealth)
                    {
                        player.Heal(1);
                        Debug.Log($"[RewardDoorTrigger] Healed 1 HP immediately. Current health: {player.health}/{player.maxHealth}");
                    }
                    else
                    {
                        Debug.Log($"[RewardDoorTrigger] Player already at full health, no healing needed.");
                    }
                    break;
                    
                case RoomSequenceManager.RoomRewardType.Shop:
                    // Shop doesn't give immediate reward
                    break;
            }
        }
    }
}