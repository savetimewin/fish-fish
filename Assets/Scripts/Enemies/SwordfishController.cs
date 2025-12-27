using System;
using System.Collections;
using UnityEngine;

namespace Enemies
{
    /// <summary>
    /// Fish that dashes toward player, then drifts and pauses with spinning animation.
    /// </summary>
    public class SwordfishController : BaseFishController
    {
        [Header("Swordfish Settings")]
        [SerializeField] private float swordfishDashSpeed = 12f;
        [SerializeField] private float swordfishDashDuration = 0.5f;
        [SerializeField] private float pauseDuration = 1f;
        [SerializeField] private float driftDeceleration = 10f;
        private bool isDashing = false;
        private bool isPausing = true;
        private float spinSpeed = 360f;

        protected override void OnFishStart()
        {
            coinReward = 4;
            StartCoroutine(DashRoutine());
        }

        protected override void OnFishUpdate()
        {
            // Handle rotation depending on state
            if (isPausing)
            {
                // Spin while paused
                transform.Rotate(0, 0, spinSpeed * Time.deltaTime);
            }
            else if (isDashing)
            {
                // Face direction of movement
                if (rb.linearVelocity.sqrMagnitude > 0.1f && spriteRenderer != null)
                {
                    float angle = Mathf.Atan2(rb.linearVelocity.y, rb.linearVelocity.x) * Mathf.Rad2Deg;
                    transform.rotation = Quaternion.Euler(0, 0, angle);
                    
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

        protected override void OnFishFixedUpdate()
        {
            // Movement is handled by DashRoutine coroutine
        }

        IEnumerator DashRoutine()
        {
            while (true)
            {
                if (playerTransform == null)
                {
                    yield return new WaitForSeconds(0.1f);
                    continue;
                }

                // Capture player's position at dash start
                Vector2 targetPosition = playerTransform.position;
                Vector2 direction = (targetPosition - (Vector2)transform.position).normalized;

                // DASH phase
                isDashing = true;
                isPausing = false;
                rb.linearVelocity = direction * swordfishDashSpeed;

                // Face direction immediately
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0, 0, angle);
                
                // Flip sprite based on rotation angle using SpriteRenderer.flipX/flipY
                if (spriteRenderer != null)
                {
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

                yield return new WaitForSeconds(swordfishDashDuration);

                // DRIFT (slow down smoothly)
                isDashing = false;
                yield return StartCoroutine(DriftToStop());

                // PAUSE (spin during wait)
                isPausing = true;
                yield return new WaitForSeconds(pauseDuration);
                isPausing = false;
            }
        }

        IEnumerator DriftToStop()
        {
            while (rb.linearVelocity.magnitude > 0.1f)
            {
                rb.linearVelocity = Vector2.Lerp(
                    rb.linearVelocity,
                    Vector2.zero,
                    Time.fixedDeltaTime * driftDeceleration
                );
                yield return new WaitForFixedUpdate();
            }

            rb.linearVelocity = Vector2.zero;
        }

        public override void GetHooked()
        {
            base.GetHooked();
            // Don't stop velocity - let resistance movement take over
        }
    }
}
