using System;
using UnityEngine;

/// <summary>
/// Base class for all special mandir save data
/// Contains common timer and status fields
/// </summary>
[Serializable]
public abstract class SpecialMandirSaveDataBase
{
    // Timer data - common to all special mandirs
    public string endRenovationTime = "";
    public string startRenovationTime = "";
    public float originalTotalDuration = 0f;
    public float adSkippedTime = 0f;
    public MandirRenovationStatus mandirRenovationStatus;

    // Abstract properties - must be implemented by derived classes
    public abstract int Level { get; set; }
    public abstract bool IsUnlocked { get; set; }
}