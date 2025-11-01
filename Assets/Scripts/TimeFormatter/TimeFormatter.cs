using System;
using UnityEngine;

public static class TimeFormatter
{
    public static string FormatTime(float totalSeconds, bool isStatic = false, bool useCompactFormat = false)
    {
        int days = Mathf.FloorToInt(totalSeconds / 86400); // 86400 seconds in a day
        int hours = Mathf.FloorToInt((totalSeconds % 86400) / 3600); // 3600 seconds in an hour
        int minutes = Mathf.FloorToInt((totalSeconds % 3600) / 60);
        int seconds = Mathf.FloorToInt(totalSeconds % 60);

        if (useCompactFormat)
        {
            return FormatCompact(days, hours, minutes, seconds, isStatic);
        }
        else
        {
            return FormatStandard(days, hours, minutes, seconds, isStatic);
        }
    }

    private static string FormatStandard(int days, int hours, int minutes, int seconds, bool isStatic)
    {
        if (isStatic)
        {
            // Static format: Always show fixed format based on highest unit
            if (days > 0)
            {
                // If days exist: show days:hours:mins (no seconds)
                return $@"<font=""English"">{days}d:{hours:00}:{minutes:00}</font>";
            }
            else
            {
                // If no days: show hours:mins:sec
                return $@"<font=""English"">{hours:00}:{minutes:00}:{seconds:00}</font>";
            }
        }
        else
        {
            // Dynamic format: Show only necessary information
            if (days > 0)
            {
                return $@"<font=""English"">{days}:{hours:00}:{minutes:00}:{seconds:00}</font>";
            }
            else if (hours > 0)
            {
                return $@"<font=""English"">{hours:00}:{minutes:00}:{seconds:00}</font>";
            }
            else if (minutes > 0)
            {
                return $@"<font=""English"">{minutes:00}:{seconds:00}</font>";
            }
            else
            {
                return $@"<font=""English"">{seconds:00}</font>";
            }
        }
    }

    private static string FormatCompact(int days, int hours, int minutes, int seconds, bool isStatic)
    {
        if (isStatic)
        {
            // Static compact format: Always show fixed format based on highest unit
            if (days > 0)
            {
                // If days exist: show days, hours, mins (no seconds)
                return $@"<font=""English"">{days}d {hours}h {minutes}m</font>";
            }
            else
            {
                // If no days: show hours, mins, sec
                return $@"<font=""English"">{hours}h {minutes}m {seconds}s</font>";
            }
        }
        else
        {
            // Dynamic compact format: Show only necessary information
            var parts = new System.Collections.Generic.List<string>();

            if (days > 0)
                parts.Add($"{days}d");
            if (hours > 0 || days > 0) // Show hours if days exist or hours > 0
                parts.Add($"{hours}h");
            if (minutes > 0 || hours > 0 || days > 0) // Show minutes if higher units exist or minutes > 0
                parts.Add($"{minutes}m");
            if (seconds > 0 || parts.Count == 0) // Always show seconds if no other units, or if seconds > 0
                parts.Add($"{seconds}s");

            return $@"<font=""English"">{string.Join(" ", parts)}</font>";
        }
    }

    public static string FormatTimeHoursMinutes(float totalSeconds)
    {
        int totalMinutes = Mathf.FloorToInt(totalSeconds / 60);
        int hours = totalMinutes / 60;
        int minutes = totalMinutes % 60;

        if (hours > 0)
        {
            return $@"<font=""English"">{hours} hr {minutes} min</font>";
        }
        else
        {
            return $@"<font=""English"">{minutes} min</font>";
        }
    }

    // Convenience methods for easier usage
    public static string FormatTimeStandard(float totalSeconds, bool isStatic = false)
    {
        return FormatTime(totalSeconds, isStatic, useCompactFormat: false);
    }

    public static string FormatTimeCompact(float totalSeconds, bool isStatic = false)
    {
        return FormatTime(totalSeconds, isStatic, useCompactFormat: true);
    }
}