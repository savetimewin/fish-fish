using Player;
using Tutorial;
using UnityEngine;

namespace EnemyRooms.Traps
{
    [RequireComponent(typeof(Collider2D))]
    public class DummyTrap : MonoBehaviour
    {
        private void Reset()
        {
            var col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player"))
            {
                return;
            }

            var player = other.GetComponent<PlayerController>();
            if (player == null)
            {
                return;
            }

            Debug.Log($"[Tutorial] Player Collided with Dummy Trap");
            var tutorialController = FindAnyObjectByType<TutorialController>();
            player.transform.position = tutorialController.currentSpawnPos;
        }
    }
}
