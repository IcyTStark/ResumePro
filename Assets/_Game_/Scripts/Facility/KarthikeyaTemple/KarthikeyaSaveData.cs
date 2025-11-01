using System;
using UnityEngine;

[Serializable]
public class KarthikeyaSaveData : SpecialMandirSaveDataBase
{
    [Header("Facility Data")]
    public int karthikeyaLevel = 1;
    public bool isKarthikeyaUnlocked = false;

    // Implement abstract properties
    public override int Level
    {
        get => karthikeyaLevel;
        set => karthikeyaLevel = value;
    }

    public override bool IsUnlocked
    {
        get => isKarthikeyaUnlocked;
        set => isKarthikeyaUnlocked = value;
    }
}