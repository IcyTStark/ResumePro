using UnityEngine;

public static class ColorUtils
{
    public static Color HexToColor(string hex)
    {
        if (ColorUtility.TryParseHtmlString(hex, out Color color))
        {
            return color;
        }
        else
        {
            Debug.LogError($"Invalid Hex Color: {hex}");
            return Color.white; // Default fallback color
        }
    }
}