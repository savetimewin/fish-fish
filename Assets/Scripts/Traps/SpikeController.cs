using UnityEngine;
using Player;

public class SpikeController : MonoBehaviour
{
    private PlayerController playerController;
    private float knockbackForce = 30f;

    // needs analytics
    private void OnTriggerEnter2D(Collider2D collider)
    {
        if (collider.CompareTag("Player"))
        {
            var player = collider.GetComponent<PlayerController>();

            Vector2 direction = (collider.transform.position - transform.position).normalized;

            Vector2 knockback = direction * knockbackForce;

            player.OnHit(knockback);
        }
    }
}
