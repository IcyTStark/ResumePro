using System;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[Serializable]
public class GaneshaRenovationData
{
    public int divinityLevel;
    public int renovationTimeInSeconds;
}

public class GaneshUnlockConfigSO : FirebaseAsset
{
    [Header("Renovation Configuration: ")]
    [SerializeField] private GaneshaRenovationData[] renovationData;

    public GaneshaRenovationData[] RenovationData => renovationData;

    [Header("UI Configuration: ")]
    [SerializeField] private float speedUpTimeInSeconds = 300f; // 5 minutes default
    public float SpeedUpTimeInSeconds => speedUpTimeInSeconds;

    public bool IsRenovationAvailableForDivinity(int divinityLevel)
    {
        foreach (var data in renovationData)
        {
            if (data.divinityLevel == divinityLevel)
                return true;
        }
        return false;
    }

    public int GetRenovationTimeForDivinity(int divinityLevel)
    {
        foreach (var data in renovationData)
        {
            if (data.divinityLevel == divinityLevel)
                return data.renovationTimeInSeconds;
        }
        return 0;
    }

    public int GetNextAvailableDivinityLevel(int currentDivinity)
    {
        int nextLevel = int.MaxValue;
        foreach (var data in renovationData)
        {
            if (data.divinityLevel > currentDivinity && data.divinityLevel < nextLevel)
                nextLevel = data.divinityLevel;
        }
        return nextLevel == int.MaxValue ? -1 : nextLevel;
    }

    public bool HasCompletedAllRenovations(int currentDivinity)
    {
        return GetNextAvailableDivinityLevel(currentDivinity) == -1;
    }

    public int GetHighestDivinityLevel()
    {
        int highest = 0;
        foreach (var data in renovationData)
        {
            if (data.divinityLevel > highest)
                highest = data.divinityLevel;
        }
        return highest;
    }
}