using UnityEngine;

namespace Enemies
{
    /// <summary>
    /// Shark with acceleration-based movement and speed clamping.
    /// </summary>
    public class SharkController : BaseFishController
    {
        [Header("Shark Settings")]
        public float maxSpeed = 8f;
        public float acceleration = 1.2f;

        protected override void OnFishStart()
        {
            coinReward = 3;
        }

        protected override void OnFishFixedUpdate()
        {
            if (playerTransform != null)
            {
                Vector2 direction = (playerTransform.position - transform.position).normalized;

                // Apply acceleration
                rb.AddForce(direction * acceleration, ForceMode2D.Force);

                // Clamp max speed
                if (rb.linearVelocity.magnitude > maxSpeed)
                {
                    rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
                }
                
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