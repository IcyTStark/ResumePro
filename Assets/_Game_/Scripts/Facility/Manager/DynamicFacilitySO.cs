using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[System.Serializable]
public class FacilityUnlockDetails
{
    public FacilityTypes facilityType;
    public int unlockLevel;
    public bool isUnlockedByDefault;
    public string locaKey;
}

[CreateAssetMenu(fileName = "DynamicFacility", menuName = "ScriptableObjects/Parameters/DynamicFacility")]
public class DynamicFacilitySO : FirebaseAsset
{
    public List<FacilityUnlockDetails> facilityUnlockDetails;
}