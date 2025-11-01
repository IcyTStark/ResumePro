using System;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using UnityEngine;

namespace Nukebox.Games.CurrencyManager.Utilities
{
    public enum NumberFormatMode
    {
        Western,
        Indian
    }

    public static class NumberFormatter
    {
        #region Variables
        private static readonly string[] WesternSuffixes = {
            "", "K", "M", "B", "T", "aa", "ab", "ac", "ad", "ae", "af",
            "ag", "ah", "ai", "aj", "ak", "al", "am", "an", "ao", "ap",
            "aq", "ar", "as", "at", "au", "av", "aw", "ax", "ay", "az",
            "ba", "bb", "bc", "bd", "be", "bf", "bg", "bh", "bi", "bj"
        };

        private static readonly (int exponent, string suffix)[] IndianSuffixes = new[]{
            (3, "K"),
            (5, "L"),
            (7, "Cr"),
            (9, "Ar"),
            (11, "Kh"),
            (13, "Ne"),
            (15, "Pa"),
            (17, "Sh"),
            (19, "Mh")
        };
        #endregion

        #region Helper Methods
        private static string FormatNumber(double number, bool showDecimals)
        {
            if (showDecimals)
            {
                return number.ToString("F2");
            }
            else
            {
                // Format with 2 decimals first, then remove trailing zeros
                string formatted = number.ToString("F2");
                formatted = formatted.TrimEnd('0').TrimEnd('.');
                return formatted;
            }
        }
        #endregion

        #region Methods
        public static string Format(MantissaExponent number, NumberFormatMode mode = NumberFormatMode.Western, bool showDecimals = false)
        {
            if (number.Mantissa == 0)
                return "0";

            if (mode == NumberFormatMode.Indian)
            {
                for (int i = IndianSuffixes.Length - 1; i >= 0; i--)
                {
                    var (exp, suffix) = IndianSuffixes[i];
                    if (number.Exponent >= exp)
                    {
                        double normalized = number.ToDouble() / System.Math.Pow(10, exp);
                        string formattedNumber = FormatNumber(normalized, showDecimals);
                        return $"{formattedNumber}{suffix}";
                    }
                }
                return FormatNumber(number.ToDouble(), showDecimals);
            }
            else
            {
                int suffixIndex = number.Exponent / 3;
                suffixIndex = System.Math.Min(suffixIndex, WesternSuffixes.Length - 1);
                double normalized = number.ToDouble() / System.Math.Pow(10, suffixIndex * 3);
                string formattedNumber = FormatNumber(normalized, showDecimals);
                return $"{formattedNumber}{WesternSuffixes[suffixIndex]}";
            }
        }

        public static string Format(long number, NumberFormatMode mode = NumberFormatMode.Western, bool showDecimals = false)
        {
            if (number == 0)
                return "0";

            double absNumber = System.Math.Abs((double)number);
            string sign = number < 0 ? "-" : "";

            if (mode == NumberFormatMode.Indian)
            {
                for (int i = IndianSuffixes.Length - 1; i >= 0; i--)
                {
                    var (exp, suffix) = IndianSuffixes[i];
                    double threshold = System.Math.Pow(10, exp);
                    if (absNumber >= threshold)
                    {
                        double normalized = absNumber / threshold;
                        string formattedNumber = FormatNumber(normalized, showDecimals);
                        return $"{sign}{formattedNumber}{suffix}";
                    }
                }
                return $"{sign}{FormatNumber(absNumber, showDecimals)}";
            }
            else
            {
                int exponent = (int)System.Math.Floor(System.Math.Log10(absNumber));
                int suffixIndex = exponent / 3;
                suffixIndex = System.Math.Min(suffixIndex, WesternSuffixes.Length - 1);
                if (suffixIndex > 0)
                {
                    double divisor = System.Math.Pow(10, suffixIndex * 3);
                    double normalized = absNumber / divisor;
                    string formattedNumber = FormatNumber(normalized, showDecimals);
                    return $"{sign}{formattedNumber}{WesternSuffixes[suffixIndex]}";
                }
                else
                {
                    return $"{sign}{FormatNumber(absNumber, showDecimals)}";
                }
            }
        }

        // Overload for int
        public static string Format(int number, NumberFormatMode mode = NumberFormatMode.Western, bool showDecimals = false)
        {
            return Format((long)number, mode, showDecimals);
        }
        #endregion
    }
}