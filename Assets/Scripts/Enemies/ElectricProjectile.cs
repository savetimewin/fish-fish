using System.Collections;
using Player;
using UnityEngine;

namespace Enemies
{
    public class ElectricProjectile : MonoBehaviour
    {
        public float lifetime = 5f; // How long the projectile exists before being destroyed
        private bool hasHit = false; // Prevent multiple hits
        
        private void Start()
        {
            // Destroy projectile after lifetime
            Destroy(gameObject, lifetime);
        }
        
        private void OnTriggerEnter2D(Collider2D collision)
        {
            // Prevent multiple hits - check first
            if (hasHit) return;
            
            // Check if collided with player
            if (collision.CompareTag("Player"))
            {
                // Immediately mark as hit to prevent multiple collisions in the same frame
                // This must be done BEFORE any other operations to prevent race conditions
                hasHit = true;
                
                var playerController = collision.GetComponent<PlayerController>();
                
                if (playerController != null)
                {
                    // Check invincibility BEFORE applying damage to prevent double hits
                    if (!playerController.isInvincible)
                    {
                        // Apply electric shock to player
                        Vector2 direction = (collision.transform.position - transform.position).normalized;
                        Vector2 knockback = direction * 20f; // Knockback force
                        playerController.OnHit(knockback);
                        
                        Debug.Log("Electric projectile hit player!");
                    }
                }
                
                // Destroy projectile on hit
                Destroy(gameObject);
            }
        }
    }
}
