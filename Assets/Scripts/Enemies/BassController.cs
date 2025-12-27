using UnityEngine;

namespace Enemies
{
    /// <summary>
    /// Faster fish that chases the player directly.
    /// </summary>
    public class BassController : BaseFishController
    {
        [Header("Bass Settings")]
        public float moveSpeed = 2f;

        protected override void OnFishStart()
        {
            coinReward = 2;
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
                    float normalizedAngle = Mathf.Repeat(angle + 180f, 360f) - 180f;
                    
                    if (normalizedAngle >= -90f && normalizedAngle <= 90f)
                    {
                        // Right half (player on right): Y flip = false
                        spriteRenderer.flipY = false;
                    }
                    else
                    {
                        // Left half (player on left): Y flip = true
                        spriteRenderer.flipY = true;
                    }
                }
            }
        }
    }
}