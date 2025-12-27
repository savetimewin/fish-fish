using System;
using Manager;
using UnityEngine;
using Enemies;
using System.Collections;
using Shop;

using UnityEngine.EventSystems;

namespace Player
{
    public class PlayerController : MonoBehaviour
    {
        [Header("Player Attributes")]
        public float moveSpeed = 5f;
        [SerializeField] private float rotationSpeed = 720f; // Maximum rotation speed in degrees per second
        [SerializeField] private float minRotationDistance = 0.1f; // Minimum distance from player to rotate (prevents jitter when mouse is too close)
        private Rigidbody2D rb;
        private Vector2 moveInput;
        public int maxHealth = 3;
        public int health = 3;
        public bool isInvincible = false;
        private bool canTurnInvincible = true;
        [Header("Room Stats")]
        public int hitCount = 0; // Number of times hit in current room
        private Vector2 knockbackVelocity = new Vector2(0, 0);
        private float knockbackDecay = 10f;
        public float minCastDistance = 1f;
        public float maxCastDistance = 4f;
        public float minChargeTime = 0.5f;
        public float maxChargeTime = 2f;
        public float minShootForce = 1f;
        public float maxShootForce = 4f;
        public float damageMultiplier = 1f;
        public int coins = 0;

        [Header("UI")]
        public Action OnChargeStart;
        public Action<float> OnChargeUpdate;
        public Action OnChargeEnd;
        public Action<float> OnReelStart;
        public Action<float> OnReelUpdate;
        public Action OnReelEnd;

        [Header("Fishing Setup")]
        public GameObject bobberPrefab;
        public Transform shootPoint;
        [SerializeField] private bool canCancelWhileReeling = false;
        private float chargeTimer;
        private bool isCharging;
        private Camera mainCam;
        private CameraFollow cameraFollow;
        private GameObject activeBobber;
        private Coroutine currentReelCoroutine;
        private Transform hookedFishTransform;
        private IEnemy hookedFish;
        private float reelStartTime;
        private float totalReelDuration;

        [Header("Fishing Line")]
        public LineRenderer fishingLine;
        private Transform lineTarget;
        private bool lineActive = false;

        [Header("GameOver")]
        public GameOverManager gameOverManager;
        private bool isDead = false;
        
        [Header("Animation")]
        [SerializeField] private Animator animator;
        [SerializeField] private float deathAnimationDuration = 2f; // Duration of death animation
        [SerializeField] private GameObject eyeObject; // Player's eye GameObject (will be hidden on death)
        [SerializeField] private GameObject rod; // Fishing rod GameObject (shown when fishing)
        [SerializeField] private float rodChargeAngle = -90f; // Rod rotation angle when charging (upward)
        [SerializeField] private float rodSwingAngle = 45f; // Rod swing angle when casting
        [SerializeField] private float rodSwingDuration = 0.3f; // Duration of rod swing animation
        private Transform rodTransform;
        private Quaternion rodInitialRotation;
        private Coroutine rodSwingCoroutine;
        
        [Header("Aiming UI")]
        [SerializeField] private LineRenderer maxRangeRing;
        [SerializeField] private LineRenderer currentRangeRing;
        [SerializeField] private Transform aimMarker;
        [SerializeField] private int circleSegments = 64;
        [SerializeField] private float ringWidth = 0.05f;
        [SerializeField] private LineRenderer aimArrow;
        [SerializeField] private float arrowLength = 1.2f;
        [SerializeField] private float arrowWidth = 0.06f;
        
        [Header("Debug Tools")]
        [SerializeField] private bool enableDebugHotkeys = true;
        [SerializeField] private KeyCode invincibilityToggleKey = KeyCode.F1;
        private bool debugInvincibilityEnabled = false;
        
        public void Start()
        {
            rb = GetComponent<Rigidbody2D>();
            mainCam = Camera.main;
            cameraFollow = Camera.main.GetComponent<CameraFollow>();
            fishingLine = GetComponent<LineRenderer>();
            
            // Get Animator component if not assigned
            if (animator == null)
            {
                animator = GetComponent<Animator>();
                if (animator == null)
                {
                    // Try to find in children (if animator is on child object like model)
                    animator = GetComponentInChildren<Animator>();
                }
            }
            
            // Ensure eye is visible at game start (in case of retry/restart)
            if (eyeObject != null)
            {
                eyeObject.SetActive(true);
                Debug.Log("[PlayerController] Eye object enabled at start");
            }
            
            // Initialize Rod as inactive at game start (IsFishing starts as false)
            if (rod != null)
            {
                rod.SetActive(false);
                rodTransform = rod.transform;
                rodInitialRotation = rodTransform.localRotation;
            }
            
            EnsureRing(ref maxRangeRing, "MaxRangeRing", new Color(1f, 0f, 0f, 0.5f));
            EnsureRing(ref currentRangeRing, "CurrentRing", new Color(1f, 1f, 0f, 0.6f));
            EnsureArrow(ref aimArrow, "AimArrow", new Color(1f, 0.3f, 0.3f, 0.9f));
            HideAimingUI();
            if (aimArrow) aimArrow.gameObject.SetActive(false);
        }

        private void Update()
        {
            // Don't process ANY input if dead, shop is open, or game is paused
            if (isDead || Shop.RandomShopUI.IsShopOpen || (Manager.PauseManager.Instance != null && Manager.PauseManager.Instance.IsPaused))
            {
                return;
            }

            if (enableDebugHotkeys && Input.GetKeyDown(invincibilityToggleKey))
            {
                ToggleDebugInvincibility();
            }

            float moveX = Input.GetAxisRaw("Horizontal");
            float moveY = Input.GetAxisRaw("Vertical");
            moveInput = new Vector2(moveX, moveY).normalized;
            
            // Update animation parameters every frame
            UpdateWalkingAnimation();
            UpdateFishingAnimation();

            Vector3 mousePos = mainCam.ScreenToWorldPoint(Input.mousePosition);
            mousePos.z = 0f;
            Vector3 origin = shootPoint ? shootPoint.position : transform.position;
            Vector2 aimDir = (Vector2)(mousePos - origin);
            float distanceToMouse = aimDir.magnitude;
            
            // Only rotate if mouse is far enough from player (prevents jitter when mouse is too close)
            if (distanceToMouse > minRotationDistance)
            {
                float targetAngle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
                float currentAngle = transform.eulerAngles.z;
                
                // Normalize angles to -180 to 180 range for proper interpolation
                float angleDiff = Mathf.DeltaAngle(currentAngle, targetAngle);
                
                // Limit rotation speed
                float maxRotationThisFrame = rotationSpeed * Time.deltaTime;
                float clampedAngleDiff = Mathf.Clamp(angleDiff, -maxRotationThisFrame, maxRotationThisFrame);
                
                float newAngle = currentAngle + clampedAngleDiff;
                transform.rotation = Quaternion.Euler(0f, 0f, newAngle);
            }
            
            if (Input.GetMouseButtonDown(0) && !lineActive)
            {
                // Check if pointer is over UI
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                {
                    return;
                }

                isCharging = true;
                chargeTimer = 0f;
                OnChargeStart?.Invoke();
                ShowAimingUI();
                DrawCircle(maxRangeRing, origin, maxCastDistance);
                if (aimArrow) aimArrow.gameObject.SetActive(true);
                
                // Note: IsFishing animation will update automatically when Bobber is instantiated
            }

            if (isCharging)
            {
                chargeTimer += Time.deltaTime;
                chargeTimer = Mathf.Clamp(chargeTimer, 0f, maxChargeTime);
                OnChargeUpdate?.Invoke(chargeTimer / maxChargeTime);
                
                float finalCharge = Mathf.Clamp(chargeTimer, minChargeTime, maxChargeTime);
                float chargeRatio = (finalCharge - minChargeTime) / (maxChargeTime - minChargeTime);
                chargeRatio = Mathf.Clamp01(chargeRatio);
                float targetDistance = Mathf.Lerp(minCastDistance, maxCastDistance, chargeRatio);

                // Update Rod rotation during charging (lift up as charging)
                if (rodTransform != null)
                {
                    float rodAngle = Mathf.Lerp(0f, rodChargeAngle, chargeRatio);
                    rodTransform.localRotation = rodInitialRotation * Quaternion.Euler(0f, rodAngle, 0f);
                }

                DrawCircle(maxRangeRing, origin, maxCastDistance);
                DrawCircle(currentRangeRing, origin, targetDistance);

                if (aimMarker)
                {
                    Vector3 hitPos = origin + (Vector3)(aimDir.normalized * targetDistance);
                    hitPos.z = 0f;
                    aimMarker.position = hitPos;
                }

                if (aimArrow)
                {
                    float arrowMin = arrowLength * 0.6f;
                    float arrowMax = Mathf.Max(arrowLength, targetDistance * 0.5f);
                    float len = Mathf.Lerp(arrowMin, arrowMax, Mathf.SmoothStep(0f, 1f, chargeRatio));
                    DrawArrow(aimArrow, origin, aimDir, len);
                }
            }

            if (Input.GetMouseButtonUp(0) && !lineActive)
            {
                float finalCharge;
                if (chargeTimer < minChargeTime)
                {
                    finalCharge = 0f;
                }
                else
                {
                    finalCharge = Mathf.Clamp(chargeTimer, minChargeTime, maxChargeTime);
                }
                
                Vector2 dir = aimDir.sqrMagnitude > 0.0001f ? aimDir.normalized : Vector2.right;
                
                // Start rod swing animation before firing
                if (rodTransform != null)
                {
                    StartRodSwing(dir);
                }
                
                FireBobber(dir, finalCharge);
                
                isCharging = false;
                OnChargeEnd?.Invoke();
                HideAimingUI();
                if (aimArrow) aimArrow.gameObject.SetActive(false);
                
                // Note: IsFishing animation will update automatically in Update() loop
            }

            if (lineActive && lineTarget != null)
            {
                Vector3 lineStart = shootPoint ? shootPoint.position : transform.position;
                fishingLine.SetPosition(0, lineStart);
                fishingLine.SetPosition(1, lineTarget.position);
            }

            if (Input.GetMouseButtonDown(1))
            {
                // Cancel charging if active
                if (isCharging)
                {
                    isCharging = false;
                    OnChargeEnd?.Invoke();
                    HideAimingUI();
                    if (aimArrow) aimArrow.gameObject.SetActive(false);
                    
                    // Reset rod to initial position smoothly
                    if (rodTransform != null)
                    {
                        if (rodSwingCoroutine != null)
                        {
                            StopCoroutine(rodSwingCoroutine);
                        }
                        StartCoroutine(ResetRodRotation());
                    }
                }
                // Cancel bobber if active
                else if (activeBobber)
                {
                    Destroy(activeBobber);
                    StopLine();
                    HideAimingUI();
                    if (aimArrow) aimArrow.gameObject.SetActive(false);
                    
                    // Note: IsFishing animation will update automatically when activeBobber becomes null
                }
                // Cancel reeling if enabled and currently reeling
                else if (canCancelWhileReeling && lineActive)
                {
                    CancelReel();
                }
            }
        }

        private void FixedUpdate()
        {
            rb.linearVelocity = moveInput * moveSpeed + knockbackVelocity;

            knockbackVelocity = Vector2.Lerp(knockbackVelocity, Vector2.zero, knockbackDecay * Time.fixedDeltaTime);
        }

        public void OnHit(Vector2 knockback)
        {
            if (isInvincible || isDead)
            {
                return;
            }

            health -= 1;
            hitCount++; // Increment hit count
            knockbackVelocity = knockback;

            if (canTurnInvincible)
            {
                ActivateInvincibility(2f, true);
            }

            if (health <= 0)
            {
                TriggerDeath();
            }
        }

        public void ApplyKnockback(Vector2 knockback)
        {
            if (isDead)
            {
                return;
            }

            knockbackVelocity = knockback;
        }

        /// <summary>
        /// Resets the hit count for a new room.
        /// </summary>
        public void ResetRoomStats()
        {
            hitCount = 0;
        }

        public void ActivateInvincibility(float duration, bool blinkEffect = false)
        {
            if (isInvincible)
            {
                return;
            }
            
            invincibilityCoroutine = StartCoroutine(InvincibilityTimer(duration, blinkEffect));
        }

        private Coroutine invincibilityCoroutine;

        private IEnumerator InvincibilityTimer(float duration = 0.5f, bool blinkEffect = false)
        {
            if (invincibilityCoroutine != null)
            {
                StopCoroutine(invincibilityCoroutine);
            }

            if (debugInvincibilityEnabled)
            {
                yield break;
            }

            isInvincible = true;
            canTurnInvincible = false;

            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr == null)
                sr = GetComponentInChildren<SpriteRenderer>();

            SpriteRenderer[] allRenderers = GetComponentsInChildren<SpriteRenderer>();

            if (blinkEffect && allRenderers != null && allRenderers.Length > 0)
            {
                float elapsed = 0f;
                bool visible = true;
                float blinkInterval = 0.1f;

                float blinkDuration = duration;
                while (elapsed < blinkDuration)
                {
                    elapsed += blinkInterval;
                    visible = !visible;
                    
                    foreach (var renderer in allRenderers)
                    {
                        if (renderer != null)
                        {
                            renderer.enabled = visible;
                        }
                    }
                    
                    yield return new WaitForSeconds(blinkInterval);
                }

                foreach (var renderer in allRenderers)
                {
                    if (renderer != null)
                    {
                        renderer.enabled = true;
                    }
                }
            }
            else
            {
                yield return new WaitForSeconds(duration);
            }

            isInvincible = false;
            canTurnInvincible = true;
            invincibilityCoroutine = null;
            Debug.Log($"[PlayerController] Invincibility ended after {duration:F1}s");
        }

        private void ToggleDebugInvincibility()
        {
            debugInvincibilityEnabled = !debugInvincibilityEnabled;

            if (debugInvincibilityEnabled)
            {
                if (invincibilityCoroutine != null)
                {
                    StopCoroutine(invincibilityCoroutine);
                    invincibilityCoroutine = null;
                }

                isInvincible = true;
                canTurnInvincible = false;
                Debug.Log("[PlayerController] Debug invincibility ENABLED (F1).");
            }
            else
            {
                isInvincible = false;
                canTurnInvincible = true;
                Debug.Log("[PlayerController] Debug invincibility DISABLED (F1).");
            }
        }

        private void FireBobber(Vector2 direction, float chargeTime)
        {
            float targetDistance;
            
            if (chargeTime < minChargeTime)
            {
                targetDistance = minCastDistance;
            }
            else
            {
                float chargeRatio = (chargeTime - minChargeTime) / (maxChargeTime - minChargeTime);
                chargeRatio = Mathf.Clamp01(chargeRatio);
                targetDistance = Mathf.Lerp(minCastDistance, maxCastDistance, chargeRatio);
            }
            
            float desiredTravelTime = 0.8f;
            float calculatedSpeed = targetDistance / desiredTravelTime;
            
            float minSpeed = minCastDistance / desiredTravelTime;
            calculatedSpeed = Mathf.Max(calculatedSpeed, minSpeed);

            var bobber = Instantiate(bobberPrefab, shootPoint.position, Quaternion.identity);
            var bobberRb = bobber.GetComponent<Rigidbody2D>();
            if (bobberRb)
            {
                bobberRb.gravityScale = 0f;
                bobberRb.linearVelocity = direction * calculatedSpeed;
            }

            activeBobber = bobber;

            var bobberScript = bobber.GetComponent<Bobber>();
            if (bobberScript)
            {
                Debug.Log($"Initializing Bobber - Target Distance: {targetDistance:F2}, Speed: {calculatedSpeed:F2}");
                bobberScript.Initialize(this, targetDistance);

                bobberScript.onDestroyed += () => { activeBobber = null; };
            }
        }

        public void Heal(int healAmount)
        {
            if (healAmount <= 0)
            {
                return;
            }

            int previousHealth = health;
            health = Mathf.Clamp(health + healAmount, 0, maxHealth);

            if (health > previousHealth)
            {
                Debug.Log($"[PlayerController] Healed for {health - previousHealth}, current health {health}/{maxHealth}");
            }
        }

        public void SetCoins(int coinAmount)
        {
            coins = coinAmount;
        }

        public void OnDoorEnter()
        {
            cameraFollow.MoveRooms();
            if (activeBobber)
            {
                Destroy(activeBobber);
            }
        }

        public void StartLine(Transform target)
        {
            lineTarget = target;
            lineActive = true;
            fishingLine.enabled = true;
            fishingLine.positionCount = 2;
        }

        public void StopLine()
        {
            lineActive = false;
            if (fishingLine != null)
            {
                fishingLine.enabled = false;
            }
            lineTarget = null;
        }

        public void UpdateLineTarget(Transform newTarget)
        {
            lineTarget = newTarget;
        }

        public IEnemy GetHookedFish()
        {
            return hookedFish;
        }

        public void StartReelUI(float duration, Transform fishTransform = null, IEnemy fish = null)
        {
            float finalDuration = duration / damageMultiplier;
            hookedFishTransform = fishTransform;
            hookedFish = fish;
            reelStartTime = Time.time;
            totalReelDuration = finalDuration;

            OnReelStart?.Invoke(finalDuration);
            currentReelCoroutine = StartCoroutine(FillReelBar(finalDuration));
        }

        public void CancelReel()
        {
            if (currentReelCoroutine != null)
            {
                StopCoroutine(currentReelCoroutine);
                currentReelCoroutine = null;
            }

            // Calculate reel progress (0~1)
            float reelProgress = 0f;
            if (totalReelDuration > 0)
            {
                float elapsedTime = Time.time - reelStartTime;
                reelProgress = Mathf.Clamp01(elapsedTime / totalReelDuration);
            }

            // Release the hooked fish with damage
            if (hookedFish != null)
            {
                hookedFish.Release(reelProgress);
                hookedFish = null;
            }

            hookedFishTransform = null;
            StopLine();
            OnReelEnd?.Invoke();

            Debug.Log($"[PlayerController] Reel cancelled at {reelProgress * 100f:F0}% progress");
        }

        IEnumerator FillReelBar(float duration)
        {
            float timer = 0f;

            while (timer < duration)
            {
                timer += Time.deltaTime;
                OnReelUpdate?.Invoke(timer);
                yield return null;
            }

            OnReelEnd?.Invoke();
            currentReelCoroutine = null;
            hookedFishTransform = null;
            hookedFish = null;
        }

        #if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0f, 1f, 0f, 0.4f); 
            Gizmos.DrawWireSphere(transform.position, minCastDistance);

            Gizmos.color = new Color(1f, 0.3f, 0f, 0.4f); 
            Gizmos.DrawWireSphere(transform.position, maxCastDistance);
        }
        #endif
        
        private void ShowAimingUI()
        {
            SetRingActive(true);
            if (aimMarker) aimMarker.gameObject.SetActive(true);
        }

        private void HideAimingUI()
        {
            SetRingActive(false);
            if (aimMarker) aimMarker.gameObject.SetActive(false);
        }

        private void SetRingActive(bool active)
        {
            if (maxRangeRing) maxRangeRing.gameObject.SetActive(active);
            if (currentRangeRing) currentRangeRing.gameObject.SetActive(active);
        }

        private void EnsureRing(ref LineRenderer lr, string name, Color color)
        {
            if (lr == null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(transform.parent ? transform.parent : transform);
                lr = go.AddComponent<LineRenderer>();
            }
            lr.loop = true;
            lr.useWorldSpace = true;
            lr.positionCount = circleSegments;
            lr.widthMultiplier = ringWidth;
            if (lr.sharedMaterial == null)
            {
                var mat = new Material(Shader.Find("Sprites/Default"));
                lr.sharedMaterial = mat;
            }
            lr.startColor = lr.endColor = color;
        }

        private void EnsureArrow(ref LineRenderer lr, string name, Color color)
        {
            if (lr == null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(transform.parent ? transform.parent : transform);
                lr = go.AddComponent<LineRenderer>();
            }
            lr.useWorldSpace = true;
            lr.loop = false;
            lr.positionCount = 5;
            lr.widthMultiplier = arrowWidth;
            if (lr.sharedMaterial == null)
            {
                var mat = new Material(Shader.Find("Sprites/Default"));
                lr.sharedMaterial = mat;
            }
            lr.startColor = lr.endColor = color;
        }

        private void DrawCircle(LineRenderer lr, Vector3 center, float radius)
        {
            if (lr == null) return;
            lr.positionCount = circleSegments;
            for (int i = 0; i < circleSegments; i++)
            {
                float t = (i / (float)circleSegments) * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0f) * radius + center;
                lr.SetPosition(i, p);
            }
        }

        private void DrawArrow(LineRenderer lr, Vector3 origin, Vector2 dir, float length)
        {
            if (lr == null) return;
            Vector2 n = dir.sqrMagnitude > 0f ? dir.normalized : Vector2.right;
            Vector3 tip = origin + (Vector3)(n * length);
            float headLen = length * 0.25f;
            Vector3 left = tip + (Vector3)(Quaternion.AngleAxis(135f, Vector3.forward) * n * headLen);
            Vector3 right = tip + (Vector3)(Quaternion.AngleAxis(-135f, Vector3.forward) * n * headLen);
            lr.positionCount = 5;
            lr.SetPosition(0, origin);
            lr.SetPosition(1, tip);
            lr.SetPosition(2, left);
            lr.SetPosition(3, tip);
            lr.SetPosition(4, right);
        }
        
        // ===== ANIMATION METHODS =====
        
        /// <summary>
        /// Updates the IsWalking animation parameter based on movement input.
        /// </summary>
        private void UpdateWalkingAnimation()
        {
            if (animator == null) return;
            
            // Check if player is moving (WASD input)
            bool isWalking = moveInput.sqrMagnitude > 0.01f;
            animator.SetBool("IsWalking", isWalking);
        }
        
        /// <summary>
        /// Updates the IsFishing animation parameter based on fishing state.
        /// IsFishing is true when charging starts or when fishing line is active (bobber thrown or fish hooked).
        /// IsFishing becomes false when the line is destroyed/stopped and not charging.
        /// Also manages Rod GameObject visibility based on IsFishing state.
        /// </summary>
        private void UpdateFishingAnimation()
        {
            if (animator == null) return;
            
            // IsFishing is true when charging starts or when fishing line is active
            // This covers: charging, bobber flying, bobber waiting, and fish reeling
            bool isFishing = isCharging || lineActive;
            animator.SetBool("IsFishing", isFishing);
            
            // Update Rod GameObject visibility based on IsFishing state
            if (rod != null)
            {
                rod.SetActive(isFishing);
            }
            
            // Debug log for testing
            // Debug.Log($"[PlayerController] IsFishing = {isFishing}, isCharging = {isCharging}, lineActive = {lineActive}, activeBobber = {(activeBobber != null ? "exists" : "null")}");
        }
        
        /// <summary>
        /// Starts the rod swing animation when casting (fishing line is fired).
        /// Rod swings forward and then returns to normal position.
        /// </summary>
        private void StartRodSwing(Vector2 direction)
        {
            if (rodTransform == null) return;
            
            // Stop any existing swing animation
            if (rodSwingCoroutine != null)
            {
                StopCoroutine(rodSwingCoroutine);
            }
            
            rodSwingCoroutine = StartCoroutine(RodSwingAnimation(direction));
        }
        
        /// <summary>
        /// Smoothly resets the rod rotation to initial position.
        /// </summary>
        private IEnumerator ResetRodRotation()
        {
            if (rodTransform == null) yield break;
            
            Quaternion startRotation = rodTransform.localRotation;
            float elapsed = 0f;
            float duration = 0.2f; // Quick reset animation
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                t = t * t; // Ease-in curve
                rodTransform.localRotation = Quaternion.Lerp(startRotation, rodInitialRotation, t);
                yield return null;
            }
            
            rodTransform.localRotation = rodInitialRotation;
        }
        
        /// <summary>
        /// Coroutine that animates the rod swinging forward when casting.
        /// </summary>
        private IEnumerator RodSwingAnimation(Vector2 direction)
        {
            if (rodTransform == null) yield break;
            
            // Calculate swing angle based on cast direction
            float castAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            float swingAngle = castAngle + rodSwingAngle; // Swing forward in cast direction
            
            float elapsed = 0f;
            Quaternion startRotation = rodTransform.localRotation;
            Quaternion swingRotation = rodInitialRotation * Quaternion.Euler(0f, 0f, swingAngle);
            
            // Swing forward (first half of animation)
            while (elapsed < rodSwingDuration * 0.5f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / (rodSwingDuration * 0.5f);
                // Use ease-out curve for smooth swing
                t = 1f - Mathf.Pow(1f - t, 3f);
                rodTransform.localRotation = Quaternion.Lerp(startRotation, swingRotation, t);
                yield return null;
            }
            
            // Return to normal position (second half of animation)
            elapsed = 0f;
            while (elapsed < rodSwingDuration * 0.5f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / (rodSwingDuration * 0.5f);
                // Use ease-in curve for smooth return
                t = t * t;
                rodTransform.localRotation = Quaternion.Lerp(swingRotation, rodInitialRotation, t);
                yield return null;
            }
            
            // Ensure final rotation is correct
            rodTransform.localRotation = rodInitialRotation;
            rodSwingCoroutine = null;
        }
        
        /// <summary>
        /// Triggers the death animation and shows game over panel after animation completes.
        /// </summary>
        private void TriggerDeath()
        {
            if (isDead) return; // Already dead, don't trigger again
            
            isDead = true;
            Debug.Log("[PlayerController] Player died. Playing death animation...");
            
            // Stop all player movement and fishing
            moveInput = Vector2.zero;
            rb.linearVelocity = Vector2.zero;
            isCharging = false;
            
            // Cancel any active fishing
            if (activeBobber)
            {
                Destroy(activeBobber);
                StopLine();
            }
            
            // Hide eye object (close eyes on death)
            if (eyeObject != null)
            {
                eyeObject.SetActive(false);
                Debug.Log("[PlayerController] Eye object disabled (player died)");
            }
            else
            {
                Debug.LogWarning("[PlayerController] Eye object not assigned! Assign it in the Inspector for death effect.");
            }
            
            // Trigger death animation
            if (animator != null)
            {
                animator.SetTrigger("IsDead");
            }
            else
            {
                Debug.LogWarning("[PlayerController] Animator not found! Showing GameOver immediately.");
                ShowGameOver();
                return;
            }
            
            // Wait for death animation to complete before showing game over
            StartCoroutine(WaitForDeathAnimation());
        }
        
        /// <summary>
        /// Waits for the death animation to complete, then shows the game over screen.
        /// </summary>
        private IEnumerator WaitForDeathAnimation()
        {
            // Wait for the specified death animation duration
            yield return new WaitForSeconds(deathAnimationDuration);
            
            Debug.Log("[PlayerController] Death animation complete. Showing GameOver screen.");
            ShowGameOver();
        }
        
        /// <summary>
        /// Shows the game over screen.
        /// </summary>
        private void ShowGameOver()
        {
            if (gameOverManager != null)
            {
                gameOverManager.GameOver();
            }
            else
            {
                Debug.LogError("[PlayerController] GameOverManager not assigned!");
            }
        }
    }
}