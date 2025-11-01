using System;
using UnityEngine;

[Serializable]
public class DevoteeData
{
    [Header("Devotee Type: ")]
    public DevoteeType devoteeType;

    [Header("Devotee Params: ")]
    public int devoteeID;
    public float movementSpeed;

    [Header("Devotee Appearance: ")]
    public GameObject devoteeAppearance;

    [Header("Devotee Movement State: ")]
    public DevoteeMovementState devoteeMovementState;

    [Header("Devotee Activity State: ")]
    public DevoteeActivityState devoteeActivityState;

    [Header("Spawn Point: ")]
    public Transform devoteeSpawnPoint;
    public Transform devoteeExitPoint;
}
