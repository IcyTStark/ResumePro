using System;
using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[Serializable]
public class FacilityUnlockPriceByType
{
    public FacilityTypes facilityType;
    public List<long> unlockPrice;
}

[CreateAssetMenu(fileName = "FacilityUnlockPriceSO", menuName = "ScriptableObjects/Facility/FacilityUnlockPriceSO")]
public class FacilityUnlockPriceSO : FirebaseAsset
{
    [Header("Facility Price Holders: ")]
    [SerializeField] private List<FacilityUnlockPriceByType> facilityUnlockPrices;

    public List<FacilityUnlockPriceByType> FacilityUnlockPrices => facilityUnlockPrices;
}