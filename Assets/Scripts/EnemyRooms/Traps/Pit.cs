using Player;
using UnityEngine;

namespace EnemyRooms.Traps
{
    [RequireComponent(typeof(Collider2D))]
    public class Pit : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Strength of the knockback applied when the player touches the pit trigger.")]
        private float knockbackForce = 8f;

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

            ApplyKnockback(player);
            player.health = Mathf.Max(player.health - 2, 0);

            if (player.health <= 0)
            {
                player.gameOverManager?.GameOver();
            }
        }

        private void ApplyKnockback(PlayerController player)
        {
            Vector2 direction = ((Vector2)player.transform.position - (Vector2)transform.position).normalized;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = Vector2.up;
            }

            player.ApplyKnockback(direction * knockbackForce);
        }
    }
}
