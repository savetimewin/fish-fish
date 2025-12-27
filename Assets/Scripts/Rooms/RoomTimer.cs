using UnityEngine;
using System;

namespace Rooms
{
    /// <summary>
    /// Manages the timer for each room. Tracks time from room entry to completion.
    /// </summary>
    public class RoomTimer : MonoBehaviour
    {
        private float startTime;
        private float endTime;
        private bool isActive = false;
        private bool isCompleted = false;

        public float ElapsedTime => isActive ? Time.time - startTime : (isCompleted ? endTime - startTime : 0f);
        public bool IsActive => isActive;
        public bool IsCompleted => isCompleted;

        /// <summary>
        /// Starts the timer when the player enters the room.
        /// </summary>
        public void StartTimer()
        {
            if (isActive)
            {
                return; // Already started
            }

            startTime = Time.time;
            isActive = true;
            isCompleted = false;
            Debug.Log($"[RoomTimer] Timer started for room: {gameObject.name}");
        }

        /// <summary>
        /// Stops the timer when the room is cleared.
        /// </summary>
        public void StopTimer()
        {
            if (!isActive || isCompleted)
            {
                return;
            }

            endTime = Time.time;
            isActive = false;
            isCompleted = true;
            Debug.Log($"[RoomTimer] Timer stopped for room: {gameObject.name}. Elapsed time: {ElapsedTime:F2}s");
        }

        /// <summary>
        /// Resets the timer.
        /// </summary>
        public void ResetTimer()
        {
            startTime = 0f;
            endTime = 0f;
            isActive = false;
            isCompleted = false;
        }

        /// <summary>
        /// Gets the elapsed time as a formatted string.
        /// </summary>
        public string GetFormattedTime()
        {
            float time = ElapsedTime;
            int minutes = Mathf.FloorToInt(time / 60f);
            int seconds = Mathf.FloorToInt(time % 60f);
            int milliseconds = Mathf.FloorToInt((time * 1000f) % 1000f);
            return $"{minutes:00}:{seconds:00}.{milliseconds:000}";
        }
    }
}

