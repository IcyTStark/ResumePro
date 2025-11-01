using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class GaneshaSaveData
{
    [Header("Renovation Data")]
    public string endRenovationTime = "";
    public string startRenovationTime = "";
    public float originalTotalDuration = 0f;
    public float adSkippedTime = 0f;
    public int currentRenovatingDivinity = 0;
    public List<int> completedRenovations = new List<int>();

    [Header("Facility Data")]
    public int ganeshaLevel = 1;
    public bool isGaneshaUnlocked = false;

    public GaneshaSaveData()
    {
        // Initialize with default values
        completedRenovations = new List<int>();
    }

    public bool HasCompletedRenovation(int divinityLevel)
    {
        return completedRenovations.Contains(divinityLevel);
    }

    public void AddCompletedRenovation(int divinityLevel)
    {
        if (!completedRenovations.Contains(divinityLevel))
        {
            completedRenovations.Add(divinityLevel);
        }
    }

    public void ClearRenovationProgress()
    {
        endRenovationTime = "";
        startRenovationTime = "";
        originalTotalDuration = 0f;
        adSkippedTime = 0f;
        currentRenovatingDivinity = 0;
    }

    public bool IsRenovationInProgress()
    {
        if (string.IsNullOrEmpty(endRenovationTime))
            return false;

        if (DateTime.TryParse(endRenovationTime, out var endTime))
        {
            return DateTime.UtcNow < endTime;
        }

        return false;
    }
}
