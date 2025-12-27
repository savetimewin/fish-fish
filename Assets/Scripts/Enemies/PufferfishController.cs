using System;
using System.Collections;
using Player;
using UnityEngine;

namespace Enemies
{
    /// <summary>
    /// Fish that puffs up when player approaches, creating a poison aura.
    /// </summary>
    public class PufferfishController : BaseFishController
    {
        [Header("Pufferfish Settings")]
        public float moveSpeed = 1f;
        public float detectionRange = 3f;        // Player detection range
        public float puffedScale = 2.5f;         // Scale when puffed up
        public float normalScale = 1f;           // Normal scale
        public float puffedSpeed = 0.5f;         // Speed when puffed up
        public float normalSpeed = 1.5f;         // Normal speed
        public float deflateTime = 3f;           // Time to deflate
        private bool isPuffed = false;           // Is puffed up
        private float deflateTimer = 0f;         // Deflate timer
        private Coroutine deflateCoroutine;      // Deflate coroutine reference

		[Header("Poison Aura Settings")]
		public float auraRadiusBase = 1.2f;      // Base radius to scale with puff
		public float auraPushForce = 40f;        // Continuous outward force applied to player
		public int auraCircleSegments = 64;      // Visual ring smoothness
		public Color auraColor = new Color(0f, 1f, 0f, 0.25f); // Transparent green
		private CircleCollider2D auraTrigger;    // Trigger collider for aura repel (child)
		private GameObject auraTriggerObject;    // Child GameObject holding the aura trigger
		private LineRenderer auraRing;           // Visual ring renderer
		public float auraDamageCooldown = 1.2f;  // Damage interval while inside aura
		private float lastAuraDamageTime = -999f; // Last time damage was applied
		private SpriteRenderer auraFill;         // Filled visual for aura

        protected override void OnFishStart()
        {
            coinReward = 8;
            // Ensure main collider remains non-trigger for normal collisions/catching
            var mainCollider = GetComponent<Collider2D>();
            if (mainCollider != null) mainCollider.isTrigger = false;

            // Setup poison aura trigger on a dedicated child object
            auraTriggerObject = new GameObject("PoisonAuraTrigger");
            auraTriggerObject.transform.SetParent(transform);
            auraTriggerObject.transform.localPosition = Vector3.zero;
            auraTrigger = auraTriggerObject.AddComponent<CircleCollider2D>();
            auraTrigger.isTrigger = true;
            auraTrigger.enabled = false;

            // Setup visual ring
            auraRing = GetComponent<LineRenderer>();
            if (auraRing == null)
            {
                auraRing = gameObject.AddComponent<LineRenderer>();
            }
            auraRing.useWorldSpace = false;
            auraRing.loop = true;
            auraRing.positionCount = auraCircleSegments;
            auraRing.startWidth = 0.06f;
            auraRing.endWidth = 0.06f;
            auraRing.material = new Material(Shader.Find("Sprites/Default"));
            auraRing.startColor = auraColor;
            auraRing.endColor = auraColor;
            auraRing.enabled = false;

            // Setup filled aura sprite (generated circle texture)
            GameObject fillObj = new GameObject("PoisonAuraFill");
            fillObj.transform.SetParent(transform);
            fillObj.transform.localPosition = Vector3.zero;
            auraFill = fillObj.AddComponent<SpriteRenderer>();
            auraFill.material = new Material(Shader.Find("Sprites/Default"));
            auraFill.color = new Color(0f, 1f, 0f, 0.18f);
            auraFill.sortingOrder = -1;
            auraFill.sprite = GenerateFilledCircleSprite(128);
            auraFill.enabled = false;

            // Pufferfish initialization
            transform.localScale = Vector3.one * normalScale;
            moveSpeed = normalSpeed;
        }

        protected override void OnFishUpdate()
        {
            // Pufferfish puff up/deflate logic
            if (playerTransform != null)
            {
                float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);

                if (distanceToPlayer <= detectionRange)
                {
                    // Instantly puff up when player approaches
                    if (!isPuffed)
                    {
                        PuffUp();
                    }
                    deflateTimer = 0f; // Reset timer

                    // Stop deflate coroutine if running
                    if (deflateCoroutine != null)
                    {
                        StopCoroutine(deflateCoroutine);
                        deflateCoroutine = null;
                    }
                }
                else
                {
                    // Start timer when player moves away
                    if (isPuffed)
                    {
                        deflateTimer += Time.deltaTime;
                        if (deflateTimer >= deflateTime)
                        {
                            Deflate();
                        }
                    }
                }
            }
        }

        protected override void OnFishFixedUpdate()
        {
            Vector2 direction = (playerTransform.position - transform.position).normalized;
            rb.linearVelocity = direction * moveSpeed;
        }

		private void OnTriggerStay2D(Collider2D other)
		{
			if (!isPuffed) return;
			if (!other.CompareTag("Player")) return;

			// Repel player without dealing damage
			var playerRb = other.attachedRigidbody;
			if (playerRb != null)
			{
				Vector2 away = (other.transform.position - transform.position).normalized;
				playerRb.AddForce(away * auraPushForce, ForceMode2D.Force);
			}

			var pc = other.GetComponent<PlayerController>();
			if (pc != null && !pc.isInvincible && Time.time - lastAuraDamageTime >= auraDamageCooldown)
			{
				Vector2 awayDir = (other.transform.position - transform.position).normalized;
				pc.OnHit(awayDir * 5f);
				lastAuraDamageTime = Time.time;
			}
		}


        private void PuffUp()
        {
            isPuffed = true;
            transform.localScale = Vector3.one * puffedScale;
            moveSpeed = puffedSpeed;

			// Enable aura collider and visual ring sized to puff
			float auraRadius = auraRadiusBase * puffedScale;
			auraTrigger.enabled = true;
			UpdateAuraSize(auraRadius);
			auraRing.enabled = true;

			// Enable filled sprite
			if (auraFill != null)
			{
				auraFill.enabled = true;
			}
        }

        private void Deflate()
        {
            isPuffed = false;
            deflateCoroutine = StartCoroutine(DeflateCoroutine());
        }

        private IEnumerator DeflateCoroutine()
        {
            float elapsedTime = 0f;
            Vector3 startScale = transform.localScale;
            Vector3 targetScale = Vector3.one * normalScale;
            float startSpeed = moveSpeed;
            float targetSpeed = normalSpeed;
            
            // Calculate starting and ending aura radius
            float startAuraRadius = auraRadiusBase * startScale.x;
            float targetAuraRadius = auraRadiusBase * normalScale;

            while (elapsedTime < deflateTime)
            {
                elapsedTime += Time.deltaTime;
                float progress = elapsedTime / deflateTime;
                
                // Gradually change size and speed
                Vector3 currentScale = Vector3.Lerp(startScale, targetScale, progress);
                transform.localScale = currentScale;
                moveSpeed = Mathf.Lerp(startSpeed, targetSpeed, progress);
                
                // Update aura size proportionally to fish scale
                float currentAuraRadius = Mathf.Lerp(startAuraRadius, targetAuraRadius, progress);
                UpdateAuraSize(currentAuraRadius);
                
                yield return null;
            }

            // Set final values
            transform.localScale = targetScale;
            moveSpeed = targetSpeed;
            
            // Disable aura completely when fully deflated
            auraTrigger.enabled = false;
            auraRing.enabled = false;
            if (auraFill != null) auraFill.enabled = false;
            
            deflateCoroutine = null;
        }

		private void UpdateAuraRing(float radius)
		{
			if (auraRing == null) return;
			if (auraRing.positionCount != auraCircleSegments)
			{
				auraRing.positionCount = auraCircleSegments;
			}
			for (int i = 0; i < auraCircleSegments; i++)
			{
				float angle = (float)i / auraCircleSegments * Mathf.PI * 2f;
				Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
				auraRing.SetPosition(i, pos);
			}
		}

		private void UpdateAuraSize(float radius)
		{
			// Update trigger collider radius
			if (auraTrigger != null)
			{
				auraTrigger.radius = radius;
			}
			
			// Update visual ring
			UpdateAuraRing(radius);
			
			// Update filled sprite scale
			if (auraFill != null && auraFill.sprite != null)
			{
				float desiredDiameter = radius * 2f;
				float spriteDiameterUnits = auraFill.sprite.bounds.size.x;
				float scale = desiredDiameter / spriteDiameterUnits;
				auraFill.transform.localScale = new Vector3(scale, scale, 1f);
			}
		}

		private Sprite GenerateFilledCircleSprite(int size)
		{
			Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
			tex.wrapMode = TextureWrapMode.Clamp;
			Color clear = new Color(0, 0, 0, 0);
			Color white = Color.white;
			float r = size * 0.5f - 0.5f;
			Vector2 c = new Vector2(r, r);
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float d = Vector2.Distance(new Vector2(x, y), c);
					tex.SetPixel(x, y, d <= r ? white : clear);
				}
			}
			tex.Apply();
			Rect rect = new Rect(0, 0, size, size);
			Vector2 pivot = new Vector2(0.5f, 0.5f);
			Sprite sprite = Sprite.Create(tex, rect, pivot, 100f);
			return sprite;
		}
    }
}