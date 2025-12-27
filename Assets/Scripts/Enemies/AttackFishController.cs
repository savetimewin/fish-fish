using System;
using System.Collections;
using UnityEngine;
using Unity.VisualScripting;

namespace Enemies
{
    /// <summary>
    /// Fish with sword attack ability, wander/chase AI, and body sway animation.
    /// </summary>
    public class AttackFishController : BaseFishController
    {
        [Header("Attack Fish Settings")]
        public Transform visualRoot;
        public Transform weaponPivot;
        public Transform swordTip;

        public float detectRange = 6f;
        public float wanderSpeed = 1.4f;
        public float chaseSpeed = 3.6f;

        public float attackInterval = 4f;
        public float attackDuration = 1.5f;
        public float swordRange = 2f;
        public float swordKnockback = 25f;
        public float swordDamage = 2f;
        public float swordSwingSpeed = 8f;
        public float swordAngleRange = 60f;

        public GameObject swordTrailPrefab;

        public float swayAngleFar = 5f;
        public float swayFreqFar = 1.2f;
        public float swayAngleNear = 10f;
        public float swayFreqNear = 2.6f;
        public float swaySpeedInfluence = 0.6f;
        public float swaySmooth = 14f;

        private bool _aggro;
        private float _tPerlin;
        private float _swayTime;
        private float _targetAngle;
        private float _currentAngle;
        private float _weaponPivotBaseZ;
        private GameObject _swordTrail;
        private bool _isAttacking;
        private float _attackTimer;
        private Coroutine _attackCo;
        private SpriteRenderer spriteRenderer;

        protected override void OnFishStart()
        {
            if (visualRoot == null) visualRoot = transform;
            if (weaponPivot == null) weaponPivot = visualRoot;
            if (swordTip == null) swordTip = weaponPivot;
            _weaponPivotBaseZ = 0f;
            
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }
            
            if (swordTrailPrefab != null)
            {
                _swordTrail = Instantiate(swordTrailPrefab, weaponPivot);
                _swordTrail.SetActive(false);
            }
        }

        protected override void OnFishUpdate()
        {
            if (!isHooked)
            {
                float dist = playerTransform ? Vector2.Distance(transform.position, playerTransform.position) : Mathf.Infinity;
                _aggro = dist <= detectRange;
                _attackTimer += Time.deltaTime;
                if (_attackTimer >= attackInterval && !_isAttacking) StartAttack();
            }

            UpdateBodySway();
        }

        protected override void OnFishFixedUpdate()
        {
            if (_isAttacking) { rb.linearVelocity = Vector2.zero; return; }

            if (_aggro && playerTransform)
            {
                Vector2 d = (playerTransform.position - transform.position).normalized;
                rb.linearVelocity = d * chaseSpeed;
            }
            else
            {
                _tPerlin += Time.fixedDeltaTime * 0.6f;
                float dx = Mathf.PerlinNoise(_tPerlin, 0f) - 0.5f;
                float dy = Mathf.PerlinNoise(0f, _tPerlin) - 0.5f;
                Vector2 dir = new Vector2(dx, dy);
                if (dir.sqrMagnitude > 1e-4f) dir.Normalize();
                rb.linearVelocity = dir * wanderSpeed;
            }

            if (rb.linearVelocity.sqrMagnitude > 0.0001f && spriteRenderer != null)
            {
                float ang = Mathf.Atan2(rb.linearVelocity.y, rb.linearVelocity.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0, 0, ang);
                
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

            float freq = _aggro ? swayFreqNear : swayFreqFar;
            float angAmp = _aggro ? swayAngleNear : swayAngleFar;

            float speed01 = Mathf.Clamp01(rb ? rb.linearVelocity.magnitude / chaseSpeed : 0f);
            angAmp += angAmp * swaySpeedInfluence * speed01;

            _swayTime += Time.deltaTime * freq * Mathf.PI * 2f;
            float phase = Mathf.Sin(_swayTime);

            _targetAngle = phase * angAmp;
            float lerp = 1f - Mathf.Exp(-swaySmooth * Time.deltaTime);
            _currentAngle = Mathf.LerpAngle(_currentAngle, _targetAngle, lerp);
            visualRoot.localRotation = Quaternion.Euler(0f, 0f, _currentAngle);
        }

        private void StartAttack()
        {
            if (_isAttacking) return;
            _isAttacking = true;
            _attackTimer = 0f;
            rb.linearVelocity = Vector2.zero;
            _attackCo = StartCoroutine(SwordAttackRoutine());
        }

        private IEnumerator SwordAttackRoutine()
        {
            yield return new WaitForSeconds(0.2f);
            float t = 0f;
            float startLocalZ = _weaponPivotBaseZ;
            if (_swordTrail != null) _swordTrail.SetActive(true);
            while (t < attackDuration)
            {
                t += Time.deltaTime;
                float a = Mathf.Sin(t * swordSwingSpeed) * swordAngleRange;
                weaponPivot.localRotation = Quaternion.Euler(0, 0, startLocalZ + a);
                CheckSwordHit();
                yield return null;
            }
            if (_swordTrail != null) _swordTrail.SetActive(false);
            weaponPivot.localRotation = Quaternion.Euler(0, 0, startLocalZ);
            _isAttacking = false;
        }

        private void CheckSwordHit()
        {
            if (!playerTransform || !swordTip) return;
            float d = Vector2.Distance(swordTip.position, playerTransform.position);
            if (d <= swordRange && playerController != null && !playerController.isInvincible)
            {
                Vector2 dir = (playerTransform.position - swordTip.position).normalized;
                Vector2 knock = dir * swordKnockback;
                playerController.OnHit(knock);
            }
        }

        public override void GetHooked()
        {
            base.GetHooked();
            if (_isAttacking)
            {
                _isAttacking = false;
                if (_attackCo != null) StopCoroutine(_attackCo);
                if (_swordTrail != null) _swordTrail.SetActive(false);
            }
        }

        protected override void OnFishDeath()
        {
            if (_attackCo != null) StopCoroutine(_attackCo);
        }

        private void OnDrawGizmosSelected()
        {
            if (swordTip != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(swordTip.position, swordRange);
            }
        }
    }
}
