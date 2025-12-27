using UnityEngine;

public static class PlayerID
{
    private const string PlayerIdKey = "PLAYER_ID";
    private static string cachedId;

    public static string Get()
    {
        if (!string.IsNullOrEmpty(cachedId))
            return cachedId;

        if (PlayerPrefs.HasKey(PlayerIdKey))
        {
            cachedId = PlayerPrefs.GetString(PlayerIdKey);
        }
        else
        {
            cachedId = System.Guid.NewGuid().ToString();
            PlayerPrefs.SetString(PlayerIdKey, cachedId);
            PlayerPrefs.Save();
            Debug.Log("[PlayerID] Generated new ID: " + cachedId);
        }

        return cachedId;
    }
}
