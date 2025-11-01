using System;
using UnityEngine;

namespace Nukebox.Games.WelcomeBack
{
    public static class AFKTimeTracker
    {
        #region Variables
        private const string LastActiveTimeKey = "LastActiveTime";
        #endregion

        #region Methods
        public static void SaveCurrentTime()
        {
            PlayerPrefs.SetString(LastActiveTimeKey, DateTime.UtcNow.ToString("o")); // ISO 8601 format
            PlayerPrefs.Save();
        }

        public static DateTime? GetLastActiveTime()
        {
            if (!PlayerPrefs.HasKey(LastActiveTimeKey))
                return null;

            string timeStr = PlayerPrefs.GetString(LastActiveTimeKey);
            if (DateTime.TryParse(timeStr, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime time))
            {
                return time;
            }

            return null;
        }

        public static TimeSpan GetAFKDuration()
        {
            DateTime? lastTime = GetLastActiveTime();
            return lastTime.HasValue ? (DateTime.UtcNow - lastTime.Value) : TimeSpan.Zero;
        }

        public static string ToTimerFormat(this TimeSpan timeSpan, bool withoutColons = false)
        {
            int hours = timeSpan.Hours;
            int minutes = timeSpan.Minutes;
            int seconds = timeSpan.Seconds;

            if (timeSpan.TotalHours >= 1)
            {
                return withoutColons
                    ? $"{hours:00}hrs {minutes:00}mins {seconds:00}secs"
                    : $"{hours:00}:{minutes:00}:{seconds:00}";
            }
            else if (timeSpan.TotalMinutes >= 1)
            {
                return withoutColons
                    ? $"{minutes:00}mins {seconds:00}secs"
                    : $"{minutes:00}:{seconds:00}";
            }
            else
            {
                return withoutColons
                    ? $"{seconds:00}secs"
                    : $"00:{seconds:00}";
            }
        }
        #endregion
    }
}
