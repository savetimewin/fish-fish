using System;
using System.Collections;
using Player;
using UnityEngine;

public class Bobber : MonoBehaviour
{
    public float maxTravelDistance = 8f;
    public float slowDownRate = 2f;
    public float lingerDuration = 0.8f;
    public bool fishHooked;
    public Action onDestroyed;
    private PlayerController player;
    private Rigidbody2D rb;
    private bool slowingDown;
    private Vector2 startPos;

    public void Initialize(PlayerController playerController, float castRange)
    {
        rb = GetComponent<Rigidbody2D>();
        startPos = transform.position;
        player = playerController;
        player.StartLine(transform);

        maxTravelDistance = castRange;
    }

    private void FixedUpdate()
    {
        if (slowingDown || fishHooked) return;

        var distance = Vector2.Distance(startPos, transform.position);

        // 목표 거리에 도달하면 즉시 정지
        if (distance >= maxTravelDistance)
        {
            // 정확히 목표 지점에 위치시키기
            Vector2 direction = ((Vector2)transform.position - startPos).normalized;
            if (direction.sqrMagnitude < 0.01f)
            {
                direction = Vector2.right; // 기본 방향
            }
            transform.position = startPos + direction * maxTravelDistance;
            
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }
            
            StartCoroutine(SlowDownAndLinger());
        }
    }

    private void OnDestroy()
    {
        onDestroyed?.Invoke();
        if (!fishHooked) { player.StopLine(); }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        IEnemy fish = other.GetComponent<IEnemy>();
        if (fish != null)
        {
            fishHooked = true;

            rb.linearVelocity = Vector2.zero;

            Transform fishTransform = fish.GetTransform();
            player.StartLine(fishTransform);
            player.StartReelUI(fish.GetCurrentHealth(), fishTransform, fish);
            fish.GetHooked();

            Destroy(gameObject);
        }
    }

    private IEnumerator SlowDownAndLinger()
    {
        slowingDown = true;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        // 목표 지점에 도달했을 때 물고기가 있는지 확인
        // 물고기가 없으면 즉시 취소 (lingerDuration 없이)
        bool hasFishNearby = false;
        Collider2D[] nearbyColliders = Physics2D.OverlapCircleAll(transform.position, 0.5f);
        foreach (var collider in nearbyColliders)
        {
            if (collider.GetComponent<IEnemy>() != null)
            {
                hasFishNearby = true;
                break;
            }
        }

        if (!hasFishNearby)
        {
            // 물고기가 없으면 즉시 취소
            yield return new WaitForSeconds(0.1f); // 매우 짧은 대기 (시각적 피드백용)
            Destroy(gameObject);
        }
        else
        {
            // 물고기가 있으면 잠시 대기 (물고기가 트리거에 들어올 시간을 줌)
            yield return new WaitForSeconds(lingerDuration);
            Destroy(gameObject);
        }
    }
}