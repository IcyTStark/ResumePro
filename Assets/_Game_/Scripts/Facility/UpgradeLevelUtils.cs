using UnityEngine;

namespace Nukebox.Games.Facilities
{
    public static class UpgradeLevelUtils
    {
        public static int RemapLevel(string levelKey, string maxKey, int newMax)
        {
            int savedLevel = PlayerPrefs.GetInt(levelKey, 0);
            int savedMax = PlayerPrefs.GetInt(maxKey, newMax);

            // Clamp values to avoid divide-by-zero
            if (savedMax <= 1 || newMax <= 1) return 1;

            float percent = (float)(savedLevel - 1) / (savedMax - 1);
            int newLevel = Mathf.RoundToInt(percent * (newMax - 1)) + 1;

            return Mathf.Clamp(newLevel, 0, newMax);
        }

        //public static int RemapLevel(int level, string maxKey, int newMax)
        //{
        //    int savedMax = PlayerPrefs.GetInt(maxKey, newMax);
        //    string label = $"[UpgradeRemap: {maxKey}]";

        //    Debug.Log($"{label} CurrentLevel: {level}, SavedMax: {savedMax}, NewMax: {newMax}");

        //    if (savedMax <= 1 || newMax <= 1)
        //    {
        //        Debug.LogWarning($"{label} Invalid savedMax ({savedMax}) or newMax ({newMax}), returning level 0.");
        //        return 0;
        //    }

        //    float percent = (float)(level - 1) / (savedMax - 1);
        //    int newLevel = Mathf.RoundToInt(percent * (newMax - 1)) + 1;
        //    int clampedLevel = Mathf.Clamp(newLevel, 0, newMax);

        //    Debug.Log($"{label} Percent: {percent:F2}, RawNewLevel: {newLevel}, ClampedNewLevel: {clampedLevel}");

        //    return clampedLevel;
        //}

        public static void SetIfChanged(string key, int newValue, ref bool changed)
        {
            int currentValue = PlayerPrefs.GetInt(key, int.MinValue);
            if (currentValue != newValue)
            {
                PlayerPrefs.SetInt(key, newValue);
                changed = true;
            }
        }
    }

}
