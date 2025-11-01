using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "FacilityData", menuName = "ScriptableObjects/Facility/FacilityData")]
public class FacilityConfig : ScriptableObject
{
    public int FacilityName { get; set; }

    public int FacilityID { get; set; }
    public int Level { get; set; }
    public int Capacity { get; set; }

    public Sprite icon;

    public List<FacilityUpgrades> facilityUpgrades;
}

[System.Serializable]
public class FacilityUpgrades
{
    public int capacityIncrease;
    public int timeReduction;
    public int volunteerIncrease;
}