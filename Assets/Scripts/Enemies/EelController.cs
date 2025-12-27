using System;
using System.Collections;
using Player;
using Manager;
using UnityEngine;

namespace Enemies
{
    public class EelController : MonoBehaviour, IEnemy
    {
        private Transform playerTransform;
        private PlayerController playerController;
        private bool isHooked = false;
        private bool notReeling = true;
        private Rigidbody2D rb;
        public float moveSpeed = 1f;
        public float reelTime = 2f;
        private float knockbackForce = 30f;
		private SpriteRenderer cachedSpriteRenderer;
		private Color originalColor;
		private int activeFlashCount = 0;

        [Header("Coin Drop Settings")]
        [SerializeField] private GameObject coinPrefab;
        private int coinReward;

        private float maxHealth;
        private float currentHealth;
        private Coroutine reelingCoroutine;

        public event Action<float> OnHealthChanged;

        [Header("Eel AI Settings")]
        public float detectionRange = 5f;        // Player detection range
        public float freeSwimSpeed = 1.5f;       // Free swimming speed
        public float chaseSpeed = 2.0f;          // Chase speed
        public float directionChangeInterval = 3f; // Direction change interval
        public float freeSwimWaveAmplitude = 1.2f; // Wave amplitude when free swimming
        public float chaseWaveAmplitude = 1.2f;    // Wave amplitude when chasing
        public float waveFrequency = 1.8f;         // Wave movement frequency
        public float rotationSpeed = 3.5f;         // Eel rotation speed

        [Header("Electric Eel Attack Settings")]
        public float electricAttackRange = 3f;     // Electric attack range
        public float electricAttackCooldown = 2f;  // Time between attacks
        public GameObject electricProjectilePrefab; // Electric projectile to shoot
        public float projectileSpeed = 3f;         // Projectile speed
        private float lastElectricAttackTime = -1f; // Last electric attack time

        // Internal variables
        private Vector2 currentDirection;        // Current movement direction
        private float lastDirectionChange;       // Last direction change time
        private bool isChasingPlayer = false;    // Is chasing player
        private float timeOffset;               // Unique pattern for each eel

        public Transform GetTransform() => this.transform;
        public float GetReelTime() => currentHealth;
        public float GetCurrentHealth() => currentHealth;
        public float GetMaxHealth() => maxHealth;


        private void Start()
        {
            rb = GetComponent<Rigidbody2D>();
            maxHealth = reelTime;
            currentHealth = maxHealth;
            
            OnHealthChanged?.Invoke(currentHealth);


			cachedSpriteRenderer = GetComponentInChildren<SpriteRenderer>();
			if (cachedSpriteRenderer != null)
			{
				originalColor = cachedSpriteRenderer.color;
			}

            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj)
            {
                playerTransform = playerObj.transform;
                playerController = playerObj.GetComponent<PlayerController>();
            }

            // AI initialization
            timeOffset = UnityEngine.Random.Range(0f, 6.28f); // Each eel has a unique pattern
            currentDirection = UnityEngine.Random.insideUnitCircle.normalized; // Random initial direction
            lastDirectionChange = Time.time;

            coinReward = 6;
        }

        private void Update()
        {
            if (isHooked && notReeling)
            {
                notReeling = false;
                reelingCoroutine = StartCoroutine(ReelingIn());
            }

            // Electric attack logic
            if (playerTransform != null && !isHooked)
            {
                float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);
                
                // Check if player is in electric attack range and cooldown is over
                if (distanceToPlayer <= electricAttackRange && 
                    Time.time - lastElectricAttackTime >= electricAttackCooldown)
                {
                    Debug.Log($"⚡ Eel attacking! Distance: {distanceToPlayer}, Time since last: {Time.time - lastElectricAttackTime}");
                    ElectricAttack();
                    lastElectricAttackTime = Time.time;
                }
            }
            else if (playerTransform == null)
            {
                Debug.LogWarning("PlayerTransform is null!");
            }
        }

        IEnumerator ReelingIn()
        {
            while (currentHealth > 0)
            {
                float damagePerSecond = playerController.damageMultiplier;
                currentHealth -= damagePerSecond * Time.deltaTime;

                // Fire health changed event
                OnHealthChanged?.Invoke(currentHealth);

                if (currentHealth <= 0)
                {
                    currentHealth = 0;
                    OnHealthChanged?.Invoke(currentHealth);
                    OnDeath();
                    yield break;
                }

                yield return null;
            }
        }

        public void Release(float reelProgress)
        {
            // Stop reeling coroutine
            if (reelingCoroutine != null)
            {
                StopCoroutine(reelingCoroutine);
                reelingCoroutine = null;
            }

            // ReelingIn() already reduced currentHealth in real-time, so no need to apply damage again
            // The currentHealth is already correct based on how long the player was reeling

            // Reset hook state
            isHooked = false;
            notReeling = true;

            Debug.Log($"[{gameObject.name}] Released! Progress: {reelProgress:F2}, Health: {currentHealth:F1}/{maxHealth:F1}");

            // If health is too low, just die
            if (currentHealth <= 0.1f)
            {
                OnDeath();
            }
        }

        public void OnDeath()
        {
            DropCoins();
            playerController.StopLine();
            Destroy(gameObject);
        }

        private void DropCoins()
        {
            if (coinPrefab == null)
            {
                Debug.LogWarning($"[{gameObject.name}] Coin prefab not assigned!");
                return;
            }

            Vector3 dropPosition = transform.position;
            GameObject coin = Instantiate(coinPrefab, dropPosition, Quaternion.identity);
            
            var coinController = coin.GetComponent<CoinCollectableController>();
            if (coinController != null)
            {
                coinController.SetCoinValue(coinReward);
                
                var roomController = FindFirstObjectByType<RoomController>();
                if (roomController != null)
                {
                    roomController.RegisterCoin(coinController);
                }
            }
            
            var rb = coin.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                Vector2 upwardForce = new Vector2(0f, 2f);
                rb.AddForce(upwardForce, ForceMode2D.Impulse);
            }
        }

        private void FixedUpdate()
        {
            if (playerTransform == null || rb == null) return;

            if (isHooked)
            {
                // Move toward player with wave motion for tension
                Vector2 toPlayer = ((Vector2)playerTransform.position - (Vector2)transform.position).normalized;
                float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);
                
                // Add wave motion for unpredictable, tense movement
                float wave = Mathf.Sin(Time.time * waveFrequency + timeOffset) * chaseWaveAmplitude * 0.8f;
                Vector2 perpendicular = new Vector2(-toPlayer.y, toPlayer.x);
                Vector2 approachMovement = (toPlayer + perpendicular * wave).normalized;
                
                // Faster when closer to player (more dangerous and tense)
                float distanceFactor = Mathf.Clamp01(1f - (distanceToPlayer / 5f));
                float currentSpeed = chaseSpeed * (1f + distanceFactor * 0.8f);
                
                rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, approachMovement * currentSpeed, Time.fixedDeltaTime * 5f);
                
                // Smooth rotation to face movement direction
                float targetAngle = Mathf.Atan2(approachMovement.y, approachMovement.x) * Mathf.Rad2Deg;
                Quaternion targetRotation = Quaternion.AngleAxis(targetAngle, Vector3.forward);
                transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime);
                
                // Flip sprite based on rotation angle using SpriteRenderer.flipX/flipY
                SpriteRenderer eelRenderer = GetComponentInChildren<SpriteRenderer>();
                if (eelRenderer == null)
                {
                    eelRenderer = GetComponent<SpriteRenderer>();
                }
                
                if (eelRenderer != null)
                {
                    float normalizedAngle = Mathf.Repeat(targetAngle + 180f, 360f) - 180f;
                    
                    if (normalizedAngle >= -90f && normalizedAngle <= 90f)
                    {
                        // Right half (player on right): Y flip = false
                        eelRenderer.flipY = false;
                    }
                    else
                    {
                        // Left half (player on left): Y flip = true
                        eelRenderer.flipY = true;
                    }
                }
            }
            else
            {
                // Always chase the player when not hooked
                isChasingPlayer = true;
                Vector2 directionToPlayer = (playerTransform.position - transform.position).normalized;
                
                // Calculate snake movement (chasing mode - stronger wobble)
                float wave = Mathf.Sin(Time.time * waveFrequency + timeOffset) * chaseWaveAmplitude;
                Vector2 perpendicular = new Vector2(-directionToPlayer.y, directionToPlayer.x); // Perpendicular direction
                Vector2 snakeMovement = directionToPlayer + perpendicular * wave;
                
                rb.linearVelocity = snakeMovement.normalized * chaseSpeed;
                
                // Smooth rotation to face movement direction
                float targetAngle = Mathf.Atan2(snakeMovement.y, snakeMovement.x) * Mathf.Rad2Deg;
                Quaternion targetRotation = Quaternion.AngleAxis(targetAngle, Vector3.forward);
                transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime);
                
                // Flip sprite based on rotation angle using SpriteRenderer.flipY
                SpriteRenderer eelRenderer = GetComponentInChildren<SpriteRenderer>();
                if (eelRenderer == null)
                {
                    eelRenderer = GetComponent<SpriteRenderer>();
                }
                
                if (eelRenderer != null)
                {
                    float normalizedAngle = Mathf.Repeat(targetAngle + 180f, 360f) - 180f;
                    
                    if (normalizedAngle >= -90f && normalizedAngle <= 90f)
                    {
                        // Right half (player on right): Y flip = false
                        eelRenderer.flipY = false;
                    }
                    else
                    {
                        // Left half (player on left): Y flip = true
                        eelRenderer.flipY = true;
                    }
                }
            }
        }

		private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.gameObject.CompareTag("Player"))
            {
                var collider = collision.gameObject.GetComponent<Collider2D>();
                var player = collision.gameObject.GetComponent<PlayerController>();

                if (player != null && !player.isInvincible)
                {
                    Vector2 direction = (collider.transform.position - transform.position).normalized;
                    Vector2 knockback = direction * knockbackForce;
                    player.OnHit(knockback);
                }
            }
        }

        public void GetHooked()
        {
            isHooked = true;
            
            // Keep physics active for resistance movement
            if (rb != null)
            {
                // Reduce gravity but don't disable completely
                if (rb.gravityScale > 0)
                {
                    rb.gravityScale = rb.gravityScale * 0.3f;
                }
                else
                {
                    rb.gravityScale = 0f;
                }
            }
        }

        private void ElectricAttack()
        {
            Debug.Log("ElectricAttack called!");
            Debug.Log($"Prefab null check: {electricProjectilePrefab == null}, PlayerTransform: {playerTransform != null}");
            
            // Shoot electric projectile towards player
            if (playerTransform != null && electricProjectilePrefab != null)
            {
                Debug.Log("PlayerTransform and Prefab exist - spawning projectile!");
                
                Vector2 directionToPlayer = (playerTransform.position - transform.position).normalized;
                
                // Calculate spawn position at eel's front (head position)
                Vector2 spawnPosition = (Vector2)transform.position + directionToPlayer * 0.5f;
                
                // Calculate rotation angle towards player
                float angle = Mathf.Atan2(directionToPlayer.y, directionToPlayer.x) * Mathf.Rad2Deg;
                Quaternion projectileRotation = Quaternion.AngleAxis(angle, Vector3.forward);
                
                // Spawn projectile with rotation
                GameObject projectile = Instantiate(electricProjectilePrefab, spawnPosition, projectileRotation);
                
                if (projectile == null)
                {
                    Debug.LogError("❌ Failed to Instantiate projectile!");
                    return;
                }
                
                // Set projectile velocity
                Rigidbody2D projectileRb = projectile.GetComponent<Rigidbody2D>();
                if (projectileRb == null)
                {
                    projectileRb = projectile.AddComponent<Rigidbody2D>();
                    projectileRb.bodyType = RigidbodyType2D.Kinematic;
                    projectileRb.gravityScale = 0f;
                }
                projectileRb.linearVelocity = directionToPlayer * projectileSpeed;
                
                Debug.Log($"⚡ Electric projectile fired! Position: {spawnPosition}, Speed: {projectileSpeed}");
            }
            else
            {
                if (electricProjectilePrefab == null)
                {
                    Debug.LogError("⚠️ ElectricProjectilePrefab is NULL - Check Inspector!");
                }
                if (playerTransform == null)
                {
                    Debug.LogError("⚠️ PlayerTransform is NULL!");
                }
            }

            // Visual feedback - flash effect (cyan color)
            StartCoroutine(ElectricFlash());
        }

		private IEnumerator ElectricFlash()
        {
			if (cachedSpriteRenderer == null) yield break;
			activeFlashCount++;
			cachedSpriteRenderer.color = Color.cyan;
			yield return new WaitForSeconds(0.1f);
			activeFlashCount = Mathf.Max(0, activeFlashCount - 1);
			if (activeFlashCount == 0)
			{
				cachedSpriteRenderer.color = originalColor;
			}
        }
    }
}