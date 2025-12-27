using System;
using System.Collections;
using Player;
using Manager;
using UnityEngine;

namespace Enemies
{
    /// <summary>
    /// Base class for all fish controllers. Handles common functionality like:
    /// - Health system and reeling mechanics
    /// - Coin rewards on death
    /// - Player references and hook state
    /// - Basic collision handling
    /// </summary>
    public abstract class BaseFishController : MonoBehaviour, IEnemy
    {
        [Header("Base Fish Settings")]
        [SerializeField] protected float reelTime = 2f;
        [SerializeField] protected float knockbackForce = 30f;
        [SerializeField] protected float resistanceSpeed = 1.5f; // Speed when hooked and resisting
        [SerializeField] protected float resistanceStrength = 0.7f; // How strongly fish resists (0-1)
        
        [Header("Coin Drop Settings")]
        [SerializeField] protected GameObject coinPrefab; // Assign CoinCollectable prefab in Inspector
        [SerializeField] protected int maxCoinDrops = 5; // Maximum number of individual coins to drop
        
        [Header("Fishing Resistance Movement")]
        [SerializeField] protected float dashInterval = 1f; // Time between dash attempts (1 second)
        [SerializeField] protected float dashDuration = 0.3f; // How long dash lasts
        [SerializeField] protected float dashSpeed = 3f; // Speed when dashing toward player
        [SerializeField] protected float swingAmplitude = 1.5f; // How much fish swings side to side
        [SerializeField] protected float swingFrequency = 2f; // How fast fish swings
        [SerializeField] protected float initialDashDelay = 0.1f; // Delay before first dash when hooked

        // Protected fields accessible to derived classes
        protected Transform playerTransform;
        protected PlayerController playerController;
        protected Rigidbody2D rb;
        [System.NonSerialized] protected SpriteRenderer spriteRenderer;
        protected bool isHooked = false;
        protected bool notReeling = true;

        protected float maxHealth;
        protected float currentHealth;
        protected Coroutine reelingCoroutine;
        protected int coinReward;
        protected int monsterId;
        
        private float originalGravityScale;
        private RigidbodyType2D originalBodyType;
        
        // Fishing resistance movement variables
        private float lastDashTime = -10f;
        private bool isDashingTowardPlayer = false;
        private float dashStartTime = 0f;
        private float swingPhase = 0f;
        private bool hasDoneInitialDash = false; // Track if initial dash has been done
        private float hookTime = 0f; // Time when fish was hooked

        public event Action<float> OnHealthChanged;

        public Transform GetTransform() => transform;
        public float GetReelTime() => currentHealth;
        public float GetCurrentHealth() => currentHealth;
        public float GetMaxHealth() => maxHealth;

        protected virtual void Awake()
        {
            monsterId = GetInstanceID();
        }

        protected virtual void Start()
        {
            rb = GetComponent<Rigidbody2D>();
            
            if (rb != null)
            {
                originalGravityScale = rb.gravityScale;
                originalBodyType = rb.bodyType;
            }
            
            // Get sprite renderer for flip handling
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }
            
            maxHealth = reelTime;
            currentHealth = maxHealth;
            OnHealthChanged?.Invoke(currentHealth);

            coinReward = UnityEngine.Random.Range(1, 6);

            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj)
            {
                playerTransform = playerObj.transform;
                playerController = playerObj.GetComponent<PlayerController>();
            }

            OnFishStart();
        }

        protected virtual void Update()
        {
            // Handle reeling start
            if (isHooked && notReeling)
            {
                notReeling = false;
                reelingCoroutine = StartCoroutine(ReelingIn());
            }

            // Call derived class update
            OnFishUpdate();
        }

        /// <summary>
        /// Called after base Start() initialization. Override to add fish-specific initialization.
        /// </summary>
        protected virtual void OnFishStart() { }

        /// <summary>
        /// Called in Update() after base reeling logic. Override to add fish-specific update logic.
        /// </summary>
        protected virtual void OnFishUpdate() { }

        /// <summary>
        /// Override this to implement fish-specific movement behavior.
        /// Called in FixedUpdate() only when not hooked.
        /// </summary>
        protected virtual void OnFishFixedUpdate() { }

        /// <summary>
        /// Override this to implement fish-specific resistance behavior when hooked.
        /// Called in FixedUpdate() when hooked.
        /// Creates dynamic fishing-like movement: moves toward player with tension-filled movements.
        /// </summary>
        protected virtual void OnFishResistanceUpdate()
        {
            if (playerTransform == null || rb == null)
            {
                return;
            }

            float currentTime = Time.time;
            Vector2 toPlayer = ((Vector2)playerTransform.position - (Vector2)transform.position).normalized;
            float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);

            // Update swing phase for side-to-side movement
            swingPhase += Time.fixedDeltaTime * swingFrequency;

            // First dash: happens immediately when hooked (after small delay)
            if (!hasDoneInitialDash)
            {
                float timeSinceHook = currentTime - hookTime;
                if (timeSinceHook >= initialDashDelay)
                {
                    // Do initial dash immediately
                    isDashingTowardPlayer = true;
                    dashStartTime = currentTime;
                    lastDashTime = currentTime;
                    hasDoneInitialDash = true;
                }
            }
            // Subsequent dashes: random chance every 1 second
            else if (!isDashingTowardPlayer && currentTime - lastDashTime >= dashInterval)
            {
                // Random chance to dash (creates unpredictability and tension)
                if (UnityEngine.Random.Range(0f, 1f) < 0.6f) // 60% chance every second
                {
                    isDashingTowardPlayer = true;
                    dashStartTime = currentTime;
                    lastDashTime = currentTime;
                }
                else
                {
                    lastDashTime = currentTime; // Reset timer even if no dash
                }
            }

            // Handle dash toward player (dangerous!)
            if (isDashingTowardPlayer)
            {
                float dashElapsed = currentTime - dashStartTime;
                if (dashElapsed < dashDuration)
                {
                    // Dash toward player with side swing for unpredictability
                    Vector2 perpendicular = new Vector2(-toPlayer.y, toPlayer.x);
                    float swingOffset = Mathf.Sin(swingPhase * 3f) * swingAmplitude * 0.4f;
                    Vector2 dashDirection = (toPlayer + perpendicular * swingOffset).normalized;
                    rb.linearVelocity = dashDirection * dashSpeed;
                }
                else
                {
                    // Dash ended, return to normal approach
                    isDashingTowardPlayer = false;
                }
            }
            else
            {
                // Normal approach: move toward player with side-to-side swinging (creates tension)
                Vector2 perpendicular = new Vector2(-toPlayer.y, toPlayer.x);
                float swingOffset = Mathf.Sin(swingPhase) * swingAmplitude;
                
                // Combine approach direction with swinging motion
                Vector2 approachDirection = (toPlayer + perpendicular * swingOffset * 0.6f).normalized;
                
                // Move 2x faster than normal when hooked
                float currentSpeed = resistanceSpeed * 2f;
                
                Vector2 approachForce = approachDirection * currentSpeed * resistanceStrength;
                rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, approachForce, Time.fixedDeltaTime * 5f);
            }
            
            // Update sprite flip based on movement direction when hooked
            if (rb.linearVelocity.sqrMagnitude > 0.01f && spriteRenderer != null)
            {
                float angle = Mathf.Atan2(rb.linearVelocity.y, rb.linearVelocity.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
                
                // Flip sprite based on rotation angle using SpriteRenderer.flipY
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

        protected virtual void FixedUpdate()
        {
            if (isHooked)
            {
                // Allow resistance movement when hooked
                OnFishResistanceUpdate();
            }
            else
            {
                // Normal movement when not hooked
                OnFishFixedUpdate();
            }
        }

        protected virtual IEnumerator ReelingIn()
        {
            while (currentHealth > 0)
            {
                if (playerController == null)
                {
                    yield break;
                }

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

        public virtual void Release(float reelProgress)
        {
            // Stop reeling coroutine
            if (reelingCoroutine != null)
            {
                StopCoroutine(reelingCoroutine);
                reelingCoroutine = null;
            }

            // Reset hook state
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

        public virtual void OnDeath()
        {
            // Drop coins instead of directly giving to player
            if (coinReward > 0)
            {
                DropCoins();
            }

            // Call derived class cleanup before destroying
            OnFishDeath();

            playerController?.StopLine();
            Destroy(gameObject);
        }
        
        /// <summary>
        /// Drops coin collectables when fish dies
        /// </summary>
        protected virtual void DropCoins()
        {
            if (coinPrefab == null)
            {
                Debug.LogWarning($"[{gameObject.name}] Coin prefab not assigned! Please assign CoinCollectable prefab in Inspector.");
                return;
            }

            // Spawn a single coin at fish position with total value
            Vector3 dropPosition = transform.position;
            
            GameObject coin = Instantiate(coinPrefab, dropPosition, Quaternion.identity);
            
            // Set coin value to total reward
            var coinController = coin.GetComponent<CoinCollectableController>();
            if (coinController != null)
            {
                coinController.SetCoinValue(coinReward);
                
                // Register coin with the room controller
                var roomController = FindFirstObjectByType<RoomController>();
                if (roomController != null)
                {
                    roomController.RegisterCoin(coinController);
                    Debug.Log($"[{gameObject.name}] Coin registered with RoomController");
                }
            }
            
            // Add slight upward force for visual effect
            var rb = coin.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                Vector2 upwardForce = new Vector2(0f, 2f); // Small upward pop
                rb.AddForce(upwardForce, ForceMode2D.Impulse);
            }
            
            Debug.Log($"[{gameObject.name}] Dropped 1 coin with value {coinReward}");
        }

        /// <summary>
        /// Called before destroying the fish. Override to add fish-specific cleanup.
        /// </summary>
        protected virtual void OnFishDeath() { }

        public virtual void GetHooked()
        {
            isHooked = true;
            hookTime = Time.time;
            hasDoneInitialDash = false;
            lastDashTime = -10f; // Reset dash timer
            
            // Keep physics active for resistance movement, but reduce gravity
            if (rb != null)
            {
                // Keep Dynamic body type for resistance movement
                // Don't change to kinematic - we want physics interactions
                
                // Reduce gravity but don't disable completely
                if (originalGravityScale > 0)
                {
                    rb.gravityScale = originalGravityScale * 0.3f; // Reduced gravity when hooked
                }
                else
                {
                    rb.gravityScale = 0f;
                }
                
                // Don't stop velocity immediately - let resistance movement take over
                // rb.linearVelocity will be controlled by OnFishResistanceUpdate()
            }
        }

        protected virtual void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.gameObject.CompareTag("Player"))
            {
                var collider = collision.gameObject.GetComponent<Collider2D>();
                var player = collision.gameObject.GetComponent<PlayerController>();

                if (player != null && collider != null && !player.isInvincible)
                {
                    Vector2 direction = (collider.transform.position - transform.position).normalized;
                    Vector2 knockback = direction * knockbackForce;
                    player.OnHit(knockback);
                    
                    if (AnalyticsManager.Instance != null)
                    {
                        string fishTypeName = GetType().Name;
                        if (fishTypeName.EndsWith("Controller"))
                        {
                            fishTypeName = fishTypeName.Substring(0, fishTypeName.Length - "Controller".Length);
                        }
                        Debug.Log($"[BaseFishController] Logging hit - fishType: {fishTypeName}, currentHealth: {player.health}, monsterId: {monsterId}");
                        AnalyticsManager.Instance.LogFishHitEvent(PlayerID.Get(), fishTypeName, player.health, monsterId);
                    }
                }
            }
        }
    }
}

