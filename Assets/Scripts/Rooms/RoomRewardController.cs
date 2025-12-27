using Player;
using UnityEngine;

namespace Rooms
{
    /// <summary>
    /// Handles spawning the appropriate reward when a room is cleared, based on the sequence manager's plan.
    /// </summary>
    [RequireComponent(typeof(RoomController))]
    public class RoomRewardController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RoomController roomController;
        [SerializeField] private Transform rewardSpawnPoint;
        [SerializeField] private GameObject coinCollectablePrefab;
        [SerializeField] private GameObject heartCollectablePrefab;

        [Header("Fallbacks")]
        [SerializeField] private string spawnPointName = "RewardSpawnLocation";

        [Header("Rank-Based Rewards")]
        [Tooltip("Base coin reward amount")]
        [SerializeField] private int baseCoinReward = 10;
        [Tooltip("Base health reward amount")]
        [SerializeField] private int baseHealthReward = 1;
        [Tooltip("Apply rank multiplier to rewards")]
        [SerializeField] private bool useRankMultiplier = true;

        private RoomSequenceManager sequenceManager;
        private RoomSequenceManager.RoomRewardType rewardType = RoomSequenceManager.RoomRewardType.Enemy;
        private bool rewardSpawned;
        private bool awaitingRewardPickup;
        private bool offerShopDoor;
        private bool shopDoorSpawned;
        private RoomRankSystem.Rank currentRank = RoomRankSystem.Rank.C;

        private void Awake()
        {
            CacheReferences();
        }

        private void OnEnable()
        {
            CacheReferences();
            if (roomController != null)
            {
                roomController.OnRoomCleared += HandleRoomCleared;
                roomController.OnRoomClearedWithRank += HandleRoomClearedWithRank;
            }
        }

        private void OnDisable()
        {
            if (roomController != null)
            {
                roomController.OnRoomCleared -= HandleRoomCleared;
                roomController.OnRoomClearedWithRank -= HandleRoomClearedWithRank;
            }
        }

        public void Configure(RoomSequenceManager manager, RoomSequenceManager.RoomRewardType reward, bool shouldOfferShopDoor)
        {
            sequenceManager = manager;
            rewardType = reward;
            offerShopDoor = shouldOfferShopDoor;
            shopDoorSpawned = false;
            rewardSpawned = false;
            awaitingRewardPickup = false;

            Debug.Log($"RoomRewardController: {gameObject.name} configured for {rewardType}.", this);
        }

        private void HandleRoomCleared(PlayerController player)
        {
            if (sequenceManager != null && sequenceManager.ShouldEndRunAfterCurrentRoom())
            {
                HandleFinalStageCompletion();
                return;
            }

            TryHandleShopDoor();

            if (roomController != null)
            {
                currentRank = roomController.GetCurrentRank();
            }

            roomController?.ForceSpawnExit();

            if (rewardType == RoomSequenceManager.RoomRewardType.Enemy)
            {
                roomController?.SetRewardDoorLockState(false);
                rewardSpawned = true;
                return;
            }

            if (rewardSpawned)
            {
                return;
            }

            rewardSpawned = true;
            roomController?.SetRewardDoorLockState(true);

            bool rewardSpawnedSuccessfully = false;

            switch (rewardType)
            {
                case RoomSequenceManager.RoomRewardType.CoinReward:
                    rewardSpawnedSuccessfully = SpawnRankBasedCoinReward();
                    break;
                case RoomSequenceManager.RoomRewardType.HealthReward:
                    rewardSpawnedSuccessfully = SpawnRankBasedHealthReward();
                    break;
                default:
                    rewardSpawnedSuccessfully = false;
                    break;
            }

            if (!rewardSpawnedSuccessfully)
            {
                Debug.LogWarning($"RoomRewardController: Failed to spawn reward for {rewardType}. Unlocking exits to prevent soft lock.", this);
                roomController?.SetRewardDoorLockState(false);
                roomController?.ForceSpawnExit();
            }
        }

        private void HandleRoomClearedWithRank(PlayerController player, RoomRankSystem.Rank rank, float completionTime)
        {
            currentRank = rank;
            Debug.Log($"[RoomRewardController] Room cleared with rank: {rank}, Time: {completionTime:F2}s");
        }

        private bool SpawnRankBasedCoinReward()
        {
            if (coinCollectablePrefab == null)
            {
                Debug.LogWarning($"RoomRewardController: Missing coin prefab on {gameObject.name}.", this);
                return false;
            }

            // Fixed coin reward amount - always 3 coins
            int rewardAmount = 3;

            Transform spawnParent = rewardSpawnPoint != null ? rewardSpawnPoint : transform;
            GameObject coin = Instantiate(coinCollectablePrefab, spawnParent.position, spawnParent.rotation, spawnParent);

            var coinController = coin.GetComponent<CoinCollectableController>();
            if (coinController == null)
            {
                Debug.LogWarning("RoomRewardController: Coin reward prefab is missing CoinCollectableController.", this);
                return false;
            }

            // Set the coin value to fixed 3 coins
            coinController.SetCoinValue(rewardAmount);
            coinController.RegisterOnCollectedCallback(HandleRewardCollected);
            
            // Register coin with RoomController so portal doesn't spawn until collected
            if (roomController != null)
            {
                roomController.RegisterCoin(coinController);
                Debug.Log("[RoomRewardController] Reward coin registered with RoomController");
            }
            
            awaitingRewardPickup = true;

            // Spawn multiple coin collectables based on rank
            // For simplicity, we'll spawn one collectable per coin value
            // You may need to modify CoinCollectableController to accept a value parameter
            // for (int i = 0; i < rewardAmount; i++)
            // {
            //     GameObject coin = Instantiate(coinCollectablePrefab, spawnParent.position, spawnParent.rotation, spawnParent);
            //     // Add slight offset to prevent overlap
            //     // Vector3 offset = Random.insideUnitCircle * 1f;
            //
            //     var offset = new Vector3(0f,0f,0f);
            //     coin.transform.position += offset;
            // }

            Debug.Log($"[RoomRewardController] Spawned {rewardAmount} coins (fixed amount)");
            return true;
        }

        private bool SpawnRankBasedHealthReward()
        {
            if (heartCollectablePrefab == null)
            {
                Debug.LogWarning($"RoomRewardController: Missing heart prefab on {gameObject.name}.", this);
                return false;
            }

            float multiplier = useRankMultiplier ? RoomRankSystem.GetRewardMultiplier(currentRank) : 1f;
            int rewardAmount = 1;

            Transform spawnParent = rewardSpawnPoint != null ? rewardSpawnPoint : transform;
            GameObject heart = Instantiate(heartCollectablePrefab, spawnParent.position, spawnParent.rotation, spawnParent);

            var heartController = heart.GetComponent<HeartCollectableController>();
            if (heartController == null)
            {
                Debug.LogWarning("RoomRewardController: Heart reward prefab is missing HeartCollectableController.", this);
                return false;
            }

            heartController.RegisterOnCollectedCallback(HandleRewardCollected);
            awaitingRewardPickup = true;

            // // Spawn health collectables based on rank
            // for (int i = 0; i < rewardAmount; i++)
            // {
            //     GameObject heart = Instantiate(heartCollectablePrefab, spawnParent.position, spawnParent.rotation, spawnParent);
            //     // Add slight offset to prevent overlap
            //     // Vector3 offset = Random.insideUnitCircle * 0.5f;
            //     // heart.transform.position += offset;
            //     
            //     var offset = new Vector3(0f,0f,0f);
            //     heart.transform.position += offset;
            // }

            Debug.Log($"[RoomRewardController] Spawned {rewardAmount} hearts (Rank: {currentRank}, Multiplier: {multiplier:F2}x)");
            return true;
        }

        private void HandleRewardCollected()
        {
            if (!awaitingRewardPickup)
            {
                return;
            }

            awaitingRewardPickup = false;

            roomController?.SetRewardDoorLockState(false);
            roomController?.ForceSpawnExit();
        }

        private void HandleFinalStageCompletion()
        {
            rewardSpawned = true;
            awaitingRewardPickup = false;
            roomController?.SetRewardDoorLockState(true);
            Debug.Log("[RoomRewardController] Final stage cleared. Triggering leaderboard.", this);
            sequenceManager?.HandleFinalRoomCleared();
        }

        private void TryHandleShopDoor()
        {
            if (sequenceManager == null)
            {
                Debug.LogWarning("RoomRewardController: Cannot process shop cadence, sequence manager missing.", this);
                return;
            }

            bool spawnDoorThisRoom = sequenceManager.NotifyRoomCleared(offerShopDoor);

            if (!spawnDoorThisRoom)
            {
                return;
            }

            if (shopDoorSpawned)
            {
                return;
            }

            if (roomController == null)
            {
                Debug.LogWarning("RoomRewardController: Cannot spawn shop door, room controller missing.", this);
                return;
            }

            roomController.SpawnShopExit();
            shopDoorSpawned = true;
        }

        private void CacheReferences()
        {
            if (roomController == null)
            {
                roomController = GetComponent<RoomController>();
            }

            if (rewardSpawnPoint == null)
            {
                rewardSpawnPoint = transform.Find(spawnPointName);
            }
        }
    }
}
