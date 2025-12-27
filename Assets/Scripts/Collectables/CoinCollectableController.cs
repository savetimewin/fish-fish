using System;
using UnityEngine;
using Player;
using Manager;

public class CoinCollectableController : MonoBehaviour
{
    [SerializeField] private int coinValue = 3;
    private Action collectedCallback;
    private bool hasBeenCollected = false; // Prevent multiple collections

    public void RegisterOnCollectedCallback(Action callback)
    {
        collectedCallback += callback;
    }
    
    public void SetCoinValue(int value)
    {
        coinValue = value;
    }

    private void OnTriggerEnter2D(Collider2D collider)
    {
        if (hasBeenCollected)
        {
            return; // Already collected, ignore
        }
        
        if (!collider.CompareTag("Player"))
        {
            return;
        }

        var playerController = collider.GetComponent<PlayerController>();

        if (playerController == null)
        {
            return;
        }

        hasBeenCollected = true; // Mark as collected immediately

        // Notify RoomController that this coin is being collected
        var roomController = FindFirstObjectByType<RoomController>();
        if (roomController != null)
        {
            roomController.UnregisterCoin(this);
        }

        int newCoinTotal = playerController.coins + coinValue;
        playerController.SetCoins(newCoinTotal);
        
        Debug.Log($"[CoinCollectableController] Collected {coinValue} coins. Total: {newCoinTotal}");

        // Log coin collection event
        if (AnalyticsManager.Instance != null)
        {
            AnalyticsManager.Instance.LogCoinCollectEvent(coinValue, newCoinTotal);
        }

        collectedCallback?.Invoke();
        collectedCallback = null;

        Destroy(gameObject);
    }
}
