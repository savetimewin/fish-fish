using System;
using UnityEngine;

namespace Manager
{
    /// <summary>
    /// Represents a single entry in the leaderboard.
    /// Stores player name, stage reached, playtime, and timestamp.
    /// </summary>
    [Serializable]
    public class LeaderboardEntry
    {
        public string playerName;
        public string playerId;
        public string sessionId;
        public int stageReached;
        public int levelReached;
        public int totalRoomsCleared;
        public float playtime; // in seconds
        public string timestamp;
        public int coins;
        
        // Firebase requires a parameterless constructor
        public LeaderboardEntry()
        {
        }
        
        public LeaderboardEntry(string playerName, int stageReached, int levelReached, int totalRoomsCleared, float playtime, int coins)
        {
            this.playerName = playerName;
            this.playerId = PlayerID.Get();
            this.sessionId = SessionID.Get();
            this.stageReached = stageReached;
            this.levelReached = levelReached;
            this.totalRoomsCleared = totalRoomsCleared;
            this.playtime = playtime;
            this.coins = coins;
            this.timestamp = DateTime.UtcNow.ToString("o");
        }
        
        /// <summary>
        /// Gets formatted playtime string (MM:SS)
        /// </summary>
        public string GetFormattedPlaytime()
        {
            int minutes = Mathf.FloorToInt(playtime / 60f);
            int seconds = Mathf.FloorToInt(playtime % 60f);
            return $"{minutes:00}:{seconds:00}";
        }
        
        /// <summary>
        /// Gets formatted playtime string with milliseconds (MM:SS.mmm)
        /// </summary>
        public string GetFormattedPlaytimeDetailed()
        {
            int minutes = Mathf.FloorToInt(playtime / 60f);
            int seconds = Mathf.FloorToInt(playtime % 60f);
            int milliseconds = Mathf.FloorToInt((playtime * 1000f) % 1000f);
            return $"{minutes:00}:{seconds:00}.{milliseconds:000}";
        }
    }
}

