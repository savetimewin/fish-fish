using UnityEngine;

public static class SessionID
{
    private static string cachedId;

    static SessionID()
    {
        Refresh();
    }

    public static string Get() => cachedId;

    public static void Refresh()
    {
        cachedId = System.Guid.NewGuid().ToString();
    }
}
