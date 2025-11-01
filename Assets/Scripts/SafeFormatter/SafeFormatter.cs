using System;
using UnityEngine;

public static class SafeFormatter
{
    public static string TryFormat(string format, params object[] args)
    {
        if (string.IsNullOrEmpty(format))
            return string.Empty;

        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] != null)
            {
                string argString = args[i].ToString();

                // Check if the argument contains decimal point or slash
                if (args[i] is float || args[i] is double)
                {
                    // Wrap it in English font tag to prevent Indic script issues
                    args[i] = $"<font=\"English\">{argString}</font>";
                }
            }
        }

        try
        {
            string result = format;
            try
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string placeholder = "{" + i + "}";
                    if (result.Contains(placeholder))
                    {
                        result = result.Replace(placeholder, args[i]?.ToString() ?? "");
                    }
                }
                return result;
            }
            catch (Exception fallbackEx)
            {
                Debug.LogError($"Even fallback formatting failed: {fallbackEx.Message}");
                return format; // Return the original string as ultimate fallback
            }
        }
        catch (FormatException ex)
        {
            Debug.LogWarning($"String.Format failed: \"{format}\" | Args: {string.Join(", ", args)} | Error: {ex.Message}");
            return format; // Return the original string as fallback
        }
    }
}