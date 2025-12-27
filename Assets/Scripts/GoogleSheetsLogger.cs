using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System;

public class GoogleSheetsLogger : MonoBehaviour
{
    [Header("Google Sheets Settings")]
    [SerializeField] private string webAppUrl = "https://script.google.com/macros/s/AKfycbzFX3ZfoPSwMYciFkNacLg-oCMCfRJh5JV4_y-MIQRZwczm0sxLO6AXEuLN7wxFYZDP/exec";
    
    [Header("Rate Limiting")]
    [SerializeField] private float minRequestInterval = 0.5f; // 최소 요청 간격 (초)
    [SerializeField] private int maxRetries = 3; // 최대 재시도 횟수
    [SerializeField] private float retryDelay = 2f; // 재시도 대기 시간 (초)
    
    private static GoogleSheetsLogger instance;
    private static string cachedWebAppUrl;
    
    private Queue<QueuedRequest> requestQueue = new Queue<QueuedRequest>();
    private bool isProcessingQueue = false;
    private float lastRequestTime = 0f;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            cachedWebAppUrl = webAppUrl;
            DontDestroyOnLoad(gameObject);
            Debug.Log($"[GoogleSheetsLogger] Initialized with URL: {webAppUrl}");
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    public static void SetWebAppUrl(string url)
    {
        cachedWebAppUrl = url;
        Debug.Log($"[GoogleSheetsLogger] Web App URL updated: {url}");
    }

    public static void SendToSheets(string eventType, LogEvent data)
    {
        if (instance == null)
        {
            EnsureInstance();
        }

        string urlToUse = cachedWebAppUrl;
        if (string.IsNullOrEmpty(urlToUse))
        {
            if (instance != null)
            {
                urlToUse = instance.webAppUrl;
                cachedWebAppUrl = urlToUse;
            }
            else
            {
                Debug.LogWarning("[GoogleSheetsLogger] Instance not ready yet, URL may not be initialized.");
            }
        }

        if (string.IsNullOrEmpty(urlToUse) || urlToUse.Contains("YOUR_APPS_SCRIPT"))
        {
            Debug.LogWarning("[GoogleSheetsLogger] Web App URL not configured. Skipping Sheets upload.");
            Debug.LogWarning("[GoogleSheetsLogger] Please add GoogleSheetsLogger component to a GameObject in the scene, or call SetWebAppUrl() with your Apps Script URL.");
            return;
        }

        // 요청을 큐에 추가
        QueuedRequest queuedRequest = new QueuedRequest
        {
            eventType = eventType,
            data = data,
            url = urlToUse,
            retryCount = 0
        };
        
        instance.requestQueue.Enqueue(queuedRequest);
        
        // 큐 처리 시작
        if (!instance.isProcessingQueue)
        {
            instance.StartCoroutine(instance.ProcessRequestQueue());
        }
    }
    
    private IEnumerator ProcessRequestQueue()
    {
        isProcessingQueue = true;
        
        while (requestQueue.Count > 0)
        {
            // 최소 요청 간격 확인
            float timeSinceLastRequest = Time.time - lastRequestTime;
            if (timeSinceLastRequest < minRequestInterval)
            {
                yield return new WaitForSeconds(minRequestInterval - timeSinceLastRequest);
            }
            
            QueuedRequest request = requestQueue.Dequeue();
            yield return StartCoroutine(SendRequestWithRetry(request));
            
            lastRequestTime = Time.time;
        }
        
        isProcessingQueue = false;
    }
    
    private IEnumerator SendRequestWithRetry(QueuedRequest queuedRequest)
    {
        bool success = false;
        int attempts = 0;
        
        while (!success && attempts < maxRetries)
        {
            attempts++;
            queuedRequest.retryCount = attempts - 1;
            
            yield return StartCoroutine(SendSingleRequest(queuedRequest, (result) =>
            {
                success = result;
            }));
            
            if (!success)
            {
                // 429 오류인 경우 더 긴 대기 시간
                if (queuedRequest.lastError != null && queuedRequest.lastError.Contains("429"))
                {
                    Debug.LogWarning($"[GoogleSheetsLogger] Rate limited (429). Waiting {retryDelay * attempts} seconds before retry {attempts}/{maxRetries}...");
                    yield return new WaitForSeconds(retryDelay * attempts); // 지수 백오프
                }
                else if (attempts < maxRetries)
                {
                    Debug.LogWarning($"[GoogleSheetsLogger] Request failed. Retrying in {retryDelay} seconds ({attempts}/{maxRetries})...");
                    yield return new WaitForSeconds(retryDelay);
                }
            }
        }
        
        if (!success)
        {
            Debug.LogError($"[GoogleSheetsLogger] ❌ Failed to send {queuedRequest.eventType} after {maxRetries} attempts. Giving up.");
        }
    }
    
    private IEnumerator SendSingleRequest(QueuedRequest queuedRequest, System.Action<bool> onComplete)
    {
        SheetsRowData rowData = new SheetsRowData
        {
            eventType = queuedRequest.eventType,
            playerId = queuedRequest.data.playerId,
            sessionId = queuedRequest.data.sessionId,
            eventName = queuedRequest.data.eventName,
            timestamp = queuedRequest.data.timestamp,
            additionalData = GetAdditionalData(queuedRequest.eventType, queuedRequest.data)
        };

        string jsonData = JsonUtility.ToJson(rowData);
        
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);

        UnityWebRequest request = new UnityWebRequest(queuedRequest.url, "POST");
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");

        yield return request.SendWebRequest();
        
        if (request.result == UnityWebRequest.Result.Success)
        {
            string response = request.downloadHandler?.text ?? "No response";
            Debug.Log($"[GoogleSheetsLogger] ✅ Data sent to Sheets successfully: {queuedRequest.eventType}");
            queuedRequest.lastError = null;
            onComplete(true);
        }
        else
        {
            string error = request.error ?? "Unknown error";
            string response = request.downloadHandler?.text ?? "No response";
            
            // 429 오류는 경고로만 표시 (재시도할 예정)
            if (error.Contains("429"))
            {
                Debug.LogWarning($"[GoogleSheetsLogger] ⚠️ Rate limited (429) for {queuedRequest.eventType}. Will retry...");
            }
            else
            {
                Debug.LogError($"[GoogleSheetsLogger] ❌ Error sending to Sheets: {error}");
                Debug.LogError($"[GoogleSheetsLogger] Response: {response}");
            }
            
            queuedRequest.lastError = error;
            onComplete(false);
        }
        
        request.Dispose();
    }
    
    private class QueuedRequest
    {
        public string eventType;
        public LogEvent data;
        public string url;
        public int retryCount;
        public string lastError;
    }

    private static AdditionalData GetAdditionalData(string eventType, LogEvent data)
    {
        AdditionalData additional = new AdditionalData();

        if (data is MapEvent mapEvent)
        {
            additional.mapName = mapEvent.mapName;
        }
        else if (data is FishEvent fishEvent)
        {
            additional.fishName = fishEvent.fishName;
            additional.currentHealth = fishEvent.currentHealth;
            additional.monsterId = fishEvent.monsterId;
            Debug.Log($"[GoogleSheetsLogger] FishEvent data - fishName: {fishEvent.fishName}, currentHealth: {fishEvent.currentHealth}, monsterId: {fishEvent.monsterId}");
        }
        else if (data is CoinEvent coinEvent)
        {
            additional.coinValue = coinEvent.coinValue;
            additional.totalCoins = coinEvent.totalCoins;
            additional.fishName = coinEvent.fishName;
            additional.monsterId = coinEvent.monsterId;
        }
        else if (data is StageEvent stageEvent)
        {
            additional.stage = stageEvent.stage;
            additional.level = stageEvent.level;
            additional.totalRooms = stageEvent.totalRooms;
        }
        else if (data is SessionEvent sessionEvent)
        {
            additional.action = sessionEvent.action;
        }
        else if (data is PortalChoiceEvent portalEvent)
        {
            additional.portalChoice = portalEvent.portalType;
        }

        return additional;
    }

    private static void EnsureInstance()
    {
        if (instance == null)
        {
            GameObject loggerObj = new GameObject("GoogleSheetsLogger");
            instance = loggerObj.AddComponent<GoogleSheetsLogger>();
            DontDestroyOnLoad(loggerObj);
            Debug.Log("[GoogleSheetsLogger] Auto-created instance");
        }
    }
}

[Serializable]
public class SheetsRowData
{
    public string eventType;
    public string playerId;
    public string sessionId;
    public string eventName;
    public string timestamp;
    public AdditionalData additionalData;
}

[Serializable]
public class AdditionalData
{
    public string mapName;
    public string fishName;
    public int coinValue;
    public int totalCoins;
    public int stage;
    public int level;
    public int totalRooms;
    public string action;
    public int currentHealth;
    public int monsterId;
    public string portalChoice;
}

