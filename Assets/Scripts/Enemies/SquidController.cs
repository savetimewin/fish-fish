using System;
using System.Collections;
using Player;
using Manager;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Enemies
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class SquidController : MonoBehaviour, IEnemy
    {
        [Header("General")]
        public float moveSpeed = 2.25f;
        public float reelTime = 2.25f;

        [Header("Coin Drop Settings")]
        [SerializeField] private GameObject coinPrefab;
        private int coinReward;

        [Header("Bobbing Movement")]
        public float bobAmplitude = 0.85f;
        public float sporadicUpDurationMin = 0.2f;
        public float sporadicUpDurationMax = 0.45f;
        public float smoothDownDuration = 1.1f;

    [Header("Ink Attack (Hooked)")]
    public GameObject inkDropPrefab;
    public Transform[] inkSpawnPoints;
    public float inkShootInterval = 5f;
    public float inkSpeed = 3f;
    public float inkLifetime = 3f;
        public float inkKnockback = 10f;

        private Transform playerTransform;
        private PlayerController playerController;
        private Rigidbody2D rb;
        private bool isHooked;
        private bool notReeling = true;
        private Coroutine inkRoutine;
        private float knockbackForce = 30f;
        private Collider2D[] squidColliders;

        private bool bobbingUp = true;
        private float bobPhaseTimer;
        private float bobPhaseDuration;
        private float peakOffset;
        private float startDownOffset;
        private float currentVerticalOffset;

        private float maxHealth;
        private float currentHealth;
        private Coroutine reelingCoroutine;
        private SpriteRenderer spriteRenderer;

        public event Action<float> OnHealthChanged;

        public Transform GetTransform() => transform;
        public float GetReelTime() => currentHealth;
        public float GetCurrentHealth() => currentHealth;
        public float GetMaxHealth() => maxHealth;


        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            squidColliders = GetComponentsInChildren<Collider2D>();
        }

        private void Start()
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }
            
            maxHealth = reelTime;
            currentHealth = maxHealth;
            OnHealthChanged?.Invoke(currentHealth);

            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj)
            {
                playerTransform = playerObj.transform;
                playerController = playerObj.GetComponent<PlayerController>();
            }

            ResetUpPhase();
            currentVerticalOffset = 0f;

            if (inkDropPrefab != null)
            {
                inkRoutine = StartCoroutine(ShootInkRoutine());
            }

            coinReward = 7;
        }

        private void Update()
        {
            if (isHooked && notReeling)
            {
                notReeling = false;
                reelingCoroutine = StartCoroutine(ReelingIn());
            }
        }

        private void FixedUpdate()
        {
            if (playerTransform == null || rb == null)
            {
                return;
            }

            if (isHooked)
            {
                // Move toward player with bobbing and swinging for tension
                Vector2 toPlayer = ((Vector2)playerTransform.position - (Vector2)transform.position).normalized;
                float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);
                
                UpdateBobbing();
                Vector2 bobVector = new Vector2(0f, currentVerticalOffset * 0.4f); // Reduced bobbing when approaching
                
                // Add horizontal swing for unpredictable, tense movement
                float swingPhase = Time.time * 2.2f;
                Vector2 perpendicular = new Vector2(-toPlayer.y, toPlayer.x);
                float swingOffset = Mathf.Sin(swingPhase) * 1.5f;
                Vector2 approachMovement = (toPlayer + perpendicular * swingOffset * 0.5f + bobVector * 0.3f).normalized;
                
                // Faster when closer to player (more dangerous and tense)
                float distanceFactor = Mathf.Clamp01(1f - (distanceToPlayer / 5f));
                float currentSpeed = moveSpeed * (1f + distanceFactor * 0.9f);
                
                rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, approachMovement * currentSpeed, Time.fixedDeltaTime * 5f);
                
                if (rb.linearVelocity.sqrMagnitude > 0.1f && spriteRenderer != null)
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
            else
            {
                // Normal movement when not hooked
                UpdateBobbing();

                Vector2 toPlayer = (playerTransform.position - transform.position).normalized;
                Vector2 bobVector = new Vector2(0f, currentVerticalOffset);
                Vector2 desired = (toPlayer + bobVector).normalized;

                rb.linearVelocity = desired * moveSpeed;

                if (rb.linearVelocity.sqrMagnitude > 0.1f && spriteRenderer != null)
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
        }

        private void UpdateBobbing()
        {
            bobPhaseTimer += Time.fixedDeltaTime;
            float t = Mathf.Clamp01(bobPhaseTimer / bobPhaseDuration);

            if (bobbingUp)
            {
                float eased = 1f - Mathf.Pow(1f - t, 4f); // quick burst upward
                currentVerticalOffset = Mathf.Lerp(0f, peakOffset, eased);

                if (t >= 1f)
                {
                    ResetDownPhase();
                }
            }
            else
            {
                float eased = t * t * (3f - 2f * t); // smooth glide downward
                currentVerticalOffset = Mathf.Lerp(startDownOffset, 0f, eased);

                if (t >= 1f)
                {
                    ResetUpPhase();
                }
            }
        }

        private void ResetUpPhase()
        {
            bobbingUp = true;
            bobPhaseTimer = 0f;
            bobPhaseDuration = Random.Range(sporadicUpDurationMin, sporadicUpDurationMax);
            peakOffset = Random.Range(bobAmplitude * 0.65f, bobAmplitude * 1.15f);
        }

        private void ResetDownPhase()
        {
            bobbingUp = false;
            bobPhaseTimer = 0f;
            bobPhaseDuration = smoothDownDuration;
            startDownOffset = currentVerticalOffset;
        }

        IEnumerator ReelingIn()
        {
            while (currentHealth > 0)
            {
                float damagePerSecond = playerController.damageMultiplier;
                currentHealth -= damagePerSecond * Time.deltaTime;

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

        private IEnumerator ShootInkRoutine()
        {
            var wait = new WaitForSeconds(inkShootInterval);

            while (true)
            {
                FireInkDrop();
                yield return wait;
            }
        }

        private void FireInkDrop()
        {
            if (inkDropPrefab == null)
            {
                return;
            }

            if (inkSpawnPoints == null || inkSpawnPoints.Length == 0)
            {
                SpawnInkFromPoint(transform, (Vector2)transform.up);
                return;
            }

            foreach (var spawn in inkSpawnPoints)
            {
                if (spawn == null)
                {
                    continue;
                }

                Vector2 direction = (spawn.position - transform.position).normalized;
                if (direction.sqrMagnitude < 0.0001f)
                {
                    direction = spawn.up;
                }

                if (direction.sqrMagnitude < 0.0001f)
                {
                    direction = transform.up;
                }

                SpawnInkFromPoint(spawn, direction.normalized);
            }
        }

        private void SpawnInkFromPoint(Transform spawn, Vector2 direction)
        {
            Vector3 spawnPos = spawn ? spawn.position : transform.position;
            var ink = Instantiate(inkDropPrefab, spawnPos, Quaternion.identity);
            ink.SetActive(true);
            ink.transform.SetParent(null);

            if (ink.TryGetComponent(out Rigidbody2D inkRb))
            {
                inkRb.linearVelocity = direction * inkSpeed;
            }

            if (ink.TryGetComponent(out Collider2D inkCollider) && squidColliders != null)
            {
                foreach (var squidCollider in squidColliders)
                {
                    if (squidCollider != null)
                    {
                        Physics2D.IgnoreCollision(inkCollider, squidCollider);
                    }
                }
            }

            if (ink.TryGetComponent(out SquidInkDrop drop))
            {
                drop.Initialize(direction, inkSpeed, inkKnockback, inkLifetime);
            }
            else
            {
                Destroy(ink, inkLifetime);
            }

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            ink.transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
        }

        public void OnDeath()
        {
            DropCoins();
            if (inkRoutine != null)
            {
                StopCoroutine(inkRoutine);
                inkRoutine = null;
            }

            isHooked = false;

            playerController?.StopLine();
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
    }
}
