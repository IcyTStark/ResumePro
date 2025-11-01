using UnityEngine;
using System;
using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using System.IO;

/// <summary>
/// ScriptableObject containing all upgrade data for the Donation Box
/// </summary>
[CreateAssetMenu(fileName = "DonationBoxUpgrades", menuName = "Game/Donation Box/Upgrade Config")]
public class DonationBoxUpgradesSO : FirebaseAsset
{
    [Header("Generation Upgrades")]
    [SerializeField] private List<GenerationUpgradeData> generationUpgrades = new List<GenerationUpgradeData>();

    [SerializeField] private int milestoneCycles = 5; // How many facility levels/stars
    public int GetMilestoneCycles() => milestoneCycles;

    [Header("Storage Upgrades")]
    [SerializeField] private List<StorageUpgradeData> storageUpgrades = new List<StorageUpgradeData>();

    [Header("Visual Sprites")]
    [SerializeField] private List<StorageSpriteData> storageSprites = new List<StorageSpriteData>();

    [SerializeField] private bool enableCollectOnlyWhenFull = true;
    public bool EnableCollectOnlyWhenFull => enableCollectOnlyWhenFull;

    #region Generation Upgrades

    public GenerationUpgradeData GetGenerationData(int level)
    {
        if (level < 0 || level >= generationUpgrades.Count)
        {
            Debug.LogWarning($"[DonationBoxUpgrades] Generation level {level} out of range. Using level 0.");
            return generationUpgrades.Count > 0 ? generationUpgrades[0] : new GenerationUpgradeData();
        }

        return generationUpgrades[level];
    }

    public int GetMaxGenerationLevel()
    {
        return generationUpgrades.Count - 1;
    }

    #endregion

    #region Storage Upgrades

    public StorageUpgradeData GetStorageData(int level)
    {
        if (level < 0 || level >= storageUpgrades.Count)
        {
            Debug.LogWarning($"[DonationBoxUpgrades] Storage level {level} out of range. Using level 0.");
            return storageUpgrades.Count > 0 ? storageUpgrades[0] : new StorageUpgradeData();
        }

        return storageUpgrades[level];
    }

    public int GetMaxStorageLevel()
    {
        return storageUpgrades.Count - 1;
    }

    #endregion

    #region Visuals

    public Sprite GetSpriteForStorageLevel(int level)
    {
        var spriteData = storageSprites.Find(s => s.storageLevel == level);
        return spriteData?.sprite;
    }

    #endregion

    #region Editor Utilities

#if UNITY_EDITOR

    [ContextMenu("Import from CSV")]
    private void ImportFromCSV()
    {
        string path = UnityEditor.EditorUtility.OpenFilePanel("Select CSV File", "", "csv");

        if (string.IsNullOrEmpty(path))
        {
            Debug.LogWarning("[DonationBoxUpgrades] No file selected");
            return;
        }

        try
        {
            string csvContent = File.ReadAllText(path);
            ParseCSVData(csvContent);

            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssets();

            Debug.Log($"[DonationBoxUpgrades] Successfully imported from CSV!");
            Debug.Log($"Generation upgrades: {generationUpgrades.Count}");
            Debug.Log($"Storage upgrades: {storageUpgrades.Count}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[DonationBoxUpgrades] Failed to import CSV: {e.Message}");
        }
    }

    private void ParseCSVData(string csvContent)
    {
        generationUpgrades.Clear();
        storageUpgrades.Clear();

        string[] lines = csvContent.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

        bool headerFound = false;

        foreach (string line in lines)
        {
            // Skip empty lines
            if (string.IsNullOrWhiteSpace(line))
                continue;

            string trimmedLine = line.Trim();

            // Skip the header row (contains "Upgrades", "Punya per Minute", etc.)
            if (!headerFound)
            {
                if (trimmedLine.ToUpper().Contains("UPGRADES") ||
                    trimmedLine.ToUpper().Contains("PUNYA") ||
                    trimmedLine.ToUpper().Contains("CAPACITY") ||
                    trimmedLine.ToUpper().Contains("COST"))
                {
                    headerFound = true;
                    continue;
                }
            }

            // Parse data rows
            string[] values = line.Split(',');

            if (values.Length < 6)
            {
                Debug.LogWarning($"[DonationBoxUpgrades] Skipping row with insufficient columns: {line}");
                continue;
            }

            try
            {
                // Generation data (columns 0, 1, 2)
                int genLevel = ParseInt(values[0]);
                float punyaPerMinute = ParseFloat(values[1]);
                long genUpgradeCost = ParseLong(values[2]);//change this 

                generationUpgrades.Add(new GenerationUpgradeData
                {
                    level = genLevel,
                    punyaPerMinute = punyaPerMinute,
                    upgradeCost = genUpgradeCost,
                    description = $"Level {genLevel}"
                });

                if (string.IsNullOrEmpty(values[4]))
                    continue;

                // Storage data (columns 3, 4, 5)
                int storageLevel = ParseInt(values[4]);
                long capacity = ParseLong(values[5]);
                long storageUpgradeCost = ParseLong(values[6]);

                storageUpgrades.Add(new StorageUpgradeData
                {
                    level = storageLevel,
                    capacity = capacity,
                    upgradeCost = storageUpgradeCost,
                    description = $"Level {storageLevel}"
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[DonationBoxUpgrades] Failed to parse line: {line}. Error: {e.Message}");
            }
        }
    }

    private int ParseInt(string value)
    {
        value = value.Trim();
        if (string.IsNullOrEmpty(value)) return 0;

        // Remove any non-numeric characters except minus
        value = System.Text.RegularExpressions.Regex.Replace(value, @"[^\d-]", "");

        if (int.TryParse(value, out int result))
            return result;

        return 0;
    }

    private float ParseFloat(string value)
    {
        value = value.Trim();
        if (string.IsNullOrEmpty(value)) return 0f;

        // Replace comma with period for decimal separator
        value = value.Replace(',', '.');

        // Remove any non-numeric characters except minus and period
        value = System.Text.RegularExpressions.Regex.Replace(value, @"[^\d.-]", "");

        if (float.TryParse(value, System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out float result))
            return result;

        return 0f;
    }

    private long ParseLong(string value)
    {
        value = value.Trim();
        if (string.IsNullOrEmpty(value)) return 0;

        // Remove any non-numeric characters except minus
        value = System.Text.RegularExpressions.Regex.Replace(value, @"[^\d-]", "");

        if (long.TryParse(value, out long result))
            return result;

        return 0;
    }

    [ContextMenu("Generate Sample Data")]
    private void GenerateSampleData()
    {
        generationUpgrades.Clear();
        storageUpgrades.Clear();

        GenerateBalancedGenerationUpgrades();
        GenerateBalancedStorageUpgrades();

        Debug.Log("[DonationBoxUpgrades] Generated balanced data for retention feature");
        Debug.Log($"Level 0: {generationUpgrades[0].punyaPerMinute}/min, Cost: {generationUpgrades[0].upgradeCost}");
        Debug.Log($"Level 30: {generationUpgrades[30].punyaPerMinute}/min, Cost: {generationUpgrades[30].upgradeCost}");
        Debug.Log($"Level 59: {generationUpgrades[59].punyaPerMinute}/min, Cost: {generationUpgrades[59].upgradeCost}");
        Debug.Log($"Storage Level 0: {storageUpgrades[0].capacity}, Cost: {storageUpgrades[0].upgradeCost}");
        Debug.Log($"Storage Level 29: {storageUpgrades[29].capacity}, Cost: {storageUpgrades[29].upgradeCost}");
    }

    private void GenerateBalancedGenerationUpgrades()
    {
        // Generation Upgrade Parameters (tuned for retention)
        float baseGeneration = 1000f;              // Starting punya per minute
        float generationGrowth = 1.12f;         // 12% growth per level (exponential)
        long baseCost = 50;                     // Starting cost
        float costGrowth = 1.18f;               // 18% cost growth per level

        // Milestone bonuses (every 12 levels = 1 star)
        float milestoneBonus = 1.5f;            // 50% bonus at each milestone
        int upgradesPerMilestone = 12;

        for (int i = 0; i < 60; i++)
        {
            // Calculate milestone multiplier
            int milestonesPassed = i / upgradesPerMilestone;
            float milestoneMultiplier = Mathf.Pow(milestoneBonus, milestonesPassed);

            // Exponential generation growth with milestone bonuses
            float generation = baseGeneration * Mathf.Pow(generationGrowth, i) * milestoneMultiplier;

            // Exponential cost growth (slightly faster than generation for balance)
            long cost = (long)(baseCost * Mathf.Pow(costGrowth, i));

            // Smooth out floating point and round nicely
            generation = Mathf.Round(generation * 10f) / 10f;

            // Round costs to nice numbers
            if (cost >= 1000)
                cost = (long)(Mathf.Round(cost / 100f) * 100);
            else if (cost >= 100)
                cost = (long)(Mathf.Round(cost / 10f) * 10);

            generationUpgrades.Add(new GenerationUpgradeData
            {
                level = i,
                punyaPerMinute = generation,
                upgradeCost = cost,
                description = GetGenerationDescription(i, upgradesPerMilestone)
            });
        }
    }

    private void GenerateBalancedStorageUpgrades()
    {
        // Storage Upgrade Parameters
        long baseStorage = 300;                 // Starting capacity (1 hour at level 0)
        float storageGrowth = 1.25f;            // 25% growth per level
        long baseCost = 200;                    // Starting cost
        float costGrowth = 1.22f;               // 22% cost growth per level

        // Storage should hold multiple hours of passive income
        float hoursToStore = 4f;                // Target: 4 hours of generation at current level

        for (int i = 0; i < 30; i++)
        {
            // Get corresponding generation level (roughly 2 gen levels per storage level)
            int correspondingGenLevel = Mathf.Min(i * 2, 59);
            float genAtThisLevel = generationUpgrades.Count > correspondingGenLevel
                ? generationUpgrades[correspondingGenLevel].punyaPerMinute
                : 5f;

            // Calculate storage to hold 4 hours worth of generation at this level
            long calculatedStorage = (long)(genAtThisLevel * 60 * hoursToStore);

            // Use exponential growth as baseline
            long exponentialStorage = (long)(baseStorage * Mathf.Pow(storageGrowth, i));

            // Take the higher of the two for better player experience
            long storage = Math.Max(calculatedStorage, exponentialStorage);

            // Exponential cost growth
            long cost = (long)(baseCost * Mathf.Pow(costGrowth, i));

            // Round to nice numbers
            if (storage >= 10000)
                storage = (long)(Mathf.Round(storage / 1000f) * 1000);
            else if (storage >= 1000)
                storage = (long)(Mathf.Round(storage / 100f) * 100);

            if (cost >= 1000)
                cost = (long)(Mathf.Round(cost / 100f) * 100);
            else if (cost >= 100)
                cost = (long)(Mathf.Round(cost / 10f) * 10);

            storageUpgrades.Add(new StorageUpgradeData
            {
                level = i,
                capacity = storage,
                upgradeCost = cost,
                description = GetStorageDescription(i, hoursToStore)
            });
        }
    }

    private string GetGenerationDescription(int level, int upgradesPerMilestone)
    {
        int milestone = level / upgradesPerMilestone + 1;
        int upgradeInMilestone = (level % upgradesPerMilestone) + 1;

        if (level == 0)
            return "Begin your passive income journey";
        else if (upgradeInMilestone == 1)
            return $"★ Milestone {milestone} - Major boost!";
        else if (level < 20)
            return "Early growth - quick returns";
        else if (level < 40)
            return "Steady progression - building momentum";
        else
            return "Late game - massive passive income";
    }

    private string GetStorageDescription(int level, float hours)
    {
        if (level == 0)
            return "Basic storage capacity";
        else if (level < 10)
            return $"Hold ~{hours:F0} hours of offline earnings";
        else if (level < 20)
            return $"Extended capacity for longer breaks";
        else
            return "Maximum capacity - never miss earnings!";
    }

    [ContextMenu("Generate Aggressive Growth Data")]
    private void GenerateAggressiveGrowthData()
    {
        generationUpgrades.Clear();
        storageUpgrades.Clear();

        // More aggressive growth for faster progression (for testing or generous games)
        GenerateAggressiveGeneration();
        GenerateAggressiveStorage();

        Debug.Log("[DonationBoxUpgrades] Generated AGGRESSIVE growth data");
    }

    private void GenerateAggressiveGeneration()
    {
        float baseGeneration = 10f;
        float generationGrowth = 1.15f;         // Faster 15% growth
        long baseCost = 30;                      // Cheaper starting cost
        float costGrowth = 1.15f;               // Slower cost growth
        float milestoneBonus = 2f;              // 100% bonus at milestones!
        int upgradesPerMilestone = 12;

        for (int i = 0; i < 60; i++)
        {
            int milestonesPassed = i / upgradesPerMilestone;
            float milestoneMultiplier = Mathf.Pow(milestoneBonus, milestonesPassed);
            float generation = baseGeneration * Mathf.Pow(generationGrowth, i) * milestoneMultiplier;
            long cost = (long)(baseCost * Mathf.Pow(costGrowth, i));

            generation = Mathf.Round(generation * 10f) / 10f;
            if (cost >= 1000) cost = (long)(Mathf.Round(cost / 100f) * 100);

            generationUpgrades.Add(new GenerationUpgradeData
            {
                level = i,
                punyaPerMinute = generation,
                upgradeCost = cost,
                description = "Aggressive growth curve"
            });
        }
    }

    private void GenerateAggressiveStorage()
    {
        long baseStorage = 600;
        float storageGrowth = 1.3f;             // Faster growth
        long baseCost = 100;
        float costGrowth = 1.18f;

        for (int i = 0; i < 30; i++)
        {
            long storage = (long)(baseStorage * Mathf.Pow(storageGrowth, i));
            long cost = (long)(baseCost * Mathf.Pow(costGrowth, i));

            if (storage >= 10000) storage = (long)(Mathf.Round(storage / 1000f) * 1000);
            if (cost >= 1000) cost = (long)(Mathf.Round(cost / 100f) * 100);

            storageUpgrades.Add(new StorageUpgradeData
            {
                level = i,
                capacity = storage,
                upgradeCost = cost,
                description = "Generous storage capacity"
            });
        }
    }

    [ContextMenu("Generate Conservative Growth Data")]
    private void GenerateConservativeGrowthData()
    {
        generationUpgrades.Clear();
        storageUpgrades.Clear();

        // More conservative growth for longer progression (hardcore games)
        GenerateConservativeGeneration();
        GenerateConservativeStorage();

        Debug.Log("[DonationBoxUpgrades] Generated CONSERVATIVE growth data");
    }

    private void GenerateConservativeGeneration()
    {
        float baseGeneration = 3f;
        float generationGrowth = 1.08f;         // Slower 8% growth
        long baseCost = 100;
        float costGrowth = 1.22f;               // Faster cost growth
        float milestoneBonus = 1.3f;            // Smaller milestone bonus
        int upgradesPerMilestone = 12;

        for (int i = 0; i < 60; i++)
        {
            int milestonesPassed = i / upgradesPerMilestone;
            float milestoneMultiplier = Mathf.Pow(milestoneBonus, milestonesPassed);
            float generation = baseGeneration * Mathf.Pow(generationGrowth, i) * milestoneMultiplier;
            long cost = (long)(baseCost * Mathf.Pow(costGrowth, i));

            generation = Mathf.Round(generation * 10f) / 10f;
            if (cost >= 1000) cost = (long)(Mathf.Round(cost / 100f) * 100);

            generationUpgrades.Add(new GenerationUpgradeData
            {
                level = i,
                punyaPerMinute = generation,
                upgradeCost = cost,
                description = "Slow and steady progression"
            });
        }
    }

    private void GenerateConservativeStorage()
    {
        long baseStorage = 200;
        float storageGrowth = 1.2f;
        long baseCost = 300;
        float costGrowth = 1.25f;

        for (int i = 0; i < 30; i++)
        {
            long storage = (long)(baseStorage * Mathf.Pow(storageGrowth, i));
            long cost = (long)(baseCost * Mathf.Pow(costGrowth, i));

            if (storage >= 10000) storage = (long)(Mathf.Round(storage / 1000f) * 1000);
            if (cost >= 1000) cost = (long)(Mathf.Round(cost / 100f) * 100);

            storageUpgrades.Add(new StorageUpgradeData
            {
                level = i,
                capacity = storage,
                upgradeCost = cost,
                description = "Limited storage - check back often"
            });
        }
    }
#endif

    #endregion
}

#region Data Structures

[Serializable]
public class GenerationUpgradeData
{
    [Tooltip("Upgrade level")]
    public int level;

    [Tooltip("Punya generated per minute at this level")]
    public float punyaPerMinute;

    [Tooltip("Cost to upgrade to the NEXT level")]
    public long upgradeCost;

    [Tooltip("Optional: Description for this upgrade")]
    public string description;
}

[Serializable]
public class StorageUpgradeData
{
    [Tooltip("Storage level")]
    public int level;

    [Tooltip("Maximum storage capacity at this level")]
    public long capacity;

    [Tooltip("Cost to upgrade to the NEXT level")]
    public long upgradeCost;

    [Tooltip("Optional: Description for this upgrade")]
    public string description;
}

[Serializable]
public class StorageSpriteData
{
    [Tooltip("Storage level this sprite represents")]
    public int storageLevel;

    [Tooltip("Sprite to use for this storage level")]
    public Sprite sprite;
}

#endregion