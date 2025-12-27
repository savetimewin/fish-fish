using System;
using UnityEngine;
using Player;

public class HeartCollectableController : MonoBehaviour
{
    private Action collectedCallback;
    private bool hasBeenCollected = false; // Prevent multiple collections

    public void RegisterOnCollectedCallback(Action callback)
    {
        collectedCallback += callback;
    }

    private void OnTriggerEnter2D(Collider2D collider)
    {
        if (hasBeenCollected)
        {
            return; // Already collected, ignore
        }
        
        if (collider.CompareTag("Player"))
        {
            var playerController = collider.GetComponent<PlayerController>();

            if (playerController == null)
            {
                return;
            }

            hasBeenCollected = true; // Mark as collected immediately
            
            playerController.Heal(1);
            Debug.Log($"[HeartCollectableController] Healed player by 1. Current health: {playerController.health}/{playerController.maxHealth}");
            
            collectedCallback?.Invoke();
            collectedCallback = null;
            Destroy(gameObject);
        }
    }
}
