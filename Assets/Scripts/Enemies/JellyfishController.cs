using System;
using System.Collections;
using UnityEngine;

namespace Enemies
{
    /// <summary>
    /// Fish with wave movement pattern and periodic pulse attack.
    /// </summary>
    public class JellyfishController : BaseFishController
    {
        [Header("Jellyfish Settings")]
        public float moveSpeed = 2f;
        public float waveAmplitude = 1f;
        public float waveFrequency = 2f;
        private float waveTimer = 0f;
        public float pulseInterval = 5f;
        public float pulseRadius = 2.5f;
        public float warningDuration = 0.75f;
        public float pulsePauseDuration = 1f;
        public float pulseKnockback = 15f;
        public float pulseDamage = 1f;
        public GameObject pulseVisualPrefab;
        public GameObject pulseEdgePrefab;
        private GameObject pulseVisual;
        private SpriteRenderer jellyfishRenderer;
        private bool isPulsing = false;

        protected override void OnFishStart()
        {
            coinReward = 5;
            jellyfishRenderer = GetComponentInChildren<SpriteRenderer>();
            if (jellyfishRenderer == null)
            {
                jellyfishRenderer = GetComponent<SpriteRenderer>();
            }

            pulseVisual = Instantiate(pulseVisualPrefab, transform);
            pulseVisual.transform.localPosition = Vector3.zero;
            pulseVisual.transform.localScale = Vector3.zero;
            pulseVisual.SetActive(false);

            StartCoroutine(PulseRoutine());
        }

        protected override void OnFishFixedUpdate()
        {
            if (isPulsing)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            waveTimer += Time.fixedDeltaTime * waveFrequency;
            float verticalOffset = Mathf.Sin(waveTimer) * waveAmplitude;

            Vector2 direction = (playerTransform.position - transform.position).normalized;
            Vector2 driftDirection = (direction + new Vector2(0, verticalOffset)).normalized;

            rb.linearVelocity = driftDirection * moveSpeed;

            if (rb.linearVelocity.sqrMagnitude > 0.1f && jellyfishRenderer != null)
            {
                float angle = Mathf.Atan2(rb.linearVelocity.y, rb.linearVelocity.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0, 0, angle);
                
                // Flip sprite based on rotation angle using SpriteRenderer.flipX/flipY
                float normalizedAngle = Mathf.Repeat(angle + 180f, 360f) - 180f;
                
                if (normalizedAngle >= -90f && normalizedAngle <= 90f)
                {
                    // Right half (player on right): Y flip = false
                    jellyfishRenderer.flipY = false;
                }
                else
                {
                    // Left half (player on left): Y flip = true
                    jellyfishRenderer.flipY = true;
                }
            }
        }

        IEnumerator PulseRoutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(pulseInterval);
                isPulsing = true;

                if (jellyfishRenderer != null) StartCoroutine(FlashWarningColor());
                yield return new WaitForSeconds(warningDuration);

                yield return new WaitForSeconds(warningDuration);

                if (pulseVisual != null)
                {
                    pulseVisual.SetActive(true);
                    StartCoroutine(AnimatePulseVisual());
                }

                if (Vector2.Distance(transform.position, playerTransform.position) <= pulseRadius && 
                    playerController != null && !playerController.isInvincible)
                {
                    Vector2 direction = (playerTransform.position - transform.position).normalized;
                    Vector2 knockback = direction * pulseKnockback;
                    playerController.OnHit(knockback);
                }

                yield return new WaitForSeconds(pulsePauseDuration);
                isPulsing = false;
            }
        }

        IEnumerator FlashWarningColor()
        {
            float elapsed = 0f;
            float interval = 0.1f;
            Color baseColor = jellyfishRenderer.color;

            while (elapsed < warningDuration)
            {
                jellyfishRenderer.color = Color.yellow;
                yield return new WaitForSeconds(interval);
                jellyfishRenderer.color = baseColor;
                yield return new WaitForSeconds(interval);
                elapsed += interval * 2;
            }

            jellyfishRenderer.color = baseColor;
        }

        IEnumerator AnimatePulseVisual()
        {
            SpriteRenderer sr = pulseVisual.GetComponent<SpriteRenderer>();
            float duration = 0.5f;
            float elapsed = 0f;

            Color startColor = sr.color;
            Vector3 startScale = Vector3.zero;
            Vector3 endScale = Vector3.one * pulseRadius * 2f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;

                pulseVisual.transform.localScale = Vector3.Lerp(startScale, endScale, t);
                sr.color = new Color(startColor.r, startColor.g, startColor.b, Mathf.Lerp(0.5f, 0f, t));

                yield return null;
            }

            pulseVisual.SetActive(false);
            pulseVisual.transform.localScale = Vector3.zero;
        }

        public override void GetHooked()
        {
            base.GetHooked();
            // Don't stop velocity - let resistance movement take over
        }
    }
}
