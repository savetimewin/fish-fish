using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Player;
using UnityEngine.SceneManagement;
using UI;

namespace Tutorial
{
    public class TutorialController : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private TutorialUI ui;
        [SerializeField] private MapNameDisplayUI mapNameDisplayUI;

        [Header("Tutorial Environment")]
        [SerializeField] private GameObject tutorialEnvironment; // Parent object for all tutorial rooms
        [SerializeField] private bool skipTutorial = false; // Check this to skip tutorial
        [Header("Room 1 - Movement")]
        [SerializeField] private GameObject room1;
        [SerializeField] private DoorButton room1ExitButton;
        [SerializeField] private GameObject room1PlayerSpawn;

        [Header("Room 2 - Fishing")]
        [SerializeField] private GameObject fishingRoom;
        [SerializeField] private GameObject fishingRoomExitDoorGo; // GameObject to activate after fish caught
        [SerializeField]private DoorButton fishingRoomExitDoorButton;
        [SerializeField] private GameObject tutorialFish;
        [SerializeField] private GameObject goldfishPrefab; // Prefab reference for respawning
        [SerializeField] private GameObject fishingRoomPlayerSpawn;

        [Header("Room 3 - Trap Room")]
        [SerializeField] private GameObject trapRoom;
        //[SerializeField] private GameObject trapRoomExitDoorGo; 
        [SerializeField] private DoorButton trapRoomExitDoorButton;
        [SerializeField] private GameObject trapRoomPlayerSpawn;

        [Header("Room 3 - Hunting Room")]
        [SerializeField] private GameObject huntingRoom;
        [SerializeField] private GameObject huntingRoomExitDoorGo;
        [SerializeField] private DoorButton huntingRoomExitDoorButton;
        [SerializeField] private GameObject targetFish1;
        [SerializeField] private GameObject targetFish2;
        [SerializeField] private GameObject targetFish3;
        [SerializeField] private GameObject huntingRoomPlayerSpawn;

        [Header("Room 3 - Shop Room")]
        [SerializeField] private GameObject shopRoom;
        [SerializeField] private DoorButton shopRoomExitDoorButton;
        [SerializeField] private GameObject shopRoomPlayerSpawn;

        [Header("Room 3 - Practice Room")]
        [SerializeField] private GameObject practiceRoom;
        [SerializeField] private GameObject practiceRoomExitDoorGo;
        [SerializeField] private GameObject practiceRoomExitDoorGoSecondary;
        [SerializeField] private DoorButton practiceRoomExitDoorButton;
        [SerializeField] private DoorButton practiceRoomExitDoorButtonSecondary;
        [SerializeField] private GameObject dummyFish1;
        [SerializeField] private GameObject dummyFish2;
        [SerializeField] private GameObject dummyFish3;
        [SerializeField] private GameObject practiceRoomRoomPlayerSpawn;

        [Header("Post-Tutorial")]
        // [SerializeField] private GameObject startingRoomObject;
        // [SerializeField] private GameObject startingRoomSpawnPosition;
        [SerializeField] private bool useSpawnPosition = true;

        private bool isFishCaught = false;
        private bool tutorialEnded = false;
        private bool wasCaughtWithValidCharge = false;
        private Vector3 originalFishPosition;
        private Quaternion originalFishRotation;
        private Transform originalFishParent;
        private GameObject cachedGoldfishPrefab; // Cache the prefab for respawning
        private bool isRespawning = false; // Flag to prevent multiple respawns
        private bool checkingFishCaught = false; // Flag to prevent multiple check coroutines
        private int currentRoom = 1; // Track current room number
        public Vector3 currentSpawnPos;
        
        /// <summary>
        /// Gets the current tutorial room number (1-6)
        /// </summary>
        public int CurrentRoom => currentRoom;

        // Hunting room tracking
        private bool huntingRoomExitActivated = false;

        // Practice room tracking
        private bool practiceRoomExitActivated = false;

        private void Start()
        {

            // Room 1: Exit only
            if (room1ExitButton)
            {
                if (skipTutorial) room1ExitButton.OnPushedBtn += () => OnRoomExitPushed(2);
                else room1ExitButton.OnPushedBtn += () => OnRoomExitPushed(2);
            }

            if (fishingRoomExitDoorButton)
            {
                fishingRoomExitDoorButton.OnPushedBtn += () => OnRoomExitPushed(3);
            }

            if (trapRoomExitDoorButton)
            {
                trapRoomExitDoorButton.OnPushedBtn += () => OnRoomExitPushed(4);
            }

            //if (huntingRoomExitDoorButton)
            //{
            //    huntingRoomExitDoorButton.OnPushedBtn += OnTutorialExitPushed;
            //}

            if (huntingRoomExitDoorButton)
            {
                huntingRoomExitDoorButton.OnPushedBtn += () => OnRoomExitPushed(5);
            }

            if (shopRoomExitDoorButton)
            {
                shopRoomExitDoorButton.OnPushedBtn += () => OnRoomExitPushed(6);
            }

            if (practiceRoomExitDoorButton)
            {
                practiceRoomExitDoorButton.OnPushedBtn += OnTutorialExitPushed;
            }
            if (practiceRoomExitDoorButtonSecondary)
            {
                practiceRoomExitDoorButtonSecondary.OnPushedBtn += OnTutorialExitPushed;
            }

            // Room 3: Back + Exit (exit locked until fish caught)

            // Start with Room 1 active
            SetActiveRoom(1);
            MovePlayerToRoom(1);
            ShowMapNameForRoom(1); // Show map name for initial room
            AnalyticsManager.Instance.LogMapEntryEvent(PlayerID.Get(), "tutorial_room");
            
            // Reset shop visit count for tutorial
            Shop.ShopContent.ResetShopVisits();

            // Room 3 exit door starts locked
            if (fishingRoomExitDoorGo) fishingRoomExitDoorGo.SetActive(false);
            if (huntingRoomExitDoorGo) huntingRoomExitDoorGo.SetActive(false);
            if(practiceRoomExitDoorGo) practiceRoomExitDoorGo.SetActive(false);
            if(practiceRoomExitDoorGoSecondary) practiceRoomExitDoorGoSecondary.SetActive(false);
        }

        private void OnDestroy()
        {
            if (room1ExitButton)
            {
                if(skipTutorial) room1ExitButton.OnPushedBtn -= OnTutorialExitPushed;
                else room1ExitButton.OnPushedBtn -= () => OnRoomExitPushed(2);
            }
            if(fishingRoomExitDoorButton) fishingRoomExitDoorButton.OnPushedBtn -= () => OnRoomExitPushed(3);
            if(trapRoomExitDoorButton) trapRoomExitDoorButton.OnPushedBtn -= () => OnRoomExitPushed(4);
            if(huntingRoomExitDoorButton) huntingRoomExitDoorButton.OnPushedBtn -= () => OnRoomExitPushed(5);
            if (shopRoomExitDoorButton) shopRoomExitDoorButton.OnPushedBtn -= () => OnRoomExitPushed(6);
            if (practiceRoomExitDoorButton) practiceRoomExitDoorButton.OnPushedBtn -= OnTutorialExitPushed;
            if (practiceRoomExitDoorButtonSecondary) practiceRoomExitDoorButtonSecondary.OnPushedBtn -= OnTutorialExitPushed;
        }

        private void Update()
        {
            // Check fish logic based on current room
            if (currentRoom == 2)
            {
                CheckFishingRoomProgress();
            }
            else if (currentRoom == 4)
            {
                CheckHuntingRoomProgress();
            }
            else if (currentRoom == 6)
            {
                CheckPracticeRoomProgress();
            }
        }

        private void CheckFishingRoomProgress()
        {
            // Check if fish is caught in Fishing Room
            if (!isFishCaught && !isRespawning)
            {
                // Check if fish still exists
                if (tutorialFish != null)
                {
                    // Check if fish was caught with valid charge (check while fish still exists)
                    if (tutorialFish.activeInHierarchy)
                    {
                        var goldfishController = tutorialFish.GetComponent<Enemies.GoldfishController>();
                        if (goldfishController != null)
                        {
                            // Store that we've confirmed valid charge
                            wasCaughtWithValidCharge = true;
                        }
                    }
                    // Fish still exists but is inactive/destroyed
                    else if (!tutorialFish.activeInHierarchy && !checkingFishCaught)
                    {
                        // Wait a frame to ensure fish is fully destroyed, then check
                        StartCoroutine(CheckFishCaughtAfterDelay());
                        // Unlock exit door
                        if (fishingRoomExitDoorGo)
                        {
                            fishingRoomExitDoorGo.SetActive(true);
                            Debug.Log("[Tutorial] Fishing room exit door activated!");
                        }
                    }
                }
                // Fish reference is null (destroyed)
                else if (tutorialFish == null && !checkingFishCaught)
                {
                    // Wait a frame to ensure fish is fully destroyed, then check
                    StartCoroutine(CheckFishCaughtAfterDelay());
                    // Unlock exit door
                    if (fishingRoomExitDoorGo)
                    {
                        fishingRoomExitDoorGo.SetActive(true);
                        Debug.Log("[Tutorial] Fishing room exit door activated!");
                    }
                }
            }
            
        }

        private void CheckHuntingRoomProgress()
        {
            // Skip if exit already activated
            if (huntingRoomExitActivated) return;

            // Check if all target fish are defeated
            var allFishDefeated = !(targetFish1 && targetFish1.activeInHierarchy);

            if (targetFish2 && targetFish2.activeInHierarchy) allFishDefeated = false;
            if (targetFish3 && targetFish3.activeInHierarchy) allFishDefeated = false;

            if (allFishDefeated)
            {
                ActivateHuntingRoomExit();
            }
        }

        private void CheckPracticeRoomProgress()
        {
            // Skip if exit already activated
            if (practiceRoomExitActivated) return;

            // Check if all dummy fish are defeated
            bool allFishDefeated = !(dummyFish1 && dummyFish1.activeInHierarchy);

            if (dummyFish2 && dummyFish2.activeInHierarchy) allFishDefeated = false;
            if (dummyFish3 && dummyFish3.activeInHierarchy) allFishDefeated = false;

            if (allFishDefeated)
            {
                ActivatePracticeRoomExit();
            }
        }

        private IEnumerator CheckFishCaughtAfterDelay()
        {
            if (checkingFishCaught) yield break;
            checkingFishCaught = true;
            
            // Wait a frame to ensure the fish is fully destroyed
            yield return null;
            
            if (wasCaughtWithValidCharge)
            {
                // Fish was caught with valid charge
                OnFishCaught();
            }
            else
            {
                // Fish was caught without valid charge - respawn it
                RespawnTutorialFish();
            }
            
            checkingFishCaught = false;
        }

        private void SetActiveRoom(int roomNumber)
        {
            currentRoom = roomNumber; // Update current room tracker
            
            if (room1) room1.SetActive(roomNumber == 1);

            if (fishingRoom)
            {
                fishingRoom.SetActive(roomNumber == 2);
            }

            if (trapRoom) trapRoom.SetActive(roomNumber == 3);

            if (huntingRoom) huntingRoom.SetActive(roomNumber == 4);

            if (shopRoom) shopRoom.SetActive(roomNumber == 5);

            if (practiceRoom) practiceRoom.SetActive(roomNumber == 6);

            //if (ui)
            //{
            //    ui.gameObject.SetActive(roomNumber == 2);

            //    // When Room 3 is activated, change label to "HOLD" and show image
            //    if (roomNumber == 2)
            //    {
            //        ui.SetLabelToHold();
            //        ui.SetTutorialTextVisible(false);
            //        ui.SetTutorialImageVisible(true);
            //    }
            //}

            Debug.Log($"[Tutorial] Room {roomNumber} activated");
        }

        private void MovePlayerToRoom(int roomNumber)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                Debug.LogWarning("Player not found!");
                return;
            }

            Vector3 spawnPos = Vector3.zero;
            switch (roomNumber)
            {
                case 1:
                    spawnPos = room1PlayerSpawn.transform.position;
                    break;
                case 2:
                    spawnPos = fishingRoomPlayerSpawn.transform.position;
                    break;
                case 3:
                    spawnPos = trapRoomPlayerSpawn.transform.position;
                    break;
                case 4:
                    spawnPos = huntingRoomPlayerSpawn.transform.position;
                    break;
                case 5:
                    spawnPos = shopRoomPlayerSpawn.transform.position;
                    break;
                case 6:
                    spawnPos = practiceRoomRoomPlayerSpawn.transform.position;
                    break;
                case 7:
                    SceneManager.LoadScene("test");
                    break;
            }

            player.transform.position = spawnPos;
            currentSpawnPos = spawnPos;
            ui.UpdateTutorialIdx(roomNumber);
            Debug.Log($"[Tutorial] Player moved to Room {roomNumber} at {spawnPos}");
        }

        private void OnRoomExitPushed(int num)
        {
            SetActiveRoom(num);
            MovePlayerToRoom(num);
            ShowMapNameForRoom(num); // Show map name when entering new room

            if (num == 2) {
                SpawnTutorialFish();
            }

            if (num == 4)
            {
                SpawnTargetFish();
            }

            if (num == 6)
            {
                SpawnPracticeFish();
            }

        }

        private void SpawnTutorialFish()
        {
            // Reset all fish-related flags when entering room 3
            isFishCaught = false;
            wasCaughtWithValidCharge = false;
            isRespawning = false;
            checkingFishCaught = false;

            // Store original fish position/state for respawning (only if fish exists and room3 is active)
            if (tutorialFish != null && fishingRoom != null && fishingRoom.activeInHierarchy)
            {
                originalFishPosition = tutorialFish.transform.position;
                originalFishRotation = tutorialFish.transform.rotation;
                // Use room3 as parent to ensure fish stays in room3
                originalFishParent = fishingRoom.transform;
                tutorialFish.SetActive(true); // Ensure fish is active when entering room 3

                // Make sure fish is a child of room3
                if (tutorialFish.transform.parent != fishingRoom.transform)
                {
                    tutorialFish.transform.SetParent(fishingRoom.transform, true);
                }

                // Ensure the tutorial fish can move and doesn't damage the player
                var goldfishController = tutorialFish.GetComponent<Enemies.GoldfishController>();
                if (goldfishController != null)
                {
                    // Set moveSpeed to normal value (1f) to allow fish to move
                    goldfishController.moveSpeed = 0f;
                    // Disable damage for tutorial fish
                }

                // Cache the prefab reference if not already assigned
                if (cachedGoldfishPrefab == null)
                {
                    // Try to get prefab from PrefabInstance connection
#if UNITY_EDITOR
                    if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(tutorialFish))
                    {
                        cachedGoldfishPrefab = UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(tutorialFish);
                    }
#endif

                    // If still null, use the assigned prefab or try to find it
                    if (cachedGoldfishPrefab == null)
                    {
                        cachedGoldfishPrefab = goldfishPrefab;
                    }
                }
            }

            // Ensure exit door is locked when entering room 3
            //if (fishingRoomExitDoorGo) fishingRoomExitDoorGo.SetActive(false);

        }

        private void SpawnTargetFish()
        {
            // Ensure we are in the hunting room
            if (currentRoom != 4) return;

            // Reset hunting room exit activation flag
            huntingRoomExitActivated = false;

            // List of target fish to spawn
            GameObject[] targetFishPrefabs = { targetFish1, targetFish2, targetFish3 };

            // Parent object for the hunting room
            Transform spawnParent = huntingRoom != null ? huntingRoom.transform : null;

            // Iterate through each target fish prefab and spawn them
            foreach (var fishPrefab in targetFishPrefabs)
            {
                if (fishPrefab == null)
                {
                    Debug.LogWarning("[Tutorial] One of the target fish prefabs is not assigned!");
                    continue;
                }

                // Instantiate the fish in the hunting room
                //GameObject spawnedFish = Instantiate(fishPrefab, spawnParent);
                fishPrefab.SetActive(true);
            }

            Debug.Log("[Tutorial] Target fish spawned in the hunting room.");
        }

        private void SpawnPracticeFish()
        {
            // Ensure we are in the practice room
            if (currentRoom != 6) return;

            // Reset practice room exit activation flag
            practiceRoomExitActivated = false;

            // List of target fish to spawn
            GameObject[] targetFishPrefabs = { dummyFish1, dummyFish2, dummyFish3 };

            // Parent object for the practice room
            Transform spawnParent = practiceRoom != null ? practiceRoom.transform : null;

            // Iterate through each dummy fish prefab and spawn them
            foreach (var fishPrefab in targetFishPrefabs)
            {
                if (fishPrefab == null)
                {
                    Debug.LogWarning("[Tutorial] One of the practice fish prefabs is not assigned!");
                    continue;
                }

                // Activate the fish in the practice room
                fishPrefab.SetActive(true);
            }

            Debug.Log("[Tutorial] Practice fish spawned in the practice room.");
        }

        // Fishing Room fish caught
        private void OnFishCaught()
        {
            isFishCaught = true;

        }

        // Hunting Room all fish defeated
        private void ActivateHuntingRoomExit()
        {
            huntingRoomExitActivated = true;

            if (huntingRoomExitDoorGo)
            {
                huntingRoomExitDoorGo.SetActive(true);
                Debug.Log("[Tutorial] Hunting room exit door activated!");
            }

            Debug.Log("[Tutorial] All target fish defeated! Exit door unlocked");
        }

        // Practice Room all fish defeated
        private void ActivatePracticeRoomExit()
        {
            practiceRoomExitActivated = true;

            if (practiceRoomExitDoorGo)
            {
                practiceRoomExitDoorGo.SetActive(true);
                Debug.Log("[Tutorial] Practice room exit door activated!");
            }
            if (practiceRoomExitDoorGoSecondary)
            {
                practiceRoomExitDoorGoSecondary.SetActive(true);
                Debug.Log("[Tutorial] Secondary practice room exit door activated!");
            }

            Debug.Log("[Tutorial] All practice fish defeated! Exit door unlocked");
        }

        // Room 3 -> End tutorial
        private void OnTutorialExitPushed()
        {
            if (tutorialEnded) return;
            EndTutorial();
        }

        private void EndTutorial()
        {
            if (tutorialEnded) return;
            tutorialEnded = true;

            //ui.UpdateTutorialIdx(); // "Start!"
            
            //ui.UpdateTutorialIdx(); // Hide UI

            // Disable entire tutorial environment
            if (tutorialEnvironment)
            {
                tutorialEnvironment.SetActive(false);
                AnalyticsManager.Instance.LogMapExitEvent(PlayerID.Get(), "tutorial_room");
                Debug.Log("[Tutorial] Tutorial environment disabled");
            }
            else
            {
                // Fallback: disable rooms individually
                if (room1) room1.SetActive(false);
                //if (room2) room2.SetActive(false);
                if (fishingRoom) fishingRoom.SetActive(false);
                if (trapRoom) trapRoom.SetActive(false);
                if (huntingRoom) huntingRoom.SetActive(false);
            }


            MovePlayerToRoom(7);
        }

        private void RespawnTutorialFish()
        {
            // Only respawn if we're in room 3 and fish hasn't been properly caught yet
            if (currentRoom != 3 || isFishCaught || isRespawning) return;
            
            isRespawning = true;

            // Destroy the old fish reference if it still exists
            if (tutorialFish != null)
            {
                Destroy(tutorialFish);
                tutorialFish = null;
            }

            // Use cached prefab, assigned prefab, or try to find it
            GameObject prefabToUse = cachedGoldfishPrefab != null ? cachedGoldfishPrefab : goldfishPrefab;
            
            if (prefabToUse == null)
            {
                Debug.LogError("[Tutorial] Cannot respawn fish - goldfishPrefab is not assigned in TutorialController and could not be found! Please assign the Goldfish prefab in the inspector.");
                isRespawning = false;
                return;
            }

            // Ensure we spawn in room3's hierarchy, not the original parent (which might be in wrong room)
            Transform spawnParent = fishingRoom != null ? fishingRoom.transform : originalFishParent;

            // Instantiate new fish at original position within room3
            tutorialFish = Instantiate(prefabToUse, originalFishPosition, originalFishRotation, spawnParent);
            
            // Ensure the fish is initialized with the same settings as the tutorial fish
            var goldfishController = tutorialFish.GetComponent<Enemies.GoldfishController>();
            if (goldfishController != null)
            {
                // New instance will have WasCaughtWithValidCharge = false by default
                // Set moveSpeed to normal value (1f) to allow fish to move
                goldfishController.moveSpeed = 1f;
                // Disable damage for tutorial fish
                //goldfishController.disableDamage = true;
            }

            // Reset the charge flag
            wasCaughtWithValidCharge = false;
            isRespawning = false;

            Debug.Log("[Tutorial] Fish respawned. Please catch it using the charging mechanic (hold left click to charge your cast)!");
        }
        
        /// <summary>
        /// 방 번호에 따라 맵 이름을 표시합니다
        /// </summary>
        private void ShowMapNameForRoom(int roomNumber)
        {
            if (mapNameDisplayUI == null)
            {
                Debug.LogWarning("[Tutorial] MapNameDisplayUI is not assigned!");
                return;
            }
            
            string mapName = GetMapNameForRoom(roomNumber);
            if (!string.IsNullOrEmpty(mapName))
            {
                mapNameDisplayUI.ShowMapName(mapName);
            }
        }
        
        /// <summary>
        /// 방 번호에 해당하는 맵 이름을 반환합니다
        /// </summary>
        private string GetMapNameForRoom(int roomNumber)
        {
            switch (roomNumber)
            {
                case 1:
                    return "이동 튜토리얼";
                case 2:
                    return "낚시 튜토리얼";
                case 3:
                    return "함정 방";
                case 4:
                    return "사냥 방";
                case 5:
                    return "상점";
                case 6:
                    return "연습 방";
                default:
                    return "";
            }
        }
    }
}
