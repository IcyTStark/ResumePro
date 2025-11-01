using System;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;
using Nukebox.Games.FTUE.Controller;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.MissionSystem.Core;
using UnityEngine;
using Utils.ServiceLocator;

public class KarthikeyaPopStateHandler : FacilityPopupStateHandler
{
    [SerializeField] private KarthikeyaConfigSO karthikeyaConfigSO;

    [SerializeField] private GameObject renovationTimerParent;
    [SerializeField] private GameObject renovationButtonParent;

    protected override void Awake()
    {
        base.Awake();
    }

    protected override void Start()
    {
        base.Start();

        if (renovationTimerParent != null) renovationTimerParent.SetActive(false);
        if (renovationButtonParent != null) renovationButtonParent.SetActive(false);
        if (visitParent != null) visitParent.SetActive(false);

        UpdateUIBasedOnState();
    }

    

    protected override void OnEnable()
    {
        base.OnEnable();

        signalManager?.AddListener<OnKarthikeyaBuildingUpdatedSignal>(OnRenovationComplete);
        signalManager?.AddListener<OnSpecialMandirTimerCompleted>(OnTimerCompleted);

        UpdateUIBasedOnState();
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        signalManager?.RemoveListener<OnKarthikeyaBuildingUpdatedSignal>(OnRenovationComplete);
        signalManager?.RemoveListener<OnSpecialMandirTimerCompleted>(OnTimerCompleted);
    }

    private void OnRenovationComplete(OnKarthikeyaBuildingUpdatedSignal signal)
    {
        UpdateUIBasedOnState();
    }

    private void OnTimerCompleted(OnSpecialMandirTimerCompleted signal)
    {
        if (signal.facility == FacilityTypes.KARTHIKEYA)
        {
            UpdateUIBasedOnState();
        }
    }

    protected override void UpdateUIBasedOnState()
    {
        var karthikeyaSaveData = SaveSystemHelper.KarthikeyaSaveData?.Data;
        if (karthikeyaSaveData == null)
        {
            Debug.LogWarning("[KarthikeyaPopup] Save data is null");
            return;
        }

        var karthikeyaBuilding = ServiceLocator.GetService<Karthikeya>();
        if (karthikeyaBuilding == null)
        {
            Debug.LogWarning("[KarthikeyaPopup] Building reference is null");
            return;
        }

        int currentLevel = karthikeyaBuilding.FacilityLevel;
        int maxLevel = karthikeyaConfigSO.MaxLevel;
        var renovationStatus = karthikeyaSaveData.mandirRenovationStatus;

        Debug.Log($"[KarthikeyaPopup] UpdateUI - Level: {currentLevel}/{maxLevel}, Status: {renovationStatus}");

        bool showRenovateButton = currentLevel < maxLevel &&
                                  renovationStatus == MandirRenovationStatus.NOT_STARTERD;

        bool showTimer = renovationStatus == MandirRenovationStatus.IN_PROGRESS;

        bool showVisit = currentLevel >= maxLevel;

        if (renovationButtonParent != null)
            renovationButtonParent.SetActive(showRenovateButton);

        if (renovationTimerParent != null)
            renovationTimerParent.SetActive(showTimer);

        if (visitParent != null)
            visitParent.SetActive(showVisit);

        Debug.Log($"[KarthikeyaPopup] UI State - Renovate: {showRenovateButton}, Timer: {showTimer}, Visit: {showVisit}");
    }

    protected override void OnRenovateClicked()
    {
        var karthikeyanTemple = ServiceLocator.GetService<Karthikeya>();
        var karthikeyanFacilityLevel = karthikeyanTemple.FacilityLevel;

        var unlockPrice = karthikeyaConfigSO.UpgradeValues[karthikeyanFacilityLevel - 1];

        if (!EconomyManager.Instance.SpendCurrency(CurrencyType.punya, unlockPrice))
            return;

        var specialMandirSpawnManager = ServiceLocator.GetService<SpecialMandirSpawnManager>();
        if (specialMandirSpawnManager == null)
            return;

        specialMandirSpawnManager.StartRenovationTimer(FacilityTypes.KARTHIKEYA);

        UpdateUIBasedOnState();
    }

    protected override void OnVisitClicked()
    {
        OnKarthikeyaVisitButtonClickedSignal signal = new();

        TriggerVisitMission();

        signalManager?.SendSignal(signal);

        LogAnalytics();
    }

    protected override void TriggerVisitMission()
    {
        if (deilVisitMissionConfig == null)
        {
            Debug.LogWarning("DeityVisitMissionConfig not assigned!");
            return;
        }

        GameData gameData = SaveSystemHelper.GameData?.Data;
        if (gameData == null) return;

        int currentDivinityLevel = gameData.divinityLevel;

        string missionId = deilVisitMissionConfig.GetKarthikeyaVisitMissionForLevel(currentDivinityLevel);

        if (!string.IsNullOrEmpty(missionId))
        {
            MissionEvents.OnMissionProgress?.Invoke(missionId, 1);
            Debug.Log($"Triggered Karthikeya visit mission {missionId} at divinity level {currentDivinityLevel}");
        }
    }
}