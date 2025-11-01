using System;
using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using Utils.ServiceLocator;

[CreateAssetMenu(fileName = "RathyatraConfig", menuName = "ScriptableObjects/Parameters/RathyatraConfig")]
public class RathyatraConfig : FirebaseAsset
{
    [Header("Event Config: ")]
    [SerializeField] private bool isEventActive = false;
    [SerializeField] private string unlockMissionID;
    [SerializeField] private int offeringPerToken;
    [SerializeField] private List<int> devoteeVisitCountToOfferAnOffering;
    [SerializeField] private long eventTargetValue;
    [SerializeField] private float offeringToPunyaConversionMultiplier;
    [SerializeField] private int numberOfRounds;

    public bool IsEventActive => isEventActive;
    public string UnlockMissionID => unlockMissionID;
    public int OfferingPerToken => offeringPerToken;
    public IReadOnlyList<int> DevoteeVisitCountToOfferAnOffering => devoteeVisitCountToOfferAnOffering; 
    public long EventTargetValue => eventTargetValue;
    public float OfferingToPunyaConversionMultiplier => offeringToPunyaConversionMultiplier;
    public int NumberOfRounds => numberOfRounds;

    /// <summary>
    /// Return the DevoteeCount it takes to offer an offering based on the devinity
    /// </summary>
    /// <returns></returns>
    public int ReturnDevoteeVisitCountBasedOnDivinityLevel()
    {
        try
        {
            var gameData = SaveSystemHelper.GameData.Data;
            var divinityLevel = gameData.divinityLevel;

            return devoteeVisitCountToOfferAnOffering[divinityLevel];
        }
        catch(Exception ex)
        {
            Debug.LogException(ex);
            return devoteeVisitCountToOfferAnOffering[0];
        }
    }

    public int ReturnRewardValue(int offeringCollected)
    {
        var gameData = SaveSystemHelper.GameData.Data;
        var divinityLevel = gameData.divinityLevel;

        var rathyatra = ServiceLocator.GetService<Rathyatra>();
        var numberOfCirclesCompleted = rathyatra.RathCirclesCompleted;

        if (numberOfCirclesCompleted == 0)
        {
            numberOfCirclesCompleted = 1;
        }

        var rewardValue = Mathf.RoundToInt(offeringCollected * divinityLevel * offeringToPunyaConversionMultiplier * numberOfCirclesCompleted);
        return rewardValue;
    }
}