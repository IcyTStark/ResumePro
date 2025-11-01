using System;
using DG.Tweening;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.WelcomeBack;
using UnityEngine;

[CreateAssetMenu(fileName = "EconomyConfig", menuName = "ScriptableObjects/Parameters/EconomyConfig")]
public class EconomyConfig : FirebaseAsset
{
    [SerializeField] private float basePunya; //P
    [SerializeField] private float aartiBasePunya; //A
    [SerializeField] private float divinityMultiplier; //n
    [SerializeField] private float saadhuMultiplier; //m
    [SerializeField] private float noticeMultiplier; //o --> t is timeTake & D is divinty
    [SerializeField] private float aartiPunyaMultiplier;

    [SerializeField] private float awayFromGameThresholdSecondsMin;
    [SerializeField] private float awayFromGameThresholdSecondsMax;
    [SerializeField] private int divinityLevelToShowOfflineCollectionPopup = 1;
    [SerializeField] private float AartiTimeExponent = 2f;

    [SerializeField] private int templePunya;
    [SerializeField] private int satsangPunya;
    [SerializeField] private int shivaStatuePunya;
    [SerializeField] private int ganeshaPunya;

    [SerializeField] private float buildingPunyaMultiplier;

    public float BasePunya => basePunya;
    public float AartiBasePunya => aartiBasePunya;
    public float DivinityMultiplier => divinityMultiplier;
    public float SaadhuMultiplier => saadhuMultiplier;
    public float NoticeMultiplier => noticeMultiplier;
    public float AartiPunyaMultiplier => aartiPunyaMultiplier;
    public float AwayFromGameThresholdSeconds => awayFromGameThresholdSecondsMin;
    public int DivinityLevelToShowOfflineCollectionPopup => divinityLevelToShowOfflineCollectionPopup;

    public int TemplePunya { get => templePunya; }
    public int SatsangPunya { get => satsangPunya;}
    public int ShivaStatuePunya { get => shivaStatuePunya;  }
    public int GaneshaPunya { get => ganeshaPunya; }
    public float BuildingPunyaMultiplier { get => buildingPunyaMultiplier; }

    private int CalculateReward(float multiplier, double timeSpend)
    {
        var gameData = SaveSystemHelper.GameData.Data;
        if (gameData == null) return 0;
        var divinityLevel = gameData.divinityLevel;
        var currentTimeSpentInGame = TimeConverter.ConvertSecondsToMinutes(timeSpend);

        double reward = (divinityLevel + (divinityLevel * multiplier)) * basePunya * (currentTimeSpentInGame * currentTimeSpentInGame);

        return (int)Math.Ceiling(reward);
    }

    public int ReturnSaadhuAdReward()
    {
        var timeSpentInGame = GameManager.Instance.TimeSpenInGame;
        return CalculateReward(saadhuMultiplier, timeSpentInGame);
    }

    public int ReturnAartiReward()
    {
        var timeSpentInGame = GameManager.Instance.TimeSpenInGame;
        var currentTimeSpentInGame = TimeConverter.ConvertSecondsToMinutes(timeSpentInGame);

        var gameData = SaveSystemHelper.GameData.Data;
        if (gameData == null) return 0;
        var divinityLevel = gameData.divinityLevel;

        var timePlayedRaised = Math.Pow(currentTimeSpentInGame, AartiTimeExponent);

        var aartiMultiplier = AartiBasePunya + (aartiPunyaMultiplier * divinityLevel * timePlayedRaised); 

        return (int)Math.Ceiling(aartiMultiplier);
    }

    public int ReturnPublicBoardAdReward()
    {
        var timeSpentInGame = GameManager.Instance.TimeSpenInGame;
        return CalculateReward(noticeMultiplier, timeSpentInGame);
    }

    public int ReturnIdleAdReward()
    {
        return CalculateReward(divinityMultiplier,Math.Clamp(AFKTimeTracker.GetAFKDuration().TotalSeconds,awayFromGameThresholdSecondsMin, awayFromGameThresholdSecondsMax));
    }
}