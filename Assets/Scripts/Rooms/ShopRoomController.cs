using UnityEngine;
using Player;

namespace Rooms
{
    /// <summary>
    /// ShopRoom specific controller. Activates portals immediately since there are no enemies.
    /// </summary>
    public class ShopRoomController : MonoBehaviour
    {
        private RoomController roomController;
        private bool hasSpawnedThisActivation = false;

        public void Initialize(RoomController controller)
        {
            roomController = controller;
            SpawnExitsImmediately();
        }

        private void OnEnable()
        {
            hasSpawnedThisActivation = false;
        }

        private void Start()
        {
            if (roomController == null)
            {
                roomController = GetComponentInChildren<RoomController>(true);
            }

            SpawnExitsImmediately();
        }

        private void SpawnExitsImmediately()
        {
            if (roomController == null || hasSpawnedThisActivation)
            {
                return;
            }

            roomController.ForceSpawnExit(respawnMissingIfAlreadySpawned: true);
            hasSpawnedThisActivation = true;

            Debug.Log("ShopRoomController: Exits spawned immediately (no enemies in shop room).", this);
        }
    }
}

