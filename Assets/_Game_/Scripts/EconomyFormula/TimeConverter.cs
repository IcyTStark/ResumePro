using System.Collections.Generic;

public static class TimeConverter
{
    public static double ConvertSecondsToMinutes(double seconds)
    {
        return seconds / 60.0;
    }

    /// <summary>
    /// Formats seconds into a readable time string (HH:MM:SS, MM:SS, or SS)
    /// </summary>
    /// <param name="totalSeconds">Total seconds to format</param>
    /// <returns>Formatted time string</returns>
    public static string FormatTime(double totalSeconds)
    {
        int seconds = (int)totalSeconds;

        int hours = seconds / 3600;
        int minutes = (seconds % 3600) / 60;
        int remainingSeconds = seconds % 60;

        // If there are hours, show HH:MM:SS
        if (hours > 0)
        {
            return $"{hours:D2}:{minutes:D2}:{remainingSeconds:D2}";
        }
        // If there are minutes, show MM:SS
        else if (minutes > 0)
        {
            return $"{minutes:D2}:{remainingSeconds:D2}";
        }
        // Otherwise, show only seconds
        else
        {
            return $"{remainingSeconds}s";
        }
    }

    /// <summary>
    /// Alternative formatting with text labels
    /// </summary>
    /// <param name="totalSeconds">Total seconds to format</param>
    /// <returns>Formatted time string with labels</returns>
    public static string FormatTimeWithLabels(double totalSeconds)
    {
        int seconds = (int)totalSeconds;

        int hours = seconds / 3600;
        int minutes = (seconds % 3600) / 60;
        int remainingSeconds = seconds % 60;

        List<string> parts = new List<string>();

        if (hours > 0)
            parts.Add($"{hours}h");

        if (minutes > 0)
            parts.Add($"{minutes}m");

        if (remainingSeconds > 0 || parts.Count == 0)
            parts.Add($"{remainingSeconds}s");

        return string.Join(" ", parts);
    }

    /// <summary>
    /// Compact formatting - shows only the two most significant units
    /// </summary>
    /// <param name="totalSeconds">Total seconds to format</param>
    /// <returns>Compact formatted time string</returns>
    public static string FormatTimeCompact(double totalSeconds)
    {
        int seconds = (int)totalSeconds;

        int hours = seconds / 3600;
        int minutes = (seconds % 3600) / 60;
        int remainingSeconds = seconds % 60;

        if (hours > 0)
        {
            // Show hours and minutes only
            return $"{hours}h {minutes}m";
        }
        else if (minutes > 0)
        {
            // Show minutes and seconds
            return $"{minutes}m {remainingSeconds}s";
        }
        else
        {
            // Show only seconds
            return $"{remainingSeconds}s";
        }
    }
}