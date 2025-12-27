using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Rooms
{
    /// <summary>
    /// Maintains a pool of handcrafted room prefabs placed under this object and provides random selections.
    /// </summary>
    public class RoomPoolManager : MonoBehaviour
    {
        [Tooltip("Rooms available for selection. Leave empty to auto-populate with detected room prefabs.")]
        [SerializeField] private List<GameObject> roomPrefabs = new List<GameObject>();

        [Header("Stage Selection")]
        [Tooltip("Number of level subsets to pick per stage. Set to 3 to build a 9-room traversal across three stages.")]
        [SerializeField] private int levelsPerStage = 3;

        private readonly List<GameObject> selectedRooms = new();
        private readonly List<string> selectionTrace = new();
        private readonly List<Transform> stageGroupBuffer = new();
        private readonly List<Transform> levelGroupBuffer = new();
        private readonly List<GameObject> levelRoomBuffer = new();

        private void Awake()
        {
            if (roomPrefabs.Count == 0)
            {
                roomPrefabs.AddRange(GetChildRooms());
            }

            // Hide all rooms at startup.
            foreach (var room in roomPrefabs)
            {
                if (room != null)
                {
                    room.SetActive(false);
                }
            }

            SelectRooms();
        }

        private IEnumerable<GameObject> GetChildRooms()
        {
            var controllers = GetComponentsInChildren<RoomController>(true);
            HashSet<GameObject> uniqueRooms = new HashSet<GameObject>();

            foreach (var controller in controllers)
            {
                if (controller == null)
                {
                    continue;
                }

                var room = controller.gameObject;
                if (room == null)
                {
                    continue;
                }

                if (uniqueRooms.Add(room))
                {
                    yield return room;
                }
            }
        }

        private void SelectRooms()
        {
            selectedRooms.Clear();
            selectionTrace.Clear();

            if (TrySelectRoomsFromStageHierarchy())
            {
                Debug.Log($"RoomPoolManager: Selected {selectedRooms.Count} stage-ordered rooms.", this);
                if (selectionTrace.Count > 0)
                {
                    Debug.Log($"RoomPoolManager: Selection trace -> {string.Join(" | ", selectionTrace)}", this);
                }
                return;
            }

            if (TrySelectRoomsFromNameMetadata())
            {
                Debug.Log($"RoomPoolManager: Selected {selectedRooms.Count} rooms using name metadata ordering.", this);
                if (selectionTrace.Count > 0)
                {
                    Debug.Log($"RoomPoolManager: Selection trace -> {string.Join(" | ", selectionTrace)}", this);
                }
                return;
            }

            BuildFallbackSelection();

            if (selectionTrace.Count > 0)
            {
                Debug.Log($"RoomPoolManager: Selection trace (fallback) -> {string.Join(" | ", selectionTrace)}", this);
            }
        }

        public IReadOnlyList<GameObject> GetAllRooms() => roomPrefabs;

        public IReadOnlyList<GameObject> GetSelectedRooms() => selectedRooms;

        /// <summary>
        /// Finds and returns the ShopRoom prefab.
        /// </summary>
        public GameObject GetShopRoom()
        {
            Debug.Log($"RoomPoolManager: Searching for ShopRoom in {roomPrefabs.Count} room prefabs...");
            
            foreach (var room in roomPrefabs)
            {
                if (room != null)
                {
                    Debug.Log($"RoomPoolManager: Checking room: {room.name}");
                    if (IsShopRoom(room))
                    {
                        Debug.Log($"RoomPoolManager: ShopRoom found in roomPrefabs: {room.name}");
                        return room;
                    }
                }
            }

            Debug.Log($"RoomPoolManager: ShopRoom not found in roomPrefabs. Checking {transform.childCount} child transforms...");
            foreach (Transform child in transform)
            {
                if (child != null)
                {
                    Debug.Log($"RoomPoolManager: Checking child: {child.name}");
                    if (IsShopRoom(child.gameObject))
                    {
                        Debug.Log($"RoomPoolManager: ShopRoom found in children: {child.name}");
                        return child.gameObject;
                    }
                }
            }

            Debug.LogWarning("RoomPoolManager: ShopRoom not found anywhere!");
            return null;
        }

        private bool TrySelectRoomsFromStageHierarchy()
        {
            var stageGroups = GetStageGroups();
            if (stageGroups.Count == 0)
            {
                return false;
            }

            foreach (var stage in stageGroups)
            {
                int levelSelections = 0;

                var levelGroups = GetLevelGroups(stage);
                foreach (var level in levelGroups)
                {
                    if (levelsPerStage > 0 && levelSelections >= levelsPerStage)
                    {
                        break;
                    }

                    GameObject chosenRoom = PickRandomRoomFromLevel(level);
                    if (chosenRoom == null)
                    {
                        continue;
                    }

                    chosenRoom.SetActive(false);
                    selectedRooms.Add(chosenRoom);
                    selectionTrace.Add($"{BuildRelativePath(level)} => {chosenRoom.name}");
                    levelSelections++;
                }

                if (levelsPerStage > 0 && levelSelections < levelsPerStage)
                {
                    Debug.LogWarning($"RoomPoolManager: Stage {stage.name} only provided {levelSelections}/{levelsPerStage} level selections.", this);
                }
            }

            if (selectedRooms.Count == 0)
            {
                Debug.LogWarning("RoomPoolManager: Stage hierarchy detected but no playable rooms were selected.", this);
                return false;
            }

            return true;
        }

        private bool TrySelectRoomsFromNameMetadata()
        {
            Dictionary<int, Dictionary<int, List<GameObject>>> stageLevelMap = new();
            bool anyMatch = false;

            foreach (var room in roomPrefabs)
            {
                if (room == null || IsShopRoom(room))
                {
                    continue;
                }

                if (!TryParseStageLevel(room.name, out int stage, out int level))
                {
                    continue;
                }

                anyMatch = true;
                if (!stageLevelMap.TryGetValue(stage, out var levelMap))
                {
                    levelMap = new Dictionary<int, List<GameObject>>();
                    stageLevelMap[stage] = levelMap;
                }

                if (!levelMap.TryGetValue(level, out var rooms))
                {
                    rooms = new List<GameObject>();
                    levelMap[level] = rooms;
                }

                rooms.Add(room);
            }

            if (!anyMatch)
            {
                return false;
            }

            var stageKeys = new List<int>(stageLevelMap.Keys);
            stageKeys.Sort();

            foreach (int stage in stageKeys)
            {
                if (!stageLevelMap.TryGetValue(stage, out var levelMap))
                {
                    continue;
                }

                for (int level = 1; level <= Mathf.Max(1, levelsPerStage); level++)
                {
                    if (!levelMap.TryGetValue(level, out var rooms) || rooms.Count == 0)
                    {
                        Debug.LogWarning($"RoomPoolManager: Stage {stage} has no playable rooms tagged for Level {level} in their names. Expected names like 'S{stage} L{level} - RoomName'.", this);
                        continue;
                    }

                    int pick = Random.Range(0, rooms.Count);
                    var chosen = rooms[pick];
                    rooms.RemoveAt(pick);
                    if (chosen == null)
                    {
                        continue;
                    }

                    chosen.SetActive(false);
                    selectedRooms.Add(chosen);
                    selectionTrace.Add($"S{stage}L{level} => {chosen.name}");
                }
            }

            return selectedRooms.Count > 0;
        }

        private bool TryParseStageLevel(string roomName, out int stage, out int level)
        {
            stage = 0;
            level = 0;

            if (string.IsNullOrWhiteSpace(roomName))
            {
                return false;
            }

            var match = Regex.Match(roomName, @"S(?<stage>\d+)\s*L(?<level>\d+)", RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                return false;
            }

            if (!int.TryParse(match.Groups["stage"].Value, out stage))
            {
                return false;
            }

            if (!int.TryParse(match.Groups["level"].Value, out level))
            {
                stage = 0;
                return false;
            }

            return stage > 0 && level > 0;
        }

        private int CompareStageTransforms(Transform a, Transform b)
        {
            int indexA = GetStageIndex(a);
            int indexB = GetStageIndex(b);

            int comparison = indexA.CompareTo(indexB);
            if (comparison != 0)
            {
                return comparison;
            }

            string nameA = a != null ? a.name : string.Empty;
            string nameB = b != null ? b.name : string.Empty;
            return string.Compare(nameA, nameB, System.StringComparison.Ordinal);
        }

        private int CompareLevelTransforms(Transform a, Transform b)
        {
            int indexA = GetLevelIndex(a);
            int indexB = GetLevelIndex(b);

            int comparison = indexA.CompareTo(indexB);
            if (comparison != 0)
            {
                return comparison;
            }

            string nameA = a != null ? a.name : string.Empty;
            string nameB = b != null ? b.name : string.Empty;
            return string.Compare(nameA, nameB, System.StringComparison.Ordinal);
        }

        private int GetStageIndex(Transform stage)
        {
            if (stage == null)
            {
                return int.MaxValue;
            }

            if (TryExtractIndex(stage.name, "Stage", out int value) || TryExtractIndex(stage.name, "S", out value))
            {
                return value;
            }

            return int.MaxValue;
        }

        private int GetLevelIndex(Transform level)
        {
            if (level == null)
            {
                return int.MaxValue;
            }

            if (TryExtractIndex(level.name, "Level", out int value) || TryExtractIndex(level.name, "L", out value))
            {
                return value;
            }

            return int.MaxValue;
        }

        private bool TryExtractIndex(string source, string token, out int value)
        {
            value = 0;

            if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(token))
            {
                return false;
            }

            string pattern = token.Length == 1
                ? $"{Regex.Escape(token)}(?<num>\\d+)"
                : $"{Regex.Escape(token)}\\s*(?<num>\\d+)";

            var match = Regex.Match(source, pattern, RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                return false;
            }

            return int.TryParse(match.Groups["num"].Value, out value);
        }

        private IReadOnlyList<Transform> GetStageGroups()
        {
            stageGroupBuffer.Clear();

            for (int i = 0; i < transform.childCount; i++)
            {
                Transform candidate = transform.GetChild(i);
                if (IsStageGroup(candidate))
                {
                    stageGroupBuffer.Add(candidate);
                }
            }

            stageGroupBuffer.Sort((a, b) => CompareStageTransforms(a, b));
            return stageGroupBuffer;
        }

        private IReadOnlyList<Transform> GetLevelGroups(Transform stage)
        {
            levelGroupBuffer.Clear();

            if (stage == null)
            {
                return levelGroupBuffer;
            }

            for (int i = 0; i < stage.childCount; i++)
            {
                Transform level = stage.GetChild(i);
                if (IsLevelGroup(level))
                {
                    levelGroupBuffer.Add(level);
                }
            }

            levelGroupBuffer.Sort((a, b) => CompareLevelTransforms(a, b));
            return levelGroupBuffer;
        }

        private bool IsStageGroup(Transform candidate)
        {
            if (candidate == null || candidate == transform)
            {
                return false;
            }

            if (IsShopRoom(candidate.gameObject))
            {
                return false;
            }

            return ContainsLevelGroup(candidate);
        }

        private bool ContainsLevelGroup(Transform stage)
        {
            if (stage == null)
            {
                return false;
            }

            for (int i = 0; i < stage.childCount; i++)
            {
                if (IsLevelGroup(stage.GetChild(i)))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsLevelGroup(Transform candidate)
        {
            if (candidate == null)
            {
                return false;
            }

            return ContainsPlayableRoom(candidate);
        }

        private bool ContainsPlayableRoom(Transform parent)
        {
            if (parent == null)
            {
                return false;
            }

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child == null)
                {
                    continue;
                }

                if (child.GetComponentInChildren<RoomController>(true) != null)
                {
                    return true;
                }
            }

            return false;
        }

        private GameObject PickRandomRoomFromLevel(Transform level)
        {
            levelRoomBuffer.Clear();

            if (level == null)
            {
                return null;
            }

            for (int i = 0; i < level.childCount; i++)
            {
                Transform child = level.GetChild(i);
                if (child == null)
                {
                    continue;
                }

                GameObject room = child.gameObject;
                if (room == null || IsShopRoom(room))
                {
                    continue;
                }

                // Every level entry must ultimately contain a RoomController so the sequence manager can control exits.
                if (room.GetComponentInChildren<RoomController>(true) == null)
                {
                    continue;
                }

                levelRoomBuffer.Add(room);
            }

            if (levelRoomBuffer.Count == 0)
            {
                Debug.LogWarning($"RoomPoolManager: Level '{BuildRelativePath(level)}' contains no playable room variants. Ensure its children include RoomController components.", this);
                return null;
            }

            int pick = Random.Range(0, levelRoomBuffer.Count);
            return levelRoomBuffer[pick];
        }

        private string BuildRelativePath(Transform node)
        {
            if (node == null)
            {
                return "<null>";
            }

            List<string> segments = new List<string>();
            Transform cursor = node;
            while (cursor != null && cursor != transform)
            {
                segments.Add(cursor.name);
                cursor = cursor.parent;
            }

            segments.Reverse();
            return string.Join("/", segments);
        }

        private void BuildFallbackSelection()
        {
            if (roomPrefabs.Count == 0)
            {
                Debug.LogWarning("RoomPoolManager: No room prefabs configured for fallback selection.", this);
                return;
            }

            List<GameObject> candidates = new List<GameObject>(roomPrefabs.Count);
            for (int i = 0; i < roomPrefabs.Count; i++)
            {
                GameObject room = roomPrefabs[i];
                if (room != null && !IsShopRoom(room))
                {
                    candidates.Add(room);
                }
            }

            if (candidates.Count == 0)
            {
                Debug.LogWarning("RoomPoolManager: Fallback selection has no non-shop rooms.", this);
                return;
            }

            ShuffleInPlace(candidates);
            selectedRooms.AddRange(candidates);
            Debug.LogWarning("RoomPoolManager: Stage-level grouping not found; using shuffled fallback order.", this);
        }

        private static bool IsShopRoom(GameObject room)
        {
            return room != null && room.name.Contains("ShopRoom", System.StringComparison.OrdinalIgnoreCase);
        }

        private static void ShuffleInPlace(List<GameObject> rooms)
        {
            for (int i = rooms.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (rooms[i], rooms[j]) = (rooms[j], rooms[i]);
            }
        }
    }
}
