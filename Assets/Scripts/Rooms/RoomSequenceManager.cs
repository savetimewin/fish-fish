using System;
using System.Collections.Generic;
using Manager;
using Player;
using Shop;
using UnityEngine;

namespace Rooms
{
    /// <summary>
    /// Handles the flow of selecting rooms from the pool and teleporting the player between them.
    /// </summary>
    public class RoomSequenceManager : MonoBehaviour
    {
        public enum RoomRewardType
        {
            Enemy,
            HealthReward,
            CoinReward,
            Shop
        }
        [Header("References")]
        [SerializeField] private RoomPoolManager roomPool;
        [SerializeField] private StartingRoom.StartingRoomController startingRoomController;
        [SerializeField] private GameObject startingRoomRoot;
        [Tooltip("Name of the child transform used as the spawn point inside each room.")]
        [SerializeField] private string roomSpawnPointName = "spawn point";
        [Header("Player Safety")]
        [SerializeField] private float entryInvincibilityDuration = 3f;
        [SerializeField] private bool entryInvincibilityBlink = true;

    private readonly List<GameObject> orderedRooms = new();
    private int nextRoomIndex = 0;
    private GameObject activeRoom;
    private PlayerController player;
    private bool hasTransitionedOutOfStartingRoom;
    private readonly Dictionary<GameObject, RoomRewardType> roomRewards = new();
    private RoomRewardType pendingRewardType = RoomRewardType.Enemy;

    [Header("Shop Room Settings")]
    public bool haveToCheckShopRoom = true;
    [SerializeField] private int shopRoomInterval = 3;
    private int roomsClearedSinceShop = 0;
    private GameObject shopRoomPrefab;

    [Header("Stage Progression")]
    private int totalRoomsEntered = 0;
    private int currentStage = 0;
    private int currentLevel = 0;
    [Header("Run Completion")]
    [SerializeField] private int finalStageIndex = 4;
    [SerializeField] private GameOverManager gameOverManager;
    private bool runCompleted = false;

    public static event System.Action<int, int> OnStageProgressed;
    public int CurrentStage => currentStage;
    public int CurrentLevel => currentLevel;

        private void Awake()
        {
            if (roomPool == null)
            {
                roomPool = GetComponent<RoomPoolManager>();
                if (roomPool == null)
                {
                    roomPool = FindFirstObjectByType<RoomPoolManager>();
                }

                if (roomPool == null)
                {
                    Debug.LogWarning("RoomSequenceManager: RoomPoolManager reference not assigned and none found in scene.", this);
                }
            }

            if (startingRoomController == null)
            {
                startingRoomController = FindFirstObjectByType<StartingRoom.StartingRoomController>();
                if (startingRoomController == null)
                {
                    Debug.LogWarning("RoomSequenceManager: StartingRoomController reference not assigned and none found in scene.", this);
                }
            }

            if (startingRoomRoot == null && startingRoomController != null)
            {
                startingRoomRoot = startingRoomController.gameObject;
            }

            player = FindFirstObjectByType<PlayerController>();
            
            if (roomPool != null)
            {
                shopRoomPrefab = roomPool.GetShopRoom();
                if (shopRoomPrefab != null)
                {
                    shopRoomPrefab.SetActive(false);
                    Debug.Log($"RoomSequenceManager: ShopRoom found: {shopRoomPrefab.name}. ShopRoom will appear every {shopRoomInterval} room(s).", this);
                }
                else
                {
                    Debug.LogError("RoomSequenceManager: ShopRoom not found in room pool! Make sure ShopRoom prefab is in RoomPoolManager's roomPrefabs list.", this);
                    var allRooms = roomPool.GetAllRooms();
                    var roomNames = new List<string>();
                    foreach (var room in allRooms)
                    {
                        roomNames.Add(room != null ? room.name : "null");
                    }
                    Debug.LogError($"RoomSequenceManager: Available rooms in pool: {string.Join(", ", roomNames)}", this);
                }
            }
            else
            {
                Debug.LogError("RoomSequenceManager: roomPool is null! Cannot find ShopRoom.", this);
            }

            if (gameOverManager == null)
            {
                gameOverManager = FindFirstObjectByType<GameOverManager>();
            }
        }

        private void Start()
        {
            Debug.Log("RoomSequenceManager: Start invoked.", this);
            RebuildQueuesAndPlacePlayer();

            if (startingRoomController != null)
            {
                startingRoomController.DoorPressed += HandleStartingRoomDoor;
            }
        }

        private void OnDisable()
        {
            DetachStartingRoomDoor();
        }

        private void EnqueueRooms(IReadOnlyList<GameObject> rooms)
        {
            orderedRooms.Clear();
            roomRewards.Clear();
            nextRoomIndex = 0;

            if (rooms == null || rooms.Count == 0)
            {
                Debug.LogWarning("RoomSequenceManager: No rooms provided to enqueue.", this);
                return;
            }

            List<string> orderSummary = new List<string>(rooms.Count);

            for (int i = 0; i < rooms.Count; i++)
            {
                var room = rooms[i];
                if (room == null)
                {
                    continue;
                }

                orderedRooms.Add(room);
                roomRewards[room] = RoomRewardType.Enemy;
                orderSummary.Add(room.name);
            }

            if (orderSummary.Count > 0)
            {
                Debug.Log($"RoomSequenceManager: Stage-locked order -> {string.Join(" -> ", orderSummary)}", this);
            }
        }

        

        private void HandleStartingRoomDoor(PlayerController playerController)
        {
            if (hasTransitionedOutOfStartingRoom)
            {
                return;
            }

            hasTransitionedOutOfStartingRoom = true;

            if (startingRoomController != null)
            {
                startingRoomController.DoorPressed -= HandleStartingRoomDoor;
            }

            if (startingRoomRoot != null)
            {
                startingRoomRoot.SetActive(false);
                Debug.Log("RoomSequenceManager: Starting room hidden.", this);
            }

            Debug.Log($"RoomSequenceManager: Rooms queued before activation -> {orderedRooms.Count}.", this);

            // Start global playtime timer when entering first room
            if (GlobalPlaytimeManager.Instance != null)
            {
                GlobalPlaytimeManager.Instance.ResetTimer();
                GlobalPlaytimeManager.Instance.StartTimer();
                Debug.Log("RoomSequenceManager: Global playtime timer started!");
            }

            ResetStageProgression();
            pendingRewardType = RoomRewardType.Enemy;
            runCompleted = false;
            if (haveToCheckShopRoom)
            {
                ActivateShopRoom(playerController);
            }
            else
            {
                ActivateNextRoom(playerController);
            }
        }

        public void RequestRewardRoom(RoomRewardType rewardType, PlayerController playerController)
        {
            if (rewardType == RoomRewardType.Shop)
            {
                if (shopRoomPrefab == null)
                {
                    Debug.LogError("RoomSequenceManager: shopRoomPrefab is NULL! Cannot activate ShopRoom despite shop door selection.", this);
                    return;
                }

                roomsClearedSinceShop = 0;
                ActivateShopRoom(playerController);
                return;
            }

            if (activeRoom != null && (activeRoom == shopRoomPrefab || activeRoom.name.Contains("ShopRoom", System.StringComparison.OrdinalIgnoreCase)))
            {
                Debug.Log("RoomSequenceManager: Exiting ShopRoom, proceeding to next room.", this);
                roomsClearedSinceShop = 0;
                pendingRewardType = rewardType;
                ActivateNextRoom(playerController);
                return;
            }

            // Immediate reward is given at portal entry for instant feedback
            // But we still spawn the reward room with additional drops
            pendingRewardType = rewardType;
            ActivateNextRoom(playerController);
        }
        
        
        /// <summary>
        /// Activates ShopRoom. Portals appear immediately since there are no enemies.
        /// </summary>
        private void ActivateShopRoom(PlayerController playerController)
        {
            if (runCompleted)
            {
                Debug.Log("RoomSequenceManager: Run already completed. Ignoring shop room activation request.", this);
                return;
            }

            if (shopRoomPrefab == null)
            {
                Debug.LogError("RoomSequenceManager: Cannot activate ShopRoom - prefab is null!", this);
                pendingRewardType = RoomRewardType.Enemy;
                ActivateNextRoom(playerController);
                return;
            }

            var targetPlayer = playerController != null ? playerController : EnsurePlayerReference();
            if (targetPlayer == null)
            {
                Debug.LogWarning("RoomSequenceManager: Could not locate PlayerController to move into ShopRoom.");
                return;
            }

            if (activeRoom != null)
            {
                activeRoom.SetActive(false);
            }

            activeRoom = shopRoomPrefab;
            activeRoom.SetActive(true);

            roomsClearedSinceShop = 0;

            Vector3 spawnPosition = ResolveSpawnPosition(activeRoom.transform, targetPlayer.transform.position);
            targetPlayer.transform.position = spawnPosition;

            AnalyticsManager.Instance?.LogMapEntryEvent(PlayerID.Get(), activeRoom.name);
            Debug.Log($"RoomSequenceManager: Activated ShopRoom. Player position: {spawnPosition}", this);

            GrantEntryInvincibility(targetPlayer);
            
            // Reset player room stats when entering shop room
            if (targetPlayer != null)
            {
                targetPlayer.ResetRoomStats();
            }
            
            // Pause global playtime timer when entering shop
            if (GlobalPlaytimeManager.Instance != null)
            {
                GlobalPlaytimeManager.Instance.PauseTimer();
            }
            
            SetupShopRoomExits(activeRoom);
        }
        
        /// <summary>
        /// Immediately activates portals in ShopRoom.
        /// </summary>
        private void SetupShopRoomExits(GameObject shopRoom)
        {
            if (shopRoom == null)
            {
                Debug.LogWarning("RoomSequenceManager: Cannot setup ShopRoom exits - shopRoom is null!", this);
                return;
            }
            
            var roomController = shopRoom.GetComponentInChildren<RoomController>(true);
            if (roomController != null)
            {
                var shopRoomController = shopRoom.GetComponent<ShopRoomController>();
                if (shopRoomController == null)
                {
                    shopRoomController = shopRoom.AddComponent<ShopRoomController>();
                }
                shopRoomController.Initialize(roomController);
                Debug.Log("RoomSequenceManager: ShopRoom exits setup complete.", this);
            }
            else
            {
                Debug.LogWarning("RoomSequenceManager: ShopRoom does not have RoomController component!", this);
            }
        }

        private void ActivateNextRoom(PlayerController playerController)
        {
            if (runCompleted)
            {
                Debug.Log("RoomSequenceManager: Run completed. No further rooms will be activated.", this);
                return;
            }

            GameObject nextRoom = GetNextRoomInSequence();
            if (nextRoom == null)
            {
                Debug.LogWarning("RoomSequenceManager: No rooms available to activate next.", this);
                return;
            }

            var targetPlayer = playerController != null ? playerController : EnsurePlayerReference();
            if (targetPlayer == null)
            {
                Debug.LogWarning("RoomSequenceManager: Could not locate PlayerController to move into the next room.");
                return;
            }

            if (activeRoom != null)
            {
                activeRoom.SetActive(false);
            }

            activeRoom = nextRoom;
            activeRoom.SetActive(true);

            var assignedReward = ConsumePendingRewardType();
            roomRewards[activeRoom] = assignedReward;

            AdvanceStageProgression();

            Debug.Log($"RoomSequenceManager: Room {activeRoom.name} configured as {assignedReward}.", this);

            Vector3 spawnPosition = ResolveSpawnPosition(activeRoom.transform, targetPlayer.transform.position);
            targetPlayer.transform.position = spawnPosition;

            AnalyticsManager.Instance?.LogMapEntryEvent(PlayerID.Get(), activeRoom.name);
            Debug.Log($"RoomSequenceManager: Activated room {activeRoom.name}.", this);

            GrantEntryInvincibility(targetPlayer);
            
            // Reset player room stats when entering new room
            if (targetPlayer != null)
            {
                targetPlayer.ResetRoomStats();
            }
            
            // Resume global playtime timer when entering a combat room
            if (GlobalPlaytimeManager.Instance != null)
            {
                GlobalPlaytimeManager.Instance.ResumeTimer();
            }
            
            bool offerShopDoor = ShouldOfferShopDoorForActiveRoom();
            AttachDoorController(activeRoom, offerShopDoor);
        }

        private void RefillRooms()
        {
            if (roomPool == null)
            {
                Debug.LogError("RoomSequenceManager: Cannot refill rooms - roomPool is null!", this);
                return;
            }

            Debug.Log("RoomSequenceManager: All rooms exhausted. Refilling room pool for infinite play...", this);
            var selectedRooms = roomPool.GetSelectedRooms();

            if (selectedRooms.Count == 0)
            {
                Debug.LogError("RoomSequenceManager: No rooms available to refill!", this);
                return;
            }

            EnqueueRooms(selectedRooms);
            Debug.Log($"RoomSequenceManager: Rooms refilled. Stage-ordered queue length = {orderedRooms.Count}.", this);
        }

        private GameObject GetNextRoomInSequence()
        {
            if (orderedRooms.Count == 0)
            {
                return null;
            }

            if (nextRoomIndex >= orderedRooms.Count)
            {
                RefillRooms();
            }

            if (orderedRooms.Count == 0 || nextRoomIndex >= orderedRooms.Count)
            {
                Debug.LogError("RoomSequenceManager: Unable to fetch next room even after refill.", this);
                return null;
            }

            var room = orderedRooms[nextRoomIndex];
            nextRoomIndex++;
            return room;
        }

        private RoomRewardType ConsumePendingRewardType()
        {
            var reward = pendingRewardType;
            pendingRewardType = RoomRewardType.Enemy;

            if (reward == RoomRewardType.Shop)
            {
                reward = RoomRewardType.Enemy;
            }

            return reward;
        }

        private Vector3 ResolveSpawnPosition(Transform roomRoot, Vector3 fallback)
        {
            if (roomRoot == null)
            {
                return fallback;
            }

            Transform spawn = FindSpawnTransform(roomRoot);
            return spawn != null ? spawn.position : roomRoot.position;
        }

        private Transform FindSpawnTransform(Transform root)
        {
            if (root == null)
            {
                return null;
            }

            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child == null)
                {
                    continue;
                }

                if (string.Equals(child.name, roomSpawnPointName, StringComparison.OrdinalIgnoreCase))
                {
                    return child;
                }
            }

            return null;
        }

        private PlayerController EnsurePlayerReference()
        {
            if (player != null)
            {
                return player;
            }

            player = FindFirstObjectByType<PlayerController>();
            return player;
        }

        private void GrantEntryInvincibility(PlayerController targetPlayer)
        {
            if (targetPlayer == null)
            {
                return;
            }

            if (entryInvincibilityDuration <= 0f)
            {
                return;
            }

            targetPlayer.ActivateInvincibility(entryInvincibilityDuration, entryInvincibilityBlink);
        }

        private void AttachDoorController(GameObject room, bool offerShopDoor)
        {
            if (room == null)
            {
                return;
            }

            var controller = room.GetComponentInChildren<RoomRewardController>(true);
            if (controller == null)
            {
                return;
            }

            if (!roomRewards.TryGetValue(room, out var rewardType))
            {
                rewardType = RoomRewardType.Enemy;
            }

            controller.Configure(this, rewardType, offerShopDoor);
        }

        public void ActivateRewardRoom(RoomRewardType rewardType, PlayerController playerController)
        {
            RequestRewardRoom(rewardType, playerController);
        }

        internal bool NotifyRoomCleared(bool offerShopDoor)
        {
            if (shopRoomInterval <= 0)
            {
                return false;
            }

            roomsClearedSinceShop++;

            if (!offerShopDoor || shopRoomPrefab == null)
            {
                Debug.Log($"RoomSequenceManager: Rooms cleared since shop = {roomsClearedSinceShop}/{shopRoomInterval}.", this);
                return false;
            }

            // This room satisfied the cadence; reset for next cycle and allow the controller to spawn the door.
            roomsClearedSinceShop = 0;
            Debug.Log("RoomSequenceManager: Shop door available this room.", this);
            return true;
        }

        private bool ShouldOfferShopDoorForActiveRoom()
        {
            if (shopRoomInterval <= 0 || shopRoomPrefab == null)
            {
                return false;
            }

            return (roomsClearedSinceShop + 1) >= shopRoomInterval;
        }

        private void ResetStageProgression()
        {
            totalRoomsEntered = 0;
            currentStage = 0;
            currentLevel = 0;
            roomsClearedSinceShop = 0;
            pendingRewardType = RoomRewardType.Enemy;
            runCompleted = false;
            RaiseStageProgressionEvent();
        }

        private void AdvanceStageProgression()
        {
            totalRoomsEntered++;

            int roomsPerStage = GetRoomsPerStage();
            currentStage = ((totalRoomsEntered - 1) / roomsPerStage) + 1;
            currentLevel = ((totalRoomsEntered - 1) % roomsPerStage) + 1;

            RaiseStageProgressionEvent();
            
            // Log stage progression for analytics
            if (AnalyticsManager.Instance != null)
            {
                AnalyticsManager.Instance.LogStageProgressEvent(currentStage, currentLevel, totalRoomsEntered);
            }
        }

        private void RaiseStageProgressionEvent()
        {
            OnStageProgressed?.Invoke(currentStage, currentLevel);
            Debug.Log($"RoomSequenceManager: Progress -> Stage {currentStage}, Level {currentLevel}", this);
        }

        private void RebuildQueuesAndPlacePlayer()
        {
            if (roomPool != null)
            {
                var selectedRooms = roomPool.GetSelectedRooms();
                Debug.Log($"RoomSequenceManager: Selected room count = {selectedRooms.Count}.", this);
                EnqueueRooms(selectedRooms);
                Debug.Log($"RoomSequenceManager: Stage-ordered queue length = {orderedRooms.Count}.", this);
            }
            else
            {
                EnqueueRooms(Array.Empty<GameObject>());
            }

            player = EnsurePlayerReference();

            if (player != null && startingRoomController != null)
            {
                player.transform.position = startingRoomController.GetSpawnPosition(player.transform.position);
                GrantEntryInvincibility(player);
            }
        }

        private void DetachStartingRoomDoor()
        {
            if (startingRoomController != null)
            {
                startingRoomController.DoorPressed -= HandleStartingRoomDoor;
            }
        }
        
        private int GetRoomsPerStage()
        {
            return Mathf.Max(1, shopRoomInterval);
        }

        public bool ShouldEndRunAfterCurrentRoom()
        {
            if (runCompleted)
            {
                return false;
            }

            if (finalStageIndex <= 0)
            {
                return false;
            }

            return currentStage == finalStageIndex && currentLevel >= GetRoomsPerStage();
        }

        public void HandleFinalRoomCleared()
        {
            if (runCompleted)
            {
                return;
            }

            if (!ShouldEndRunAfterCurrentRoom())
            {
                return;
            }

            runCompleted = true;
            DetachStartingRoomDoor();
            Debug.Log("RoomSequenceManager: Final stage cleared. Triggering leaderboard.", this);

            if (GlobalPlaytimeManager.Instance != null)
            {
                GlobalPlaytimeManager.Instance.PauseTimer();
            }

            if (gameOverManager == null)
            {
                gameOverManager = FindFirstObjectByType<GameOverManager>();
            }

            if (gameOverManager != null)
            {
                gameOverManager.GameOver();
            }
            else
            {
                Debug.LogWarning("RoomSequenceManager: Unable to locate GameOverManager to show leaderboard.", this);
            }
        }
    }
}
