using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore.Manager;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.RemoteConfig;
using UnityEngine;

[Serializable]
public class  GameSaveData
{
    public FeedbackSaveData feedbackSaveData;

    public FacilitySpawnSaveData facilitySpawnSaveData;

    public FacilitiesMasterSaveData facilitiesMasterSaveData;

    public CurrencySaveData currencySaveData;

    public PreferenceSaveData preferenceSaveData;

    public GameData gameData;

    public AnalyticsData analyticsData;

    public BoosterSaveData boosterSaveData;

    public RathyatraSaveData rathyatraSaveData;

    public WallPaperViewSaveData wallPaperViewSaveData;

    public PendingRewardsSaveData pendingRewardsSaveData;

    public DoubleMultiplierSaveData doubleMultiplierSaveData;

    public DonationBoxMasterSaveData donationBoxData;

    public GameSaveData()
    {
        feedbackSaveData = new();
        facilitySpawnSaveData = new();
        facilitiesMasterSaveData = new();
        currencySaveData = new();
        preferenceSaveData = new();
        gameData = new GameData();
        analyticsData = new AnalyticsData();
        boosterSaveData = new BoosterSaveData();
        rathyatraSaveData = new();
        wallPaperViewSaveData = new WallPaperViewSaveData();
        pendingRewardsSaveData = new();
        doubleMultiplierSaveData = new();
        donationBoxData = new DonationBoxMasterSaveData();
    }
}

[Serializable]
public class RathyatraSaveData
{
    [Header("Progress Data")]
    [JsonProperty]
    public int rathyatraLevel = 0;

    [JsonProperty]
    public uint rathMoveCount = 0;

    [JsonProperty]
    public int rathCirclesCompleted = 0;

    [Header("Event State")]
    [JsonProperty]
    public bool isEventEndPopUpShown = false;

    public RathyatraSaveData()
    {
        rathyatraLevel = 0;
        rathMoveCount = 0;
        rathCirclesCompleted = 0;
        isEventEndPopUpShown = false;
    }
}

[Serializable]
public class DoubleMultiplierSaveData
{
    [JsonProperty]
    public string endDoublePunyaTime;
    [JsonProperty]
    public string startDoublePunyaTime;

    [JsonProperty]
    public float originalTotalDuration;
    [JsonProperty]
    public float adSkippedTime;

    public DoubleMultiplierSaveData()
    {
        startDoublePunyaTime = string.Empty;
        endDoublePunyaTime = string.Empty;

        originalTotalDuration = 0;
        adSkippedTime = 0;
    }
}

[Serializable]
public class FacilitiesMasterSaveData
{
    [JsonProperty]
    public List<FacilityData> facilityData;
    [JsonProperty]
    public TempleSaveData templeSaveData;

    [JsonProperty]
    public int shivaFacilityLevel;
    [JsonProperty]
    public bool isShivaStatueUnlocked;

    [JsonProperty]
    public GaneshaSaveData ganeshaSaveData;

    public FacilitiesMasterSaveData()
    {
        facilityData = new();

        templeSaveData = new()
        {
            templeData = new()
            {
                facilityLevel = 1,
                isFacilityUnlocked = true,
                capacityLevel = 0,
                volunteerLevel = 0,
                specialItemLevel = 0,
                serveTimeLevel = 0,
            },
            startRenovationTime = string.Empty,
            endRenovationTime = string.Empty,
            currentTempleStatus = TempleStatus.WAITING_FOR_MISSION_COMPLETION

        };

        shivaFacilityLevel = 1;
        isShivaStatueUnlocked = false;

        ganeshaSaveData = new();
    }
}

[Serializable]
public class FacilityData
{
    public FacilityTypes facilityType;
    public List<FacilitySaveData> facilitySaveData;

    public FacilityData()
    {
        facilitySaveData = new();
    }
}

[Serializable]
public class TempleSaveData
{
    public FacilitySaveData templeData;
    public string endRenovationTime;
    public string startRenovationTime;
    public TempleStatus currentTempleStatus;

    public float originalTotalDuration;
    public float adSkippedTime;
}

[Serializable]
public class FacilitySaveData
{
    public bool isFacilityUnlocked;
    public int capacityLevel;
    public int serveTimeLevel;
    public int volunteerLevel;
    public int specialItemLevel;
    public int facilityLevel;


    // DonationBox specific fields
    public int storageLevel;
    public long currentStoredPunya;
    public string lastActiveTime;

    public FacilitySaveData()
    {
        isFacilityUnlocked = false;
        capacityLevel = 0;
        serveTimeLevel = 0;
        volunteerLevel = 0;
        specialItemLevel = 0;
        facilityLevel = 1;
    }
}

//public class FacilitySaveData
//{
//    public int capacityLevel;
//    public float serveTimeLevel;
//    public int volunteerLevel;
//    public int specialItemLevel;
//}

[Serializable]
public class WallPaperViewSaveData
{
    [Header("Divinity Interaction")]
    [JsonProperty]
    public int lastInteractedDivinity = 0;
}
