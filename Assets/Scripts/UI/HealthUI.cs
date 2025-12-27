using Player;
using UnityEngine;
using System.Collections.Generic;
using System.Linq; // List.Clear()를 사용할 것이므로 using System.Linq;를 포함합니다.

public class HealthUI : MonoBehaviour
{
    public Transform maxHeartsParent; 
    public Transform remainHeartsParent; 
    
    public GameObject maxHeartPrefab; 
    public GameObject remainHeartPrefab;
    
    public PlayerController playerController;

    private readonly List<GameObject> currentMaxHearts = new List<GameObject>();
    private readonly List<GameObject> currentRemainHearts = new List<GameObject>();

    private int lastMaxHealth = -1; 

    void Update()
    {
        if (!playerController) 
        {
            return;
        }
        if (!maxHeartPrefab) 
        {
            return;
        }
        if (!remainHeartPrefab ) 
        {
            return;
        }
        if (!maxHeartsParent) 
        {
            return;
        }
        if (!remainHeartsParent) 
        {
            return;
        }

        var currentHealth = playerController.health;
        var maxHealth = playerController.maxHealth;

        if (maxHealth != lastMaxHealth)
        {
            UpdateHeartCount(maxHealth);
            lastMaxHealth = maxHealth;
        }

        UpdateRemainingHearts(currentHealth);

        if (currentHealth > maxHealth)
        {
            playerController.health = maxHealth;
        }
        else if (currentHealth < 0)
        {
            playerController.health = 0;
        }
    }

    private void UpdateHeartCount(int newMaxHealth)
    {
        while (currentMaxHearts.Count < newMaxHealth)
        {
            var newHeart = Instantiate(maxHeartPrefab, maxHeartsParent);
            currentMaxHearts.Add(newHeart);
        }

        while (currentMaxHearts.Count > newMaxHealth)
        {
            var lastIndex = currentMaxHearts.Count - 1;
            Destroy(currentMaxHearts[lastIndex]);
            currentMaxHearts.RemoveAt(lastIndex);
        }
        
        while (currentRemainHearts.Count < newMaxHealth)
        {
            var newHeart = Instantiate(remainHeartPrefab, remainHeartsParent);
            currentRemainHearts.Add(newHeart);
        }

        while (currentRemainHearts.Count > newMaxHealth)
        {
            var lastIndex = currentRemainHearts.Count - 1;
            Destroy(currentRemainHearts[lastIndex]);
            currentRemainHearts.RemoveAt(lastIndex);
        }
    }

    private void UpdateRemainingHearts(int currentHealth)
    {
        for (var i = 0; i < currentRemainHearts.Count; i++)
        {
            var shouldBeActive = i < currentHealth;
            currentRemainHearts[i].SetActive(shouldBeActive);
        }
    }
}