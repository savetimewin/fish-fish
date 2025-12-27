using UnityEngine;

namespace Enemies
{
    /// <summary>
    /// Simple fish that chases the player directly.
    /// </summary>
    public class GoldfishController : BaseFishController
    {
        [Header("Goldfish Settings")]
        public float moveSpeed = 1f;

        protected override void OnFishStart()
        {
            coinReward = 1;
        }

        protected override void OnFishFixedUpdate()
        {
            // Simple direct chase behavior
            if (playerTransform != null)
            {
                Vector2 direction = (playerTransform.position - transform.position).normalized;
                rb.linearVelocity = direction * moveSpeed;
                
                // Rotate sprite to face movement direction
                if (rb.linearVelocity.sqrMagnitude > 0.01f && spriteRenderer != null)
                {
                    float angle = Mathf.Atan2(rb.linearVelocity.y, rb.linearVelocity.x) * Mathf.Rad2Deg;
                    transform.rotation = Quaternion.Euler(0f, 0f, angle);
                    
                    // Flip sprite based on rotation angle using SpriteRenderer.flipX/flipY
                    // Player on left: X flip = false, Y flip = true
                    // Player on right: X flip = true, Y flip = false
                    float normalizedAngle = Mathf.Repeat(angle + 180f, 360f) - 180f; // Normalize to -180 to 180
                    
                    if (normalizedAngle >= -90f && normalizedAngle <= 90f)
                    {
                        // Right half of circle (player on right): Y flip = false
                        spriteRenderer.flipY = false;
                    }
                    else
                    {
                        // Left half of circle (player on left): Y flip = true
                        spriteRenderer.flipY = true;
                    }
                }
            }
        }
    }
}