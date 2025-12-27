using System;
using System.Collections;
using Player;
using UnityEngine;

namespace Enemies
{
    /// <summary>
    /// Fish with shield that can block hooks from certain angles, and body sway animation.
    /// </summary>
    public class FlatFishController : BaseFishController
    {
        [Header("Shield Fish Settings")]
        public Transform visualRoot;
        public Transform shieldPivot;
        public Collider2D hookTrigger;

        public float detectRange = 6f;

        public float maxSpeedWander = 1.6f;
        public float maxSpeedChase = 3.6f;
        public float acceleration = 8f;
        public float turnResponsiveness = 10f;

        public string hookTag = "Hook";
        public string playerTag = "Player";
        public float blockHalfAngle = 55f;
        public float bounceForce = 14f;
        public float bounceReflectMultiplier = 1.1f;

        public float contactDamage = 1f;
        public float contactKnockback = 40f;

        public float swayAngleFar = 4f;
        public float swayFreqFar = 1.0f;
        public float swayAngleNear = 8f;
        public float swayFreqNear = 2.0f;
        public float swaySpeedInfluence = 0.6f;
        public float swaySmooth = 14f;

        private bool aggro;
        private float tPerlin;
        private float swayTime;
        private float targetAngle;
        private float currentAngle;

        private Vector2 desiredDir;
        private float desiredSpeed;
        private SpriteRenderer spriteRenderer;

        protected override void OnFishStart()
        {
            if (visualRoot == null) visualRoot = transform;
            if (shieldPivot == null) shieldPivot = visualRoot;
            if (hookTrigger != null) hookTrigger.isTrigger = true;
            
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }
        }

        protected override void OnFishUpdate()
        {
            float dist = playerTransform ? Vector2.Distance(transform.position, playerTransform.position) : Mathf.Infinity;
            aggro = !isHooked && dist <= detectRange;

            UpdateBodySway();
        }

        protected override void OnFishFixedUpdate()
        {
            if (aggro && playerTransform)
            {
                desiredDir = (playerTransform.position - transform.position);
                if (desiredDir.sqrMagnitude > 1e-6f) desiredDir.Normalize();
                desiredSpeed = maxSpeedChase;
            }
            else
            {
                tPerlin += Time.fixedDeltaTime * 0.5f;
                float dx = Mathf.PerlinNoise(tPerlin, 0f) - 0.5f;
                float dy = Mathf.PerlinNoise(0f, tPerlin) - 0.5f;
                desiredDir = new Vector2(dx, dy);
                if (desiredDir.sqrMagnitude > 1e-6f) desiredDir.Normalize();
                desiredSpeed = maxSpeedWander;
            }

            Vector2 targetVel = desiredDir * desiredSpeed;
            rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, targetVel, acceleration * Time.fixedDeltaTime);

            if (rb.linearVelocity.sqrMagnitude > 1e-6f && spriteRenderer != null)
            {
                float ang = Mathf.Atan2(rb.linearVelocity.y, rb.linearVelocity.x) * Mathf.Rad2Deg;
                Quaternion targetRot = Quaternion.Euler(0, 0, ang);
                transform.rotation = Quaternion.Lerp(transform.rotation, targetRot, 1f - Mathf.Exp(-turnResponsiveness * Time.fixedDeltaTime));
                
                // Flip sprite based on rotation angle using SpriteRenderer.flipX/flipY
                float normalizedAngle = Mathf.Repeat(ang + 180f, 360f) - 180f;
                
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

        private void UpdateBodySway()
        {
            if (visualRoot == null) return;
            float freq = aggro ? swayFreqNear : swayFreqFar;
            float angAmp = aggro ? swayAngleNear : swayAngleFar;
            float speed01 = Mathf.Clamp01(rb ? rb.linearVelocity.magnitude / maxSpeedChase : 0f);
            angAmp += angAmp * swaySpeedInfluence * speed01;
            swayTime += Time.deltaTime * freq * Mathf.PI * 2f;
            float phase = Mathf.Sin(swayTime);
            targetAngle = phase * angAmp;
            float lerp = 1f - Mathf.Exp(-swaySmooth * Time.deltaTime);
            currentAngle = Mathf.LerpAngle(currentAngle, targetAngle, lerp);
            visualRoot.localRotation = Quaternion.Euler(0f, 0f, currentAngle);
        }

        private void OnCollisionEnter2D(Collision2D c)
        {
            if (c.collider.CompareTag(playerTag))
            {
                var p = c.collider.GetComponent<PlayerController>();
                if (p != null && !p.isInvincible)
                {
                    Vector2 dir = (c.collider.transform.position - transform.position).normalized;
                    p.OnHit(dir * contactKnockback);
                    p.gameObject.SendMessage("TakeDamage", contactDamage, SendMessageOptions.DontRequireReceiver);
                }
                return;
            }

            if (c.collider.CompareTag(hookTag))
            {
                if (IsFromShieldSide(c.collider.transform.position))
                {
                    BounceHook(c.rigidbody);
                }
                else
                {
                    GetHooked();
                    c.collider.gameObject.SendMessage("OnHookedFish", this, SendMessageOptions.DontRequireReceiver);
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag(hookTag)) return;
            if (IsFromShieldSide(other.transform.position))
            {
                BounceHook(other.attachedRigidbody);
            }
            else
            {
                GetHooked();
                other.gameObject.SendMessage("OnHookedFish", this, SendMessageOptions.DontRequireReceiver);
            }
        }

        private bool IsFromShieldSide(Vector3 worldPos)
        {
            Vector2 toHook = (worldPos - transform.position).normalized;
            Vector2 shieldDir = shieldPivot.right.normalized;
            float ang = Vector2.Angle(shieldDir, toHook);
            return ang <= blockHalfAngle;
        }

        private void BounceHook(Rigidbody2D hookRb)
        {
            if (hookRb == null) return;
            Vector2 n = shieldPivot.right.normalized;
            Vector2 v = hookRb.linearVelocity;
            Vector2 r = Vector2.Reflect(v, n) * bounceReflectMultiplier;
            hookRb.linearVelocity = r;
            hookRb.AddForce(n * bounceForce, ForceMode2D.Impulse);
            hookRb.gameObject.SendMessage("OnShieldBounce", SendMessageOptions.DontRequireReceiver);
        }
    }
}
