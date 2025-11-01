using UnityEngine;
using System;
using NaughtyAttributes;

[Serializable]
public class GaneshaLevelVisuals
{
    [Header("Level Info")]
    [ReadOnly] public int level;

    [Header("UI Images")]
    [ShowAssetPreview] public Sprite backgroundImage;
    [ShowAssetPreview] public Sprite deityImage;
    [ShowAssetPreview] public Sprite decorationImage;

    [Header("Optional Settings")]
    public Color tintColor = Color.white;
    public bool enableSpecialEffects = false;
}

[CreateAssetMenu(fileName = "GaneshaVisualConfig", menuName = "ScriptableObjects/Facility/GaneshaVisualConfig")]
public class GaneshaVisualConfig : ScriptableObject
{
    [Header("Visual Configurations by Level")]
    [SerializeField] private GaneshaLevelVisuals[] levelVisuals;

    [Header("Fallback Visuals")]
    [SerializeField] private GaneshaLevelVisuals defaultVisuals;

    public GaneshaLevelVisuals GetVisualsForLevel(int level)
    {
        // Clamp level to valid range
        if (levelVisuals == null || levelVisuals.Length == 0)
        {
            Debug.LogWarning($"[GaneshaVisualConfig] No level visuals configured, using default");
            return defaultVisuals;
        }

        // Find exact level match first
        foreach (var visual in levelVisuals)
        {
            if (visual.level == level)
                return visual;
        }

        // If no exact match, find the highest level that's <= requested level
        GaneshaLevelVisuals bestMatch = null;
        foreach (var visual in levelVisuals)
        {
            if (visual.level <= level)
            {
                if (bestMatch == null || visual.level > bestMatch.level)
                    bestMatch = visual;
            }
        }

        // Return best match or default
        return bestMatch ?? defaultVisuals;
    }

    public bool HasVisualsForLevel(int level)
    {
        if (levelVisuals == null) return false;

        foreach (var visual in levelVisuals)
        {
            if (visual.level == level)
                return true;
        }

        return false;
    }

    public int GetMaxConfiguredLevel()
    {
        if (levelVisuals == null || levelVisuals.Length == 0)
            return 0;

        int maxLevel = 0;
        foreach (var visual in levelVisuals)
        {
            if (visual.level > maxLevel)
                maxLevel = visual.level;
        }

        return maxLevel;
    }

#if UNITY_EDITOR
    [Button("Auto-Setup Levels")]
    private void AutoSetupLevels()
    {
        if (levelVisuals != null)
        {
            for (int i = 0; i < levelVisuals.Length; i++)
            {
                levelVisuals[i].level = i + 1;
            }
        }
    }

    [Button("Validate Configuration")]
    private void ValidateConfiguration()
    {
        if (levelVisuals == null)
        {
            Debug.LogError("Level visuals array is null!");
            return;
        }

        bool hasErrors = false;

        for (int i = 0; i < levelVisuals.Length; i++)
        {
            var visual = levelVisuals[i];
            if (visual.backgroundImage == null || visual.deityImage == null || visual.decorationImage == null)
            {
                Debug.LogWarning($"Level {visual.level} has missing sprite references!");
                hasErrors = true;
            }
        }

        if (!hasErrors)
        {
            Debug.Log($"Configuration is valid! Configured {levelVisuals.Length} levels (max level: {GetMaxConfiguredLevel()})");
        }
    }
#endif
}