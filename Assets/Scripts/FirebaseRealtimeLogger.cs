using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Text;
using System;

[Serializable]
public class LogEvent
{
    public string playerId;
    public string sessionId;
    public string eventName;
    public string timestamp;
}

[Serializable]
public class MapEvent : LogEvent
{
    public string mapName;
}

[Serializable]
public class FishEvent : LogEvent
{
    public string fishName;
    public int currentHealth;
    public int monsterId;
}

[Serializable]
public class CoinEvent : LogEvent
{
    public int coinValue;
    public int totalCoins;
    public string fishName;
    public int monsterId;
}

[Serializable]
public class StageEvent : LogEvent
{
    public int stage;
    public int level;
    public int totalRooms;
}

[Serializable]
public class SessionEvent : LogEvent
{
    public string action;
}

[Serializable]
public class PortalChoiceEvent : LogEvent
{
    public string portalType;
}

public class FirebaseRealtimeLogger : MonoBehaviour
{
    private const string DB_URL = "https://behind-the-scenes-f1a6a-default-rtdb.firebaseio.com/analytics/";

    public static void LogMapEvent(string action, string mapName)
    {
        string key = "map_" + action.ToLower();

        MapEvent data = new MapEvent
        {
            playerId = PlayerID.Get(),
            sessionId = SessionID.Get(),
            eventName = action,
            mapName = mapName,
            timestamp = DateTime.UtcNow.ToString("o")
        };

        SendLogRequest(key, data);
    }

    public static void LogFishEvent(string action, string fishType, int currentHealth = -1, int monsterId = -1)
    {
        string key = "fish_" + action.ToLower();
        
        FishEvent data = new FishEvent
        {
            playerId = PlayerID.Get(),
            sessionId = SessionID.Get(),
            eventName = action,
            fishName = fishType,
            currentHealth = currentHealth,
            monsterId = monsterId,
            timestamp = DateTime.UtcNow.ToString("o")
        };
        
        Debug.Log($"[FirebaseRealtimeLogger] LogFishEvent - fishType: {fishType}, currentHealth: {currentHealth}, monsterId: {monsterId}");
        SendLogRequest(key, data);
    }

    public static void LogCoinEvent(int coinValue, int totalCoins, string fishName = null, int monsterId = -1)
    {
        string key = "coin_collect";
        
        CoinEvent data = new CoinEvent
        {
            playerId = PlayerID.Get(),
            sessionId = SessionID.Get(),
            eventName = "collect",
            coinValue = coinValue,
            totalCoins = totalCoins,
            fishName = fishName,
            monsterId = monsterId,
            timestamp = DateTime.UtcNow.ToString("o")
        };

        SendLogRequest(key, data);
    }

    public static void LogStageEvent(int stage, int level, int totalRooms)
    {
        string key = "stage_progress";
        
        StageEvent data = new StageEvent
        {
            playerId = PlayerID.Get(),
            sessionId = SessionID.Get(),
            eventName = "progress",
            stage = stage,
            level = level,
            totalRooms = totalRooms,
            timestamp = DateTime.UtcNow.ToString("o")
        };

        SendLogRequest(key, data);
    }

    public static void LogSessionEvent(string action)
    {
        string key = "session_" + action.ToLower();
        
        SessionEvent data = new SessionEvent
        {
            playerId = PlayerID.Get(),
            sessionId = SessionID.Get(),
            eventName = action,
            action = action,
            timestamp = DateTime.UtcNow.ToString("o")
        };

        SendLogRequest(key, data);
    }

    public static void LogPortalChoiceEvent(string portalType)
    {
        string key = "portal_choice";
        
        PortalChoiceEvent data = new PortalChoiceEvent
        {
            playerId = PlayerID.Get(),
            sessionId = SessionID.Get(),
            eventName = "choice",
            portalType = portalType,
            timestamp = DateTime.UtcNow.ToString("o")
        };

        SendLogRequest(key, data);
    }

    public static void SendLogRequest(string key, LogEvent data)
    {
        string jsonData = JsonUtility.ToJson(data);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
        UnityWebRequest request = new UnityWebRequest(DB_URL + key + ".json", "POST");
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        var operation = request.SendWebRequest();
        operation.completed += (asyncOp) =>
        {
            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("[FirebaseRealtimeLogger] Log sent successfully: " + jsonData);
            }
            else
            {
                Debug.LogError("[FirebaseRealtimeLogger] Error sending log: " + request.error);
            }
            request.Dispose();
        };

        GoogleSheetsLogger.SendToSheets(key, data);
    }
}
