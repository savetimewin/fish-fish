using System.Collections;
using Player;
using UnityEngine;

namespace Enemies
{
    public class SquidInkDrop : MonoBehaviour
    {
        [Header("Motion")]
        public float gravityScale = 0f;
        public float linearDamping = 0f;
        public float angularDamping = 0f;

        [Header("Lifetime")]
        public float defaultLifetime = 3f;

        [Header("Knockback")]
        public float defaultKnockback = 10f;

        private float knockbackForce;
        private float lifetime;
        private Rigidbody2D rb;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
        }

        public void Initialize(Vector2 launchDirection, float launchSpeed, float knockback, float lifeSeconds)
        {
            knockbackForce = knockback > 0f ? knockback : defaultKnockback;
            lifetime = lifeSeconds > 0f ? lifeSeconds : defaultLifetime;

            if (rb != null)
            {
                rb.gravityScale = gravityScale;
                rb.linearDamping = linearDamping;
                rb.angularDamping = angularDamping;
                rb.angularVelocity = 0f;
                rb.rotation = 0f;
                rb.linearVelocity = launchDirection * launchSpeed;
            }
            CancelInvoke(nameof(DestroySelf));
            Invoke(nameof(DestroySelf), lifetime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                var player = other.GetComponent<PlayerController>();
                if (player != null && !player.isInvincible)
                {
                    Vector2 knockback = (other.transform.position - transform.position).normalized * knockbackForce;
                    player.OnHit(knockback);
                }
            }

            Destroy(gameObject);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.collider.CompareTag("Player"))
            {
                var player = collision.collider.GetComponent<PlayerController>();
                if (player != null && !player.isInvincible)
                {
                    Vector2 knockback = (collision.transform.position - transform.position).normalized * knockbackForce;
                    player.OnHit(knockback);
                }
            }

            Destroy(gameObject);
        }

        private void DestroySelf()
        {
            Destroy(gameObject);
        }
    }
}
