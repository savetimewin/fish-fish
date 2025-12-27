using System;
using System.Collections;
using Player;
using Tutorial;
using UnityEngine;

namespace Enemies
{
    public class DummyFishController : MonoBehaviour, IEnemy
    {
        private Transform playerTransform;
        private PlayerController playerController;
        private bool isHooked = false;
        private bool notReeling = true;
        private Rigidbody2D rb;
        public float moveSpeed = 1f;
        public float reelTime = 2f;
        private float knockbackForce = 30f;

        private float maxHealth;
        private float currentHealth;
        private Coroutine reelingCoroutine;
        private float originalGravityScale;
        private RigidbodyType2D originalBodyType;
        private SpriteRenderer spriteRenderer;

        public event Action<float> OnHealthChanged;

        public Transform GetTransform() => this.transform;
        public float GetReelTime() => currentHealth;
        public float GetCurrentHealth() => currentHealth;
        public float GetMaxHealth() => maxHealth;

        private void Start()
        {
            rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                originalGravityScale = rb.gravityScale;
                originalBodyType = rb.bodyType;
            }
            
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }
            
            maxHealth = reelTime;
            currentHealth = maxHealth;

            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj)
            {
                playerTransform = playerObj.transform;
                playerController = playerObj.GetComponent<PlayerController>();
            }
        }

        private void Update()
        {
            if (isHooked && notReeling)
            {
                notReeling = false;
                reelingCoroutine = StartCoroutine(ReelingIn());
            }
        }

        IEnumerator ReelingIn()
        {
            float time = currentHealth / playerController.damageMultiplier;
            yield return new WaitForSeconds(time);
            OnDeath();
        }

        public void Release(float reelProgress)
        {
            // Stop reeling coroutine
            if (reelingCoroutine != null)
            {
                StopCoroutine(reelingCoroutine);
                reelingCoroutine = null;
            }

            // Apply damage based on reel progress
            float damageDealt = maxHealth * reelProgress;
            currentHealth -= damageDealt;
            
            // Notify health change
            OnHealthChanged?.Invoke(currentHealth / maxHealth);

            // Reset hook state and restore physics
            isHooked = false;
            notReeling = true;
            
            // Restore original physics settings
            if (rb != null)
            {
                rb.gravityScale = originalGravityScale;
                rb.bodyType = originalBodyType;
            }

            Debug.Log($"[{gameObject.name}] Released! Progress: {reelProgress:F2}, Health: {currentHealth:F1}/{maxHealth:F1}");

            // If health is too low, just die
            if (currentHealth <= 0.1f)
            {
                OnDeath();
            }
        }

        public void OnDeath()
        {
            // Award coins and experience to the player
            playerController.StopLine();
            Destroy(gameObject);
        }

        private void FixedUpdate()
        {
            if (rb == null || playerTransform == null)
            {
                return;
            }
            
            if (isHooked)
            {
                // Move toward player with tension-filled movement
                Vector2 toPlayer = ((Vector2)playerTransform.position - (Vector2)transform.position).normalized;
                float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);
                
                // Add side-to-side swinging for unpredictability
                float swingPhase = Time.time * 2.5f;
                Vector2 perpendicular = new Vector2(-toPlayer.y, toPlayer.x);
                float swingOffset = Mathf.Sin(swingPhase) * 1.8f;
                Vector2 approachDirection = (toPlayer + perpendicular * swingOffset * 0.6f).normalized;
                
                // Faster when closer (more dangerous and tense)
                float distanceFactor = Mathf.Clamp01(1f - (distanceToPlayer / 5f));
                float currentSpeed = moveSpeed * (1f + distanceFactor * 1.0f);
                
                rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, approachDirection * currentSpeed, Time.fixedDeltaTime * 5f);
            }
            else
            {
                // Normal movement when not hooked
                Vector2 direction = (playerTransform.position - transform.position).normalized;
                rb.linearVelocity = direction * moveSpeed;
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

        private void OnCollisionEnter2D(Collision2D collision)
        {
            // When fish collides with player push player back
            if (collision.gameObject.CompareTag("Player"))
            {
                var collider = collision.gameObject.GetComponent<Collider2D>();
                var player = collision.gameObject.GetComponent<PlayerController>();

                Debug.Log($"[Tutorial] Player Collided with Dummy Trap");
                var tutorialController = FindAnyObjectByType<TutorialController>();
                player.transform.position = tutorialController.currentSpawnPos;
                // AnalyticsManager.Instance.LogFishHitEvent(PlayerID.Get(), fishData.fishName);
            }
        }

        public void GetHooked()
        {
            isHooked = true;
            
            // Keep physics active for resistance movement
            if (rb != null)
            {
                // Keep Dynamic body type for resistance movement
                // Reduce gravity but don't disable completely
                if (originalGravityScale > 0)
                {
                    rb.gravityScale = originalGravityScale * 0.3f;
                }
                else
                {
                    rb.gravityScale = 0f;
                }
                
                // Don't stop velocity immediately - let resistance movement take over
                Debug.Log($"[DummyFishController] Fish hooked! Starting resistance movement.");
            }
        }
    }
}