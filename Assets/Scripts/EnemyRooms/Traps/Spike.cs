using Player;
using UnityEngine;

namespace EnemyRooms.Traps
{
    [RequireComponent(typeof(Collider2D))]
    public class Spike : MonoBehaviour
    {
        [SerializeField]
        private bool bypassInvincibilityFrames = false;

        [SerializeField]
        [Tooltip("Strength of the knockback applied to the player when they touch the spike.")]
        private float knockbackForce = 20f;

        private void Reset()
        {
            var col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = false;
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

            ApplySpikeHit(player, other.transform.position);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!collision.collider.CompareTag("Player"))
            {
                return;
            }

            var player = collision.collider.GetComponent<PlayerController>();
            if (player == null)
            {
                return;
            }

            Vector2 hitPoint = collision.contactCount > 0 ? collision.GetContact(0).point : (Vector2)player.transform.position;
            ApplySpikeHit(player, hitPoint);
        }

        private void ApplySpikeHit(PlayerController player, Vector2 hitPoint)
        {
            if (bypassInvincibilityFrames)
            {
                player.isInvincible = false;
            }

            Vector2 direction = ((Vector2)player.transform.position - (Vector2)transform.position).normalized;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = ((Vector2)player.transform.position - hitPoint).normalized;
            }

            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = Vector2.up;
            }

            Vector2 knockback = direction * knockbackForce;
            player.OnHit(knockback);
        }
    }
}
