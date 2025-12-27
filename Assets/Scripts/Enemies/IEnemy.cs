using System;
using UnityEngine;
public interface IEnemy
{
    void GetHooked();
    Transform GetTransform();
    void OnDeath();
    float GetReelTime();

    float GetCurrentHealth();
    float GetMaxHealth();
    void Release(float reelProgress); // reelProgress: 0~1, how much reel time has elapsed

    // Event fired when health changes
    event Action<float> OnHealthChanged;
}