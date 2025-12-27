using System;
using UnityEngine;
using UnityEngine.UI;

namespace Enemies
{
    public class FishHpUi:MonoBehaviour
    {
        private IEnemy fish;
        private Slider hpSlider;

        private void Start()
        {
            hpSlider = GetComponent<Slider>();
            fish = GetComponentInParent<IEnemy>();
            if (fish == null)
            {
                Debug.LogError("[Fish HP UI] Fish not found!");
                return;
            }

            float initialHealth = fish.GetCurrentHealth();

            // Set max value and initial value
            hpSlider.maxValue = initialHealth;
            hpSlider.minValue = 0;
            hpSlider.value = initialHealth;

            // Subscribe to health changed event
            fish.OnHealthChanged += OnFishHealthChanged;
            Debug.Log($"[Fish HP UI] Subscribed to {fish.GetTransform().gameObject.name}, Initial HP: {initialHealth}, Slider range: {hpSlider.minValue}-{hpSlider.maxValue}");
        }

        private void OnDestroy()
        {
            // Unsubscribe from event to prevent memory leaks
            if (fish != null)
            {
                fish.OnHealthChanged -= OnFishHealthChanged;
                Debug.Log("[Fish HP UI] Unsubscribed from health event");
            }
        }

        private void OnFishHealthChanged(float newHealth)
        {
            Debug.Log($"[Fish HP UI] Health changed to: {newHealth}");
            hpSlider.value = newHealth;
        }
    }
}