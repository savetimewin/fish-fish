using System;
using Player;
using UnityEngine;

namespace StartingRoom
{
    /// <summary>
    /// Handles the starting-room door trigger and notifies listeners when the player presses it.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class StartingRoomDoorButton : MonoBehaviour
    {
        [Header("Button Visual")]
        [SerializeField] private GameObject buttonVisual;
        [SerializeField] private bool resetWhenPlayerLeaves = true;

        public event Action<PlayerController> OnDoorPressed;

        private bool isPressed;

        private void Reset()
        {
            // Ensure this collider works as a trigger volume for the player.
            var col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Debug.Log($"StartingRoomDoorButton: Trigger entered by {other.name}.", this);

            if (isPressed)
            {
                Debug.Log("StartingRoomDoorButton: Ignored because already pressed.", this);
                return;
            }
            if (!other.CompareTag("Player"))
            {
                Debug.Log("StartingRoomDoorButton: Collider did not have Player tag.", this);
                return;
            }

            if (!TryGetPlayerController(other, out var player))
            {
                Debug.LogWarning("StartingRoomDoorButton: PlayerController not found on collider or parents.", this);
                return;
            }

            isPressed = true;
            if (buttonVisual != null)
            {
                buttonVisual.SetActive(false);
            }

            Debug.Log("StartingRoomDoorButton: Player entered trigger.", this);
            OnDoorPressed?.Invoke(player);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!resetWhenPlayerLeaves)
            {
                return;
            }

            if (!other.CompareTag("Player"))
            {
                return;
            }

            if (buttonVisual != null)
            {
                buttonVisual.SetActive(true);
            }

            isPressed = false;
            Debug.Log("StartingRoomDoorButton: Player exited trigger.", this);
        }

        private bool TryGetPlayerController(Collider2D other, out PlayerController player)
        {
            player = null;
            if (other == null)
            {
                return false;
            }

            if (other.TryGetComponent(out player))
            {
                return true;
            }

            player = other.GetComponentInParent<PlayerController>();
            return player != null;
        }
    }
}
