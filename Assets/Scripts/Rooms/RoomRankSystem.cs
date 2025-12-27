using UnityEngine;
using Player;

namespace Rooms
{
    /// <summary>
    /// Calculates room completion rank based on time and health.
    /// </summary>
    public static class RoomRankSystem
    {
        public enum Rank
        {
            S,
            A,
            B,
            C
        }

        [System.Serializable]
        public class RankThresholds
        {
            [Header("Time Thresholds (seconds)")]
            [Tooltip("Time required for S rank")]
            public float sRankTime = 30f;
            [Tooltip("Time required for A rank")]
            public float aRankTime = 45f;
            [Tooltip("Time required for B rank")]
            public float bRankTime = 60f;
            // C rank is anything above bRankTime

            [Header("Hit Count Thresholds")]
            [Tooltip("Maximum hit count for S rank (0 hits)")]
            public int sRankHitCount = 0;
            [Tooltip("Maximum hit count for A rank")]
            public int aRankHitCount = 1;
            [Tooltip("Maximum hit count for B rank")]
            public int bRankHitCount = 2;
            // C rank is anything above bRankHitCount
        }

        /// <summary>
        /// Calculates the rank based on completion time and hit count.
        /// </summary>
        /// <param name="completionTime">Time taken to complete the room in seconds</param>
        /// <param name="hitCount">Number of times the player was hit in the room</param>
        /// <param name="thresholds">Rank thresholds configuration</param>
        /// <returns>The calculated rank</returns>
        public static Rank CalculateRank(float completionTime, int hitCount, RankThresholds thresholds)
        {
            if (thresholds == null)
            {
                Debug.LogWarning("[RoomRankSystem] Thresholds is null, using default values.");
                thresholds = new RankThresholds();
            }

            // Determine rank based on time and hit count
            // Both time and hit count must meet the threshold for that rank
            Rank timeRank = GetTimeRank(completionTime, thresholds);
            Rank hitRank = GetHitCountRank(hitCount, thresholds);

            // Take the lower (worse) rank
            Rank finalRank = timeRank < hitRank ? timeRank : hitRank;

            Debug.Log($"[RoomRankSystem] Time: {completionTime:F2}s ({timeRank}), Hits: {hitCount} ({hitRank}), Final Rank: {finalRank}");
            return finalRank;
        }

        private static Rank GetTimeRank(float time, RankThresholds thresholds)
        {
            if (time <= thresholds.sRankTime)
                return Rank.S;
            else if (time <= thresholds.aRankTime)
                return Rank.A;
            else if (time <= thresholds.bRankTime)
                return Rank.B;
            else
                return Rank.C;
        }

        private static Rank GetHitCountRank(int hitCount, RankThresholds thresholds)
        {
            if (hitCount <= thresholds.sRankHitCount)
                return Rank.S;
            else if (hitCount <= thresholds.aRankHitCount)
                return Rank.A;
            else if (hitCount <= thresholds.bRankHitCount)
                return Rank.B;
            else
                return Rank.C;
        }

        /// <summary>
        /// Gets the reward multiplier based on rank.
        /// </summary>
        public static float GetRewardMultiplier(Rank rank)
        {
            switch (rank)
            {
                case Rank.S:
                    return 1.5f; // 150% reward
                case Rank.A:
                    return 1.2f; // 120% reward
                case Rank.B:
                    return 1.0f; // 100% reward
                case Rank.C:
                    return 0.8f; // 80% reward
                default:
                    return 1.0f;
            }
        }

        /// <summary>
        /// Gets the rank as a string.
        /// </summary>
        public static string GetRankString(Rank rank)
        {
            return rank.ToString();
        }
    }
}

