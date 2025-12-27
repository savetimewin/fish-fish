using UnityEngine;
using Player;

namespace Traps
{
    public class SlowTrapController : MonoBehaviour
    {
        [Header("Slow Trap Settings")]
        public float slowMultiplier = 0.5f;  // 속도 배율 (0.5 = 50% 느려짐)
        public Color trapColor = new Color(128f/255f, 87f/255f, 249f/255f, 180f/255f); // 보라색 (#8057F9)

        private void Start()
        {
            // Ensure collider is trigger
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }

            // Setup visual appearance
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.color = trapColor;
                // Use basic unlit material to ensure visibility
                sr.material = new Material(Shader.Find("Sprites/Default"));
                // Ensure it renders on top
                sr.sortingOrder = 5;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                var player = other.GetComponent<PlayerController>();
                if (player != null)
                {
                    // Apply slow effect
                    player.moveSpeed *= slowMultiplier;
                    Debug.Log($"Player entered slow trap! Speed reduced to {player.moveSpeed}");
                }
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                var player = other.GetComponent<PlayerController>();
                if (player != null)
                {
                    // Remove slow effect
                    player.moveSpeed /= slowMultiplier;
                    Debug.Log($"Player exited slow trap! Speed restored to {player.moveSpeed}");
                }
            }
        }
    }
}

