using System;
using Nukebox.Games.MissionSystem.Core;
using Nukebox.Input;
using PrimaryMeta;
using System.Collections.Generic;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;
using System.Collections;
using Nukebox.Games.GameSaveSystem.Data;

public class GaneshaTemple : Facility
{
    private IDevoteePrayerManager devoteeVisitMultiplier;
    private Dictionary<IVisitor, Coroutine> activeVisitors = new Dictionary<IVisitor, Coroutine>();

    ISignalManager signalManager;

    [SerializeField] private EconomyConfig config;
    [SerializeField] private GameObject renovationCanvas;

    [Header("VFX Dependencies: ")]
    [SerializeField] private GameObject musicVFX;

    private GaneshaRenovationManager renovationManager;

    protected override void Awake()
    {
        //base.Awake();
        ServiceLocator.RegisterService(this);

        devoteeVisitMultiplier = ServiceLocator.GetService<IDevoteePrayerManager>();
        signalManager = ServiceLocator.GetService<ISignalManager>();

        isUnlocked = true;

        facilityAnimator ??= GetComponent<FacilityAnimator>();

        LoadData();

        var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
        punyaPerDevoteeServed = (long)(config.GaneshaPunya * divinityLevel * config.BuildingPunyaMultiplier);

        // Initialize renovation canvas
        if (renovationCanvas != null)
            renovationCanvas.SetActive(false);

        UpdateFacilityAppearance();

        bool templeCurrentStatus = SaveSystemHelper.Facilities.Data.ganeshaSaveData.IsRenovationInProgress();

        var ganeshaData = SaveSystemHelper.Facilities.Data.ganeshaSaveData;

        int normalInt = (facilityLevel - 1) * 3;
        facilityAnimator.UpgradeTemple(normalInt);

        // If there's no end time set, no renovation was in progress
        if (string.IsNullOrEmpty(ganeshaData.endRenovationTime))
            return;

        // If there's an end time, check if it has passed
        if (DateTime.TryParse(ganeshaData.endRenovationTime, out var endTime))
        {
            if (DateTime.UtcNow >= endTime)
            {
                int renovatingInt = 1 + (facilityLevel - 1) * 3;
                facilityAnimator.UpgradeTemple(renovatingInt);
                return;
            }
        }

        normalInt = (facilityLevel - 1) * 3;
        facilityAnimator.UpgradeTemple(normalInt);

        //        if (templeCurrentStatus)
        //{
        //    int animInt = 1 + (facilityLevel - 1) * 3;
        //    facilityAnimator.UpgradeTemple(animInt);
        //}
        //else
        //{
        //    int animInt = (facilityLevel - 1) * 3;
        //    facilityAnimator.UpgradeTemple(animInt);
        //}
    }

    protected override void Start()
    {
        base.Start();
        renovationManager = ServiceLocator.GetService<GaneshaRenovationManager>();
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnDivinityLevelIncreased>(OnBuildingUpgraded);
        signalManager.AddListener<OnGaneshaRenovationStartedSignal>(OnRenovationStarted);
        signalManager.AddListener<OnGaneshaRenovationCompletedSignal>(OnRenovationCompleted);
        signalManager.AddListener<OnBoosterActivatedSignal>(OnBoosterActivated);
        signalManager.AddListener<OnBoosterResumedSignal>(OnBoosterResumed);
        signalManager.AddListener<OnBoosterStateChanged>(TurnOffGaneshaMusicVFX);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<OnDivinityLevelIncreased>(OnBuildingUpgraded);
        signalManager.RemoveListener<OnGaneshaRenovationStartedSignal>(OnRenovationStarted);
        signalManager.RemoveListener<OnGaneshaRenovationCompletedSignal>(OnRenovationCompleted);
        signalManager.RemoveListener<OnBoosterActivatedSignal>(OnBoosterActivated);
        signalManager.RemoveListener<OnBoosterResumedSignal>(OnBoosterResumed);
        signalManager.RemoveListener<OnBoosterStateChanged>(TurnOffGaneshaMusicVFX);
    }

    public override void OnVisitorEntered(IVisitor visitor)
    {
        Coroutine visitorCoroutine = StartCoroutine(ProcessVisitor(visitor));
        activeVisitors[visitor] = visitorCoroutine;

        currentCapacityCount++;
        facilityWorldUIHandler?.UpdateCapacityUI();
    }

    public override bool IsSpaceAvailableInFacility()
    {
        return true; // Temple always has infinite capacity
    }

    private IEnumerator ProcessVisitor(IVisitor visitor)
    {
        float prayerTime = serveTime * devoteeVisitMultiplier.GetPrayerTimeMultiplier();
        float elapsedTime = 0f;

        while (elapsedTime < prayerTime)
        {
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        currentCapacityCount--;
        facilityWorldUIHandler?.UpdateCapacityUI();

        activeVisitors.Remove(visitor);

        signalManager ??= ServiceLocator.GetService<ISignalManager>();
        GenerateRevenue();

        if (visitor is DevoteeStateManager devotee)
        {
            OnDevoteeProcessingSignal signal = new()
            {
                devotee = devotee,
                exitPointTransform = facilityExitPoint
            };
            signalManager.SendSignal(signal);
        }
        else if (visitor is SaadhuStateManager saadhu)
        {
            OnSaadhuProcessingSignal signal = new()
            {
                saadhu = saadhu,
                exitPointTransform = facilityExitPoint
            };
            signalManager.SendSignal(signal);
        }
    }

    protected override void OnBuildingUpgraded(OnDivinityLevelIncreased signal = null)
    {
        if (signal != null)
        {
            var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
            punyaPerDevoteeServed = (long)(config.GaneshaPunya * divinityLevel * config.BuildingPunyaMultiplier);

            // Update renovation manager status when divinity changes
            if (renovationManager != null)
            {
                renovationManager.UpdateRenovationStatus();
            }
        }
    }

    protected override void OpenUpgradeMenu()
    {
        PlayTapSFXForFacility();

        var signalManager = ServiceLocator.GetService<ISignalManager>();

        OnGaneshaFacilityClickedSignal signal = new();

        signalManager.SendSignal(signal);
    }

    // Renovation handling
    private void OnRenovationStarted(OnGaneshaRenovationStartedSignal signal)
    {
        if (renovationCanvas != null)
            renovationCanvas.SetActive(true);

        int animInt = 1 + (facilityLevel - 1) * 3;
        facilityAnimator.UpgradeTemple(animInt);
    }

    private void OnRenovationCompleted(OnGaneshaRenovationCompletedSignal signal)
    {
        if (renovationCanvas != null)
            renovationCanvas.SetActive(false);

        // Play completion sound
        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager?.PlayAudioClip("Renovation Complete");

        var camera = ServiceLocator.GetService<CameraMovement>();

        camera.PanCameraToTargetDestination(
            target: this.transform,
            zoomLevel: 30f,
            shouldLockCamera: true,
            callback: OnRenovationComplete,
            useWorldOffset: false);
    }

    [SerializeField] private GaneshRenovationMissionConfigSO ganeshRenovationMissionConfig;

    private void TriggerMission()
    {
        if (ganeshRenovationMissionConfig == null)
        {
            ganeshRenovationMissionConfig = Resources.Load<GaneshRenovationMissionConfigSO>("GaneshRenovationMissionConfigSO");
        }

        string missionId = ganeshRenovationMissionConfig.GetMissionIdForLevel(facilityLevel);

        if (!string.IsNullOrEmpty(missionId))
        {
            MissionEvents.OnMissionProgress?.Invoke(missionId, 1);
        }
    }

    private void OnRenovationComplete()
    {
        if (renovationCanvas != null)
            renovationCanvas.SetActive(false);

        int animInt = 2 + (facilityLevel - 1) * 3;
        facilityAnimator.UpgradeTemple(animInt);

        UpdateFacilityAppearance(true);

        var camera = ServiceLocator.GetService<CameraMovement>();
        camera?.HandleCameraLockState(false);
    }

    private void UpdateFacilityAppearance(bool onRenovationComplete = false)
    {
        // Update facility visual based on renovation level
        if(onRenovationComplete)
            facilityLevel++;

        var selectedFacilityBasedOnDirection = this.facilityPrefabsBasedOnFacing?.GetUpgradeSpriteBasedOnFacilityDirection(facilityDirection, facilityLevel);

        if (selectedFacilityBasedOnDirection != null && facilitySprite != null)
        {
            facilitySprite.sprite = selectedFacilityBasedOnDirection;

            //if (onRenovationComplete)
            //{
            //    int animInt = (facilityLevel - 1) * 3;
            //    facilityAnimator.UpgradeTemple(animInt); 
            //}

            TriggerMission();
        }

        // IMPORTANT: Save the data after upgrade
        SaveData();
    }

    protected override void LoadData()
    {
        var facilitySaveMasterData = SaveSystemHelper.Facilities.Data;
        var ganeshaData = facilitySaveMasterData.ganeshaSaveData;

        facilityLevel = ganeshaData.ganeshaLevel;
        isUnlocked = ganeshaData.isGaneshaUnlocked;
    }

    protected override void SaveData()
    {
        var facilitySaveMasterData = SaveSystemHelper.Facilities.Data;
        var ganeshaData = facilitySaveMasterData.ganeshaSaveData;

        ganeshaData.ganeshaLevel = facilityLevel;
        ganeshaData.isGaneshaUnlocked = isUnlocked;

        SaveSystemHelper.Facilities.IsDirty = true;
        Save();
    }

    // Booster VFX handling (similar to Temple)
    private void OnBoosterResumed(OnBoosterResumedSignal signal)
    {
        TurnOnGaneshaMusicVFX();
    }

    private void OnBoosterActivated(OnBoosterActivatedSignal signal)
    {
        TurnOnGaneshaMusicVFX();
    }

    private void TurnOnGaneshaMusicVFX()
    {
        if (musicVFX)
        {
            musicVFX.SetActive(true);
        }
    }

    private void TurnOffGaneshaMusicVFX(OnBoosterStateChanged signal)
    {
        if (musicVFX)
        {
            musicVFX.SetActive(false);
        }
    }

    protected override void UpdateSpawnMissionTracker()
    {
        // Implementation for spawn mission tracking if needed
    }

    protected override void UpdateUpgradeMissionTracker()
    {
        // Implementation for upgrade mission tracking if needed
    }

    private void OnDestroy()
    {
        // Clean up any active coroutines when temple is destroyed
        foreach (var coroutine in activeVisitors.Values)
        {
            if (coroutine != null)
            {
                StopCoroutine(coroutine);
            }
        }
        activeVisitors.Clear();
    }
}