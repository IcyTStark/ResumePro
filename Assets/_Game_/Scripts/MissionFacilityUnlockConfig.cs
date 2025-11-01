using UnityEngine;
using System;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;

[CreateAssetMenu(fileName = "MissionFacilityUnlockConfig", menuName = "ScriptableObjects/Parameters/MissionFacilityUnlockConfig")]
public class MissionFacilityUnlockConfig : FirebaseAsset
{
    public FacilityUnlockBasedOnDivinityLevel[] facilityUnlockBasedOnDivinityLevel;
}

[Serializable]
public class FacilityUnlockBasedOnDivinityLevel
{   
    public int divinityLevel;
    public FacilityTypes[] facilitiesThatUnlock;
    public TempleUpgradeTypes[] templesThatUnlock;
    //public KarthikeyaUpgradeStage[] karthikeyaThatUnlock;
}

public enum BoosterTypes
{
    Aarthi,
    Bhajan,
    VipDarashan
}

public enum TempleUpgradeTypes
{
    Shiv1,
    Shiv2,
    Shiv3,
    Karthikeya1,
    Karthikeya2,
    Karthikeya3,
    Karthikeya4,
    Karthikeya5
}

//public enum KarthikeyaUpgradeStage
//{
    
//}