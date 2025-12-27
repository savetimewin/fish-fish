using Manager;
using Player;
using UnityEngine;

namespace StartingRoom
{
    /// <summary>
    /// Coordinates the starting-room flow and relays the door press event to the room sequence system.
    /// </summary>
    public class StartingRoomController : MonoBehaviour
    {
        [Header("Setup")]
        [SerializeField] private StartingRoomDoorButton doorButton;
        [SerializeField] private Transform spawnPoint;

        public event System.Action<PlayerController> DoorPressed;

        private void Awake()
        {
            if (doorButton == null)
            {
                doorButton = GetComponentInChildren<StartingRoomDoorButton>();
            }

            if (doorButton != null)
            {
                doorButton.OnDoorPressed += HandleDoorPressed;
            }

        }

        private void OnDestroy()
        {
            if (doorButton != null)
            {
                doorButton.OnDoorPressed -= HandleDoorPressed;
            }
        }

        public Vector3 GetSpawnPosition(Vector3 fallback)
        {
            return spawnPoint != null ? spawnPoint.position : fallback;
        }

        private void HandleDoorPressed(PlayerController player)
        {
            if (player == null)
            {
                Debug.LogWarning("StartingRoomController: Player reference missing when door button was pressed.");
                return;
            }

            Debug.Log("StartingRoomController: Door pressed.", this);
            AnalyticsManager.Instance?.LogMapExitEvent(PlayerID.Get(), "starting_room");
            DoorPressed?.Invoke(player);
        }
    }
}
