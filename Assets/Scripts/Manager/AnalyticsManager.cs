using UnityEngine;
using System.Collections;

public class AnalyticsManager : MonoBehaviour
{
    public static AnalyticsManager Instance;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // persist across scenes
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        // Log session start when AnalyticsManager is initialized
        LogSessionStartEvent();
    }

    public void LogMapEntryEvent(string playerId, string mapType)
    {
        FirebaseRealtimeLogger.LogMapEvent("enter", mapType);
    }

    public void LogMapExitEvent(string playerId, string mapType)
    {
        FirebaseRealtimeLogger.LogMapEvent("exit", mapType);
    }

    public void LogFishHitEvent(string playerId, string fishType, int currentHealth = -1, int monsterId = -1)
    {
        FirebaseRealtimeLogger.LogFishEvent("collide", fishType, currentHealth, monsterId);
    }

    public void LogCoinCollectEvent(int coinValue, int totalCoins, string fishName = null, int monsterId = -1)
    {
        FirebaseRealtimeLogger.LogCoinEvent(coinValue, totalCoins, fishName, monsterId);
    }

    public void LogStageProgressEvent(int stage, int level, int totalRooms)
    {
        FirebaseRealtimeLogger.LogStageEvent(stage, level, totalRooms);
    }

    public void LogSessionStartEvent()
    {
        FirebaseRealtimeLogger.LogSessionEvent("start");
    }

    public void LogSessionEndEvent()
    {
        FirebaseRealtimeLogger.LogSessionEvent("end");
    }

    public void LogPortalChoiceEvent(string portalType)
    {
        FirebaseRealtimeLogger.LogPortalChoiceEvent(portalType);
    }
}
