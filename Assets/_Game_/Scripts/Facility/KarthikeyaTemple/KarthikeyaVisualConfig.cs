using NaughtyAttributes;
using System;
using System.Runtime.Serialization;
using UnityEngine;

[CreateAssetMenu(fileName = "KarthikeyaVisualConfig", menuName = "ScriptableObjects/Facility/KarthikeyaVisualConfig")]
public class KarthikeyaVisualConfig : ScriptableObject
{
    [Header("Visual Configurations by Level")]
    [SerializeField] private KarthikeyaLevelVisuals[] levelVisuals;

    [Header("Fallback Visuals")]
    [SerializeField] private KarthikeyaLevelVisuals defaultVisuals;

    public KarthikeyaLevelVisuals GetVisualsForLevel(int level)
    {
        // Clamp level to valid range
        if (levelVisuals == null || levelVisuals.Length == 0)
        {
            Debug.LogWarning($"[KarthikeyaVisualConfig] No level visuals configured, using default");
            return defaultVisuals;
        }

        // Find exact level match first
        foreach (var visual in levelVisuals)
        {
            if (visual.level == level)
                return visual;
        }

        // If no exact match, find the highest level that's <= requested level
        KarthikeyaLevelVisuals bestMatch = null;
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
}

[Serializable]
public class KarthikeyaLevelVisuals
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
