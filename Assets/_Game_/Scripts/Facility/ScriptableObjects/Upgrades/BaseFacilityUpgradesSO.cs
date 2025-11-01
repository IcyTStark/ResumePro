using UnityEngine;
using System.Collections.Generic;
using System;
using NaughtyAttributes;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;

[Serializable]
public class InstanceUpgradeData
{
    [Header("Instance Specific Data")]
    public int instanceId; // 1, 2, 3 for A, B, C
    public string instanceName; // "A", "B", "C"

    [Header("Punya Per Visit")]
    public int punyaAwardedPerServe;

    [Header("Capacity")]
    public int defaultCapacity;
    public List<UpgradeData<int>> capacity = new List<UpgradeData<int>>();

    [Header("Serve Time")]
    public float defaultServeTime;
    public List<UpgradeData<float>> serveTime = new List<UpgradeData<float>>();
    public int serveTimeCycles;

    [Header("Volunteers")]
    public int defaultVolunteers;
    public List<UpgradeData<int>> volunteers = new List<UpgradeData<int>>();

    [Header("Special Item")]
    public int defaultSpecialItem;
    public List<UpgradeData<int>> specialItem = new List<UpgradeData<int>>();
}

[CreateAssetMenu(fileName = "FacilityUpgradesSO", menuName = "ScriptableObjects/Facility/BaseFacilityUpgradesSO")]
public class BaseFacilityUpgradesSO : FirebaseAsset
{
    [Header("Default Configuration (Fallback)")]
    [SerializeField] private int defaultPunyaAwardedPerServe;

    [Header("Instance Configurations")]
    [SerializeField] private List<InstanceUpgradeData> instanceConfigurations = new List<InstanceUpgradeData>();

    // Legacy properties for backward compatibility
    public int PunyaAwardedPerServe => defaultPunyaAwardedPerServe;

    // Get configuration for specific instance
    private InstanceUpgradeData GetInstanceConfig(int instanceCount)
    {
        var config = instanceConfigurations.Find(x => x.instanceId == instanceCount);
        if (config != null) return config;

        // Return first configuration as fallback
        if (instanceConfigurations.Count > 0)
        {
            Debug.LogWarning($"No configuration found for instance {instanceCount}, using default configuration");
            return instanceConfigurations[0];
        }

        Debug.LogError($"No instance configurations found for facility!");
        return null;
    }

    // Instance-specific methods
    public int GetPunyaAwardedPerServe(int instanceCount)
    {
        var config = GetInstanceConfig(instanceCount);
        return config?.punyaAwardedPerServe ?? defaultPunyaAwardedPerServe;
    }

    public (int capacityValue, long upgradeCost) GetCapacityForLevel(int level, int instanceCount)
    {
        var config = GetInstanceConfig(instanceCount);
        if (config == null) return (0, 0);

        int currentLevelIndex = level - 1;
        int nextLevelIndex = level;

        int capacityItemValue = IsLevelGreaterThanZero(level) ? config.defaultCapacity :
            (currentLevelIndex < config.capacity.Count ? config.capacity[currentLevelIndex].value : config.defaultCapacity);
        long upgradeCost = (nextLevelIndex < config.capacity.Count) ? config.capacity[nextLevelIndex].punyaCost : 0;

        return (capacityItemValue, upgradeCost);
    }

    public (float serveTimeValue, long upgradeCost) GetServeTimeForLevel(int level, int instanceCount)
    {
        var config = GetInstanceConfig(instanceCount);
        if (config == null) return (0, 0);

        int currentLevelIndex = level - 1;
        int nextLevelIndex = level;

        float serveTimeValue = IsLevelGreaterThanZero(level) ? config.defaultServeTime :
            (currentLevelIndex < config.serveTime.Count ? config.serveTime[currentLevelIndex].value : config.defaultServeTime);
        long upgradeCost = (nextLevelIndex < config.serveTime.Count) ? config.serveTime[nextLevelIndex].punyaCost : 0;

        return (serveTimeValue, upgradeCost);
    }

    public (int volunteers, long upgradeCost) GetVolunteerForLevel(int level, int instanceCount)
    {
        var config = GetInstanceConfig(instanceCount);
        if (config == null) return (0, 0);

        int currentLevelIndex = level - 1;
        int nextLevelIndex = level;

        int volunteersItemValue = IsLevelGreaterThanZero(level) ? config.defaultVolunteers :
            (currentLevelIndex < config.volunteers.Count ? config.volunteers[currentLevelIndex].value : config.defaultVolunteers);
        long upgradeCost = (nextLevelIndex < config.volunteers.Count) ? config.volunteers[nextLevelIndex].punyaCost : 0;

        return (volunteersItemValue, upgradeCost);
    }

    public (int specialItemValue, long upgradeCost) GetSpecialItemForLevel(int level, int instanceCount)
    {
        var config = GetInstanceConfig(instanceCount);
        if (config == null) return (0, 0);

        int currentLevelIndex = level - 1;
        int nextLevelIndex = level;

        int specialItemValue = IsLevelGreaterThanZero(level) ? config.defaultSpecialItem :
            (currentLevelIndex < config.specialItem.Count ? config.specialItem[currentLevelIndex].value : config.defaultSpecialItem);
        long upgradeCost = (nextLevelIndex < config.specialItem.Count) ? config.specialItem[nextLevelIndex].punyaCost : 0;

        return (specialItemValue, upgradeCost);
    }

    // Get counts for UI purposes
    public int GetCapacityCount(int instanceCount)
    {
        var config = GetInstanceConfig(instanceCount);
        return config?.capacity.Count ?? 0;
    }

    public int GetServeTimeCount(int instanceCount)
    {
        var config = GetInstanceConfig(instanceCount);
        return config?.serveTime.Count ?? 0;
    }

    public int GetVolunteersCount(int instanceCount)
    {
        var config = GetInstanceConfig(instanceCount);
        return config?.volunteers.Count ?? 0;
    }

    public int GetSpecialItemCount(int instanceCount)
    {
        var config = GetInstanceConfig(instanceCount);
        return config?.specialItem.Count ?? 0;
    }

    public int GetServeTimeCycles(int instanceCount)
    {
        var config = GetInstanceConfig(instanceCount);
        return config?.serveTimeCycles ?? 1;
    }

    // Legacy method for backward compatibility
    public (int capacityValue, long upgradeCost) GetCapacityForLevel(int level)
    {
        return GetCapacityForLevel(level, 1); // Default to instance 1
    }

    protected bool IsLevelGreaterThanZero(int level)
    {
        return level == 0;
    }

    #region Editor Functions
    [Button("Initialize Default Instances", EButtonEnableMode.Editor)]
    public void InitializeDefaultInstances()
    {
        instanceConfigurations.Clear();

        // Create 3 default instances
        for (int i = 1; i <= 3; i++)
        {
            var instance = new InstanceUpgradeData
            {
                instanceId = i,
                instanceName = i == 1 ? "A" : i == 2 ? "B" : "C",
                punyaAwardedPerServe = defaultPunyaAwardedPerServe,
                defaultCapacity = 5,
                defaultServeTime = 10f,
                defaultVolunteers = 1,
                defaultSpecialItem = 0,
                serveTimeCycles = 3,
                capacity = new List<UpgradeData<int>>(),
                serveTime = new List<UpgradeData<float>>(),
                volunteers = new List<UpgradeData<int>>(),
                specialItem = new List<UpgradeData<int>>()
            };

            instanceConfigurations.Add(instance);
        }

        Debug.Log("Initialized 3 default instance configurations");
    }

    [Button("Load Capacity for Selected Instance", EButtonEnableMode.Editor)]
    public void LoadCapacityForInstance()
    {
        if (selectedInstanceForEditing < 1 || selectedInstanceForEditing > instanceConfigurations.Count)
        {
            Debug.LogWarning("Please select a valid instance (1-3)");
            return;
        }

        var config = instanceConfigurations[selectedInstanceForEditing - 1];
        config.capacity.Clear();

        string clipboardData = GUIUtility.systemCopyBuffer;
        if (string.IsNullOrWhiteSpace(clipboardData))
        {
            Debug.LogWarning("Clipboard is empty or contains invalid data.");
            return;
        }

        string[] lines = clipboardData.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

        int successCount = 0;
        foreach (string line in lines)
        {
            string[] values = line.Split('\t');

            if (values.Length < 2)
            {
                Debug.LogWarning($"Invalid data line: {line}");
                continue;
            }

            // Parse capacity value as int, cost as long
            if (int.TryParse(values[0].Trim(), out int capacityValue) &&
                long.TryParse(values[1].Replace(",", "").Trim(), out long punyaCost))
            {
                config.capacity.Add(new UpgradeData<int> { value = capacityValue, punyaCost = punyaCost });
                successCount++;
            }
            else
            {
                Debug.LogWarning($"Failed to parse line: {line}");
                Debug.LogWarning($"  Value 0: '{values[0].Trim()}'");
                Debug.LogWarning($"  Value 1: '{values[1].Replace(",", "").Trim()}'");
            }
        }

        Debug.Log($"Loaded {successCount} capacity entries for instance {selectedInstanceForEditing} (Total lines processed: {lines.Length})");
    }

    [Button("Load ServeTime for Selected Instance", EButtonEnableMode.Editor)]
    public void LoadServeTimeForInstance()
    {
        if (selectedInstanceForEditing < 1 || selectedInstanceForEditing > instanceConfigurations.Count)
        {
            Debug.LogWarning("Please select a valid instance (1-3)");
            return;
        }

        var config = instanceConfigurations[selectedInstanceForEditing - 1];
        config.serveTime.Clear();

        string clipboardData = GUIUtility.systemCopyBuffer;
        if (string.IsNullOrWhiteSpace(clipboardData))
        {
            Debug.LogWarning("Clipboard is empty or contains invalid data.");
            return;
        }

        string[] lines = clipboardData.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

        int successCount = 0;
        foreach (string line in lines)
        {
            string[] values = line.Split('\t');

            if (values.Length < 2)
            {
                Debug.LogWarning($"Invalid data line: {line}");
                continue;
            }

            // Parse serve time as float, cost as long
            if (float.TryParse(values[0].Trim(), out float serveTimeValue) &&
                long.TryParse(values[1].Replace(",", "").Trim(), out long punyaCost))
            {
                config.serveTime.Add(new UpgradeData<float> { value = serveTimeValue, punyaCost = punyaCost });
                successCount++;
            }
            else
            {
                Debug.LogWarning($"Failed to parse line: {line}");
                Debug.LogWarning($"  Value 0: '{values[0].Trim()}'");
                Debug.LogWarning($"  Value 1: '{values[1].Replace(",", "").Trim()}'");
            }
        }

        Debug.Log($"Loaded {successCount} serve time entries for instance {selectedInstanceForEditing} (Total lines processed: {lines.Length})");
    }

    [Button("Load Volunteers for Selected Instance", EButtonEnableMode.Editor)]
    public void LoadVolunteersForInstance()
    {
        if (selectedInstanceForEditing < 1 || selectedInstanceForEditing > instanceConfigurations.Count)
        {
            Debug.LogWarning("Please select a valid instance (1-3)");
            return;
        }

        var config = instanceConfigurations[selectedInstanceForEditing - 1];
        config.volunteers.Clear();

        string clipboardData = GUIUtility.systemCopyBuffer;
        if (string.IsNullOrWhiteSpace(clipboardData))
        {
            Debug.LogWarning("Clipboard is empty or contains invalid data.");
            return;
        }

        string[] lines = clipboardData.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

        int successCount = 0;
        foreach (string line in lines)
        {
            string[] values = line.Split('\t');

            if (values.Length < 2)
            {
                Debug.LogWarning($"Invalid data line: {line}");
                continue;
            }

            // Parse volunteer count as int, cost as long
            if (int.TryParse(values[0].Trim(), out int volunteerValue) &&
                long.TryParse(values[1].Replace(",", "").Trim(), out long punyaCost))
            {
                config.volunteers.Add(new UpgradeData<int> { value = volunteerValue, punyaCost = punyaCost });
                successCount++;
            }
            else
            {
                Debug.LogWarning($"Failed to parse line: {line}");
                Debug.LogWarning($"  Value 0: '{values[0].Trim()}'");
                Debug.LogWarning($"  Value 1: '{values[1].Replace(",", "").Trim()}'");
            }
        }

        Debug.Log($"Loaded {successCount} volunteer entries for instance {selectedInstanceForEditing} (Total lines processed: {lines.Length})");
    }

    [Button("Load Special Item for Selected Instance", EButtonEnableMode.Editor)]
    public void LoadSpecialItemForInstance()
    {
        if (selectedInstanceForEditing < 1 || selectedInstanceForEditing > instanceConfigurations.Count)
        {
            Debug.LogWarning("Please select a valid instance (1-3)");
            return;
        }

        var config = instanceConfigurations[selectedInstanceForEditing - 1];
        config.specialItem.Clear();

        string clipboardData = GUIUtility.systemCopyBuffer;
        if (string.IsNullOrWhiteSpace(clipboardData))
        {
            Debug.LogWarning("Clipboard is empty or contains invalid data.");
            return;
        }

        string[] lines = clipboardData.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

        int successCount = 0;
        foreach (string line in lines)
        {
            string[] values = line.Split('\t');

            if (values.Length < 2)
            {
                Debug.LogWarning($"Invalid data line: {line}");
                continue;
            }

            // Parse special item value as int, cost as long
            if (int.TryParse(values[0].Trim(), out int specialItemValue) &&
                long.TryParse(values[1].Replace(",", "").Trim(), out long punyaCost))
            {
                config.specialItem.Add(new UpgradeData<int> { value = specialItemValue, punyaCost = punyaCost });
                successCount++;
            }
            else
            {
                Debug.LogWarning($"Failed to parse line: {line}");
                Debug.LogWarning($"  Value 0: '{values[0].Trim()}'");
                Debug.LogWarning($"  Value 1: '{values[1].Replace(",", "").Trim()}'");
            }
        }

        Debug.Log($"Loaded {successCount} special item entries for instance {selectedInstanceForEditing} (Total lines processed: {lines.Length})");
    }

    [Header("Editor Helper")]
    [SerializeField, Range(1, 3)] private int selectedInstanceForEditing = 1;

    [Button("Debug Clipboard Content", EButtonEnableMode.Editor)]
    public void DebugClipboardContent()
    {
        string clipboardData = GUIUtility.systemCopyBuffer;
        Debug.Log($"Clipboard Content Length: {clipboardData?.Length ?? 0}");
        Debug.Log($"Clipboard Content: '{clipboardData}'");

        if (!string.IsNullOrEmpty(clipboardData))
        {
            string[] lines = clipboardData.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            Debug.Log($"Number of lines: {lines.Length}");

            for (int i = 0; i < Math.Min(lines.Length, 5); i++)
            {
                string[] values = lines[i].Split('\t');
                Debug.Log($"Line {i}: '{lines[i]}' -> {values.Length} parts");
                for (int j = 0; j < values.Length; j++)
                {
                    Debug.Log($"  Part {j}: '{values[j]}'");
                }
            }
        }
    }
    #endregion
}