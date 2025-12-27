using System;
using System.Collections.Generic;
using UnityEngine;
using Player;
using Rooms;

public class RoomController : MonoBehaviour
{
    [Header("Setup")]
    [SerializeField] private Transform enemiesParent;
    [SerializeField] private GameObject[] exitPrefabs;
    [SerializeField] private Transform[] exitSpawnPoints;
    [SerializeField] private PlayerController player;
    [SerializeField] private GameObject shopExitPrefab;
    [SerializeField] private Transform shopExitSpawnPoint;
    [SerializeField] private string shopExitSpawnPointName = "ShopDoorSpawnLocation";

    [Header("Rank System")]
    [SerializeField] private RoomRankSystem.RankThresholds rankThresholds;

    private bool exitSpawned;
    private bool shopExitSpawned;
    private bool roomCleared;
    private RoomTimer roomTimer;
    private RoomRankSystem.Rank currentRank = RoomRankSystem.Rank.C;
    private readonly List<GameObject> spawnedExits = new List<GameObject>();

    // Coin tracking to prevent portal spawn until all coins are collected
    private System.Collections.Generic.HashSet<CoinCollectableController> trackedCoins = new System.Collections.Generic.HashSet<CoinCollectableController>();
    private bool allEnemiesDefeated = false;
    private bool waitingForCoinCollection = false;

    public event System.Action<PlayerController> OnRoomCleared;
    public event System.Action<PlayerController, RoomRankSystem.Rank, float> OnRoomClearedWithRank;

    private void Awake()
    {
        CacheReferences();
        InitializeTimer();
        
        // Set default rank thresholds if not configured
        if (rankThresholds == null)
        {
            rankThresholds = new RoomRankSystem.RankThresholds();
        }
    }

    private void Update()
    {
        if (roomCleared)
        {
            return;
        }

        // Check if all enemies are defeated
        if (!allEnemiesDefeated && (enemiesParent == null || enemiesParent.childCount == 0))
        {
            allEnemiesDefeated = true;
            
            // Check if there are any coins to collect
            if (HasCoinsToCollect())
            {
                waitingForCoinCollection = true;
                Debug.Log("[RoomController] All enemies defeated. Waiting for all coins to be collected before spawning portals.");
            }
            else
            {
                // No coins to collect, proceed immediately
                HandleRoomCleared();
            }
        }
        
        // If waiting for coin collection, check if all coins are collected
        if (waitingForCoinCollection && !HasCoinsToCollect())
        {
            waitingForCoinCollection = false;
            Debug.Log("[RoomController] All coins collected. Spawning portals now.");
            HandleRoomCleared();
        }
    }

    private void OnEnable()
    {
        CleanupSpawnedExits();

        shopExitSpawned = false;
        exitSpawned = false;
        roomCleared = false;
        allEnemiesDefeated = false;
        waitingForCoinCollection = false;
        trackedCoins.Clear();
        SetRewardDoorLockState(false);
        
        // Start timer when room is activated
        if (roomTimer != null)
        {
            roomTimer.ResetTimer();
            roomTimer.StartTimer();
        }
    }

    private void OnDisable()
    {
        CleanupSpawnedExits();
    }

    /// <summary>
    /// Force spawn exit portals. Used for rooms without enemies like ShopRoom.
    /// </summary>
    public void ForceSpawnExit(bool respawnMissingIfAlreadySpawned = false)
    {
        if (!roomCleared)
        {
            HandleRoomCleared();
        }

        if (exitPrefabs == null || exitPrefabs.Length < 2)
        {
            Debug.LogWarning("RoomController: Exit prefabs not configured.", this);
            return;
        }

        if (exitSpawnPoints == null || exitSpawnPoints.Length < 2)
        {
            Debug.LogWarning("RoomController: Exit spawn points not configured.", this);
            return;
        }

        bool spawnedAny = false;

        if (!exitSpawned)
        {
            spawnedAny = SpawnExitPrefabs(onlyMissing: false);
            if (spawnedAny)
            {
                exitSpawned = true;
            }
        }
        else if (respawnMissingIfAlreadySpawned)
        {
            spawnedAny = SpawnExitPrefabs(onlyMissing: true);
        }
        else
        {
            return;
        }

        // Room-cleared signaling handled by HandleRoomCleared.
    }

    private void HandleRoomCleared()
    {
        if (roomCleared)
        {
            return;
        }

        roomCleared = true;

        float completionTime = 0f;

        if (roomTimer != null && roomTimer.IsActive)
        {
            roomTimer.StopTimer();
            completionTime = roomTimer.ElapsedTime;
        }

        // Pause global playtime timer when room is cleared (waiting for portal selection)
        if (Manager.GlobalPlaytimeManager.Instance != null)
        {
            Manager.GlobalPlaytimeManager.Instance.PauseTimer();
        }

        if (player != null)
        {
            currentRank = RoomRankSystem.CalculateRank(
                completionTime,
                player.hitCount,
                rankThresholds
            );

            Debug.Log($"[RoomController] Room cleared! Time: {completionTime:F2}s, Hits: {player.hitCount}, Rank: {currentRank}");

            if (OnRoomClearedWithRank != null)
            {
                Debug.Log($"[RoomController] Invoking OnRoomClearedWithRank event. Subscribers: {OnRoomClearedWithRank.GetInvocationList().Length}");
                OnRoomClearedWithRank.Invoke(player, currentRank, completionTime);
            }
            else
            {
                Debug.LogWarning("[RoomController] OnRoomClearedWithRank has no subscribers!");
            }
        }

        OnRoomCleared?.Invoke(player);
    }

    private bool SpawnExitPrefabs(bool onlyMissing)
    {
        bool spawnedAny = false;
        int total = Mathf.Min(exitPrefabs.Length, exitSpawnPoints.Length);

        for (int i = 0; i < total; i++)
        {
            GameObject prefab = exitPrefabs[i];
            Transform spawnPoint = exitSpawnPoints[i];

            if (prefab == null || spawnPoint == null)
            {
                continue;
            }

            if (!ShouldSpawnExitPrefabForPlayer(prefab))
            {
                continue;
            }

            if (onlyMissing && HasExitInstance(prefab, spawnPoint))
            {
                continue;
            }

            SpawnExitPrefab(prefab, spawnPoint);
            spawnedAny = true;
        }

        return spawnedAny;
    }

    private bool HasExitInstance(GameObject prefab, Transform spawnPoint)
    {
        if (prefab == null || spawnPoint == null)
        {
            return false;
        }

        Transform parent = spawnPoint.parent != null ? spawnPoint.parent : spawnPoint;
        foreach (Transform child in parent)
        {
            if (child == null)
            {
                continue;
            }

            if (string.Equals(child.name, prefab.name, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Spawns the optional shop exit when instructed by the sequence manager cadence.
    /// </summary>
    public void SpawnShopExit()
    {
        if (shopExitSpawned)
        {
            return;
        }

        if (shopExitPrefab == null || shopExitSpawnPoint == null)
        {
            Debug.LogWarning("RoomController: Shop exit prefab or spawn point not configured.", this);
            return;
        }

        SpawnExitPrefab(shopExitPrefab, shopExitSpawnPoint);
        shopExitSpawned = true;
    }

    private void CacheReferences()
    {
        if (player == null)
        {
            player = GetComponentInParent<PlayerController>() ?? FindFirstObjectByType<PlayerController>();
        }

        if (enemiesParent == null)
        {
            enemiesParent = transform.Find("Enemies");
        }

        if (shopExitSpawnPoint == null && !string.IsNullOrWhiteSpace(shopExitSpawnPointName))
        {
            var found = transform.Find(shopExitSpawnPointName);
            if (found != null)
            {
                shopExitSpawnPoint = found;
            }
        }
    }

    private void InitializeTimer()
    {
        roomTimer = GetComponent<RoomTimer>();
        if (roomTimer == null)
        {
            roomTimer = gameObject.AddComponent<RoomTimer>();
        }
    }

    /// <summary>
    /// Gets the current rank of the room completion.
    /// </summary>
    public RoomRankSystem.Rank GetCurrentRank()
    {
        return currentRank;
    }

    /// <summary>
    /// Gets the elapsed time for the current room.
    /// </summary>
    public float GetElapsedTime()
    {
        return roomTimer != null ? roomTimer.ElapsedTime : 0f;
    }

    private void SpawnExitPrefab(GameObject prefab, Transform socket)
    {
        if (prefab == null || socket == null)
        {
            Debug.LogWarning("RoomController: Missing prefab or spawn point for exit.", this);
            return;
        }

        var instance = Instantiate(prefab, socket.position, socket.rotation, socket.parent);
        instance.name = prefab.name; // keep hierarchy tidy
        spawnedExits.Add(instance);
    }

    public void SetRewardDoorLockState(bool locked)
    {
        var doorTriggers = GetComponentsInChildren<RewardDoorTrigger>(true);
        foreach (var trigger in doorTriggers)
        {
            if (trigger != null)
            {
                trigger.SetLocked(locked);
            }
        }
    }

    private bool ShouldSpawnExitPrefabForPlayer(GameObject prefab)
    {
        if (prefab == null)
        {
            return true;
        }

        var rewardDoor = prefab.GetComponent<RewardDoorTrigger>();

        if (rewardDoor == null)
        {
            rewardDoor = prefab.GetComponentInChildren<RewardDoorTrigger>(true);
        }
        if (rewardDoor == null)
        {
            return true;
        }

        if (rewardDoor.RewardType != RoomSequenceManager.RoomRewardType.HealthReward)
        {
            return true;
        }

        if (player == null)
        {
            player = GetComponentInParent<PlayerController>() ?? FindFirstObjectByType<PlayerController>();
        }

        if (player == null)
        {
            return true;
        }

        bool isMissingHealth = player.health < player.maxHealth;
        if (!isMissingHealth)
        {
            Debug.Log("[RoomController] Player at full health, skipping health reward door spawn.");
        }

        return isMissingHealth;
    }

    /// <summary>
    /// Registers a coin that was dropped in this room. The room will wait for all coins to be collected before spawning portals.
    /// </summary>
    public void RegisterCoin(CoinCollectableController coin)
    {
        if (coin == null)
        {
            return;
        }

        trackedCoins.Add(coin);
        Debug.Log($"[RoomController] Coin registered. Total tracked coins: {trackedCoins.Count}");
    }

    /// <summary>
    /// Unregisters a coin when it's collected. Called by CoinCollectableController.
    /// </summary>
    public void UnregisterCoin(CoinCollectableController coin)
    {
        if (coin == null)
        {
            return;
        }

        trackedCoins.Remove(coin);
        Debug.Log($"[RoomController] Coin collected. Remaining coins: {trackedCoins.Count}");
    }

    /// <summary>
    /// Checks if there are any coins left to collect in this room.
    /// </summary>
    private bool HasCoinsToCollect()
    {
        // Remove any null references (destroyed coins)
        trackedCoins.RemoveWhere(coin => coin == null);
        return trackedCoins.Count > 0;
    }

    private void CleanupSpawnedExits()
    {
        // Destroy instances we explicitly spawned
        for (int i = spawnedExits.Count - 1; i >= 0; i--)
        {
            var exitInstance = spawnedExits[i];
            if (exitInstance != null)
            {
                DestroyRuntimeSafe(exitInstance);
            }

            spawnedExits.RemoveAt(i);
        }

        // Also clear any lingering door prefabs that may have remained from previous activations
        CleanupSpawnPointChildren(exitSpawnPoints);
        CleanupSpawnPointChildren(shopExitSpawnPoint != null ? new[] { shopExitSpawnPoint } : Array.Empty<Transform>());
    }

    private void CleanupSpawnPointChildren(IReadOnlyList<Transform> spawnPoints)
    {
        if (spawnPoints == null)
        {
            return;
        }

        List<GameObject> stagedForRemoval = new List<GameObject>();

        foreach (var spawnPoint in spawnPoints)
        {
            if (spawnPoint == null)
            {
                continue;
            }

            Transform parent = spawnPoint.parent != null ? spawnPoint.parent : spawnPoint;
            stagedForRemoval.Clear();

            foreach (Transform child in parent)
            {
                if (child == null)
                {
                    continue;
                }

                bool matchesExitPrefab = MatchesTrackedExitPrefab(child.name);
                bool hasDoorTrigger = child.GetComponent<RewardDoorTrigger>() != null;

                if (matchesExitPrefab || hasDoorTrigger)
                {
                    stagedForRemoval.Add(child.gameObject);
                }
            }

            foreach (var target in stagedForRemoval)
            {
                DestroyRuntimeSafe(target);
            }
        }
    }

    private bool MatchesTrackedExitPrefab(string candidateName)
    {
        if (string.IsNullOrEmpty(candidateName))
        {
            return false;
        }

        if (exitPrefabs != null)
        {
            foreach (var exit in exitPrefabs)
            {
                if (exit != null && string.Equals(exit.name, candidateName, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        if (shopExitPrefab != null && string.Equals(shopExitPrefab.name, candidateName, StringComparison.Ordinal))
        {
            return true;
        }

        return false;
    }

    private void DestroyRuntimeSafe(GameObject target)
    {
        if (target == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(target);
        }
        else
        {
            DestroyImmediate(target);
        }
    }
}
