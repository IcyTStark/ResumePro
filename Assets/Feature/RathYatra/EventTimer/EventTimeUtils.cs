using System;
using System.Collections.Generic;
using Nukebox.Games.Localization.Mono;

namespace Nukebox.Games.EventSystem.Time
{
    /// <summary>
    /// Core time utilities for event system - handles IST conversion and time calculations
    /// </summary>
    public static class EventTimeUtils
    {
        #region Variables
        // IST is UTC+5:30
        private static readonly TimeSpan ISTOffset = TimeSpan.FromHours(5.5);
        #endregion

        #region Methods
        /// <summary>
        /// Gets current time in IST
        /// </summary>
        public static DateTime GetCurrentIST()
        {
            return DateTime.UtcNow.Add(ISTOffset);
        }

        /// <summary>
        /// Converts UTC time to IST
        /// </summary>
        public static DateTime ConvertToIST(DateTime utcTime)
        {
            return utcTime.Add(ISTOffset);
        }

        /// <summary>
        /// Converts IST time to UTC
        /// </summary>
        public static DateTime ConvertToUTC(DateTime istTime)
        {
            return istTime.Subtract(ISTOffset);
        }

        /// <summary>
        /// Creates IST DateTime from date and time components
        /// </summary>
        public static DateTime CreateISTDateTime(int year, int month, int day, int hour, int minute, int second = 0)
        {
            return new DateTime(year, month, day, hour, minute, second, DateTimeKind.Unspecified);
        }

        /// <summary>
        /// Parses IST date string in various formats
        /// </summary>
        public static bool TryParseISTDateTime(string dateString, out DateTime istDateTime)
        {
            istDateTime = DateTime.MinValue;

            // Try different formats
            string[] formats = {
                "yyyy-MM-dd HH:mm:ss",
                "yyyy-MM-dd HH:mm",
                "dd/MM/yyyy HH:mm:ss",
                "dd/MM/yyyy HH:mm",
                "MM/dd/yyyy HH:mm:ss",
                "MM/dd/yyyy HH:mm"
            };

            foreach (string format in formats)
            {
                if (DateTime.TryParseExact(dateString, format, null, System.Globalization.DateTimeStyles.None, out istDateTime))
                {
                    return true;
                }
            }

            return DateTime.TryParse(dateString, out istDateTime);
        }

        /// <summary>
        /// Formats time remaining for display
        /// </summary>
        public static string FormatTimeRemaining(TimeSpan timeSpan)
        {
            if (timeSpan <= TimeSpan.Zero)
                return "00:00:00";

            if (timeSpan.TotalDays >= 1)
                return $"{(int)timeSpan.TotalDays}d {timeSpan.Hours:00}h {timeSpan.Minutes:00}m";
            else if (timeSpan.TotalHours >= 1)
                return $"{timeSpan.Hours:00}h {timeSpan.Minutes:00}m {timeSpan.Seconds:00}s";
            else
                return $"{timeSpan.Minutes:00}m {timeSpan.Seconds:00}s";
        }

        /// <summary>
        /// Formats time remaining with detailed breakdown
        /// </summary>
        public static string FormatDetailedTimeRemaining(TimeSpan timeSpan)
        {
            var eventEndedMessage = LocalizationManager.Instance.Service.Get("Rath_Yathra_Ended");

            if (timeSpan <= TimeSpan.Zero)
                return eventEndedMessage;

            var parts = new List<string>();

            if (timeSpan.Days > 0)
                parts.Add($"{timeSpan.Days} day{(timeSpan.Days > 1 ? "s" : "")}");

            if (timeSpan.Hours > 0)
                parts.Add($"{timeSpan.Hours} hour{(timeSpan.Hours > 1 ? "s" : "")}");

            if (timeSpan.Minutes > 0)
                parts.Add($"{timeSpan.Minutes} minute{(timeSpan.Minutes > 1 ? "s" : "")}");

            if (timeSpan.TotalHours < 1 && timeSpan.Seconds > 0)
                parts.Add($"{timeSpan.Seconds} second{(timeSpan.Seconds > 1 ? "s" : "")}");

            return parts.Count > 0 ? string.Join(", ", parts) : "Less than a minute";
        }

        /// <summary>
        /// Gets the shorter of two time spans
        /// </summary>
        public static TimeSpan GetShorterTimeSpan(TimeSpan timeSpan1, TimeSpan timeSpan2)
        {
            return timeSpan1 < timeSpan2 ? timeSpan1 : timeSpan2;
        }

        /// <summary>
        /// Checks if current time is within the specified window
        /// </summary>
        public static bool IsWithinTimeWindow(DateTime startTime, DateTime endTime)
        {
            var currentTime = GetCurrentIST();
            return currentTime >= startTime && currentTime <= endTime;
        }
        #endregion
    }
}
