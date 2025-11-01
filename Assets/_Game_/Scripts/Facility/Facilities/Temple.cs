using System.Collections;
using Nukebox.Games.MissionSystem.Core;
using System.Collections.Generic;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;
using PrimaryMeta;
using Nukebox.Input;
using Nukebox.Games.Core;
using Nukebox.Games.Utils;
using System.Threading.Tasks;
using Nukebox.Games.Analytics.Core;
using System;
using NaughtyAttributes;
using Nukebox.Games.MissionSystem;
using Nukebox.Games.GameSaveSystem.Data;

public class Temple : Facility
{
    private IDevoteePrayerManager devoteeVisitMultiplier;
    private Dictionary<IVisitor, Coroutine> activeVisitors = new Dictionary<IVisitor, Coroutine>();

    private const string RenovationSoundSFXString = "Renovation Complete";

    ISignalManager signalManager;

    BoxCollider2D boxCollider2D;

    [SerializeField] private GameObject upgradeCanvas;

    [Header("VFX Dependencies: ")]
    [SerializeField] private GameObject musicVFX;

    [SerializeField] private EconomyConfig config;

    [SerializeField] private Transform cameraFocusPoint;

    protected override void Awake()
    {
        //base.Awake();
        devoteeVisitMultiplier = ServiceLocator.GetService<IDevoteePrayerManager>();
        signalManager = ServiceLocator.GetService<ISignalManager>();

        ServiceLocator.RegisterService(this);

       // upgradeCanvas.SetActive(false);

        isUnlocked = true;

        LoadData();

        OnBuildingUpgraded();

        facilityAnimator ??= GetComponent<FacilityAnimator>();

        var templeCurrentStatus = SaveSystemHelper.Facilities.Data.templeSaveData.currentTempleStatus;

        if (templeCurrentStatus == TempleStatus.RENOVATING)
        {
            int animInt = 1 + (facilityLevel - 1) * 3;
            facilityAnimator.UpgradeTemple(animInt);
        }
        else
        {
            int animInt = (facilityLevel - 1) * 3;
            facilityAnimator.UpgradeTemple(animInt);
        }

        var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
        punyaPerDevoteeServed = (long)(config.TemplePunya * divinityLevel * config.BuildingPunyaMultiplier);
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnDivinityLevelIncreased>(OnBuildingUpgraded);
        signalManager.AddListener<OnTempleRenovationStartedSignal>(TempleRenovationStarted);
        signalManager.AddListener<OnTempleRenovationCompletedSignal>(TempleRenovationCompleted);
        signalManager.AddListener<OnBoosterActivatedSignal>(OnBoosterActivated);
        signalManager.AddListener<OnBoosterResumedSignal>(OnBoosterResumed);
        signalManager.AddListener<OnBoosterStateChanged>(TurnOffTempleMusicVFX);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<OnDivinityLevelIncreased>(OnBuildingUpgraded);
        signalManager.RemoveListener<OnTempleRenovationStartedSignal>(TempleRenovationStarted);
        signalManager.RemoveListener<OnTempleRenovationCompletedSignal>(TempleRenovationCompleted);
        signalManager.RemoveListener<OnBoosterActivatedSignal>(OnBoosterActivated);
        signalManager.RemoveListener<OnBoosterResumedSignal>(OnBoosterResumed);
        signalManager.RemoveListener<OnBoosterStateChanged>(TurnOffTempleMusicVFX);
    }

    private void OnBoosterResumed(OnBoosterResumedSignal signal)
    {
        TurnOnTempleMusicVFX();
    }

    private void OnBoosterActivated(OnBoosterActivatedSignal signal)
    {
        TurnOnTempleMusicVFX();
    }

    private void TurnOnTempleMusicVFX()
    {
        if (musicVFX)
        {
            musicVFX.SetActive(true);
        }
    }

    private void TurnOffTempleMusicVFX(OnBoosterStateChanged signal)
    {
        if (musicVFX)
        {
            musicVFX.SetActive(false);
        }
    }

    private void TempleRenovationStarted(OnTempleRenovationStartedSignal signal = null)
    {
      //  upgradeCanvas.SetActive(true);

        int animInt = 1 + (facilityLevel - 1) * 3;
        facilityAnimator.UpgradeTemple(animInt);
    }

    private void TempleRenovationCompleted(OnTempleRenovationCompletedSignal signal = null)
    {
        GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(true);

        var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
        BringInHUDSignal bringInHUDSignal = new BringInHUDSignal
        {
            moveOutHUD = true
        };

        MoveOutSideHUDSignal moveOutHUDSignal = new()
        {
            moveOutHUD = true
        };

        signalManager?.SendSignal<OpenMandirUpgradeUISignal>();

        signalManager?.SendSignal(bringInHUDSignal);
        signalManager?.SendSignal(moveOutHUDSignal);

        //var divinityLevel = SaveManager.Instance.SaveData.gameData.divinityLevel;
        //if (divinityLevel < 6)
        {
            var camera = ServiceLocator.GetService<CameraMovement>();

            var zoomLevel = ((TempleFacilityFacingConfigSO)facilityPrefabsBasedOnFacing)
                .ReturnZoomLevelBasedOnDivinity();

            camera.PanCameraToTargetDestination(
                target: cameraFocusPoint,
                zoomLevel: zoomLevel,
                shouldLockCamera: false,
                callback: OnRenovationComplete,
                useWorldOffset: false);
        }
        //else
        //{
        //    OnRenovationComplete();
        //}
    }

    [Button]
    private void TestTemplePan()
    {
        var camera = ServiceLocator.GetService<CameraMovement>();

        var zoomLevel = ((TempleFacilityFacingConfigSO)facilityPrefabsBasedOnFacing)
            .ReturnZoomLevelBasedOnDivinity();

        camera.PanCameraToTargetDestination(
            target: cameraFocusPoint,
            zoomLevel: zoomLevel,
            shouldLockCamera: false,
            callback: null,
            useWorldOffset: false);
    }

    private void OnRenovationComplete()
    {
    //    upgradeCanvas.SetActive(false);

        int animInt = 2 + (facilityLevel - 1) * 3;
        facilityAnimator.UpgradeTemple(animInt);

        //var divinityLevel = SaveManager.Instance.SaveData.gameData.divinityLevel;
        //if (divinityLevel < 6)
        {
            var templeUpgradeManager = ServiceLocator.GetService<TempleUpgradeManager>();
            templeUpgradeManager.IncreamentDivinityLevel();
        }
    }

    public override void OnVisitorEntered(IVisitor visitor)
    {
        Coroutine visitorCoroutine = StartCoroutine(ProcessVisitor(visitor));
        activeVisitors[visitor] = visitorCoroutine;

        currentCapacityCount++;
        //facilityWorldUIHandler?.UpdateCapacityUI();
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
        //facilityWorldUIHandler?.UpdateCapacityUI();

        activeVisitors.Remove(visitor);

        signalManager ??= ServiceLocator.GetService<ISignalManager>();
        GenerateRevenue();

        if (visitor is DevoteeStateManager devotee)
        {
            signalManager.SendSignal(new OnDevoteeExitedFromTemple()); //For rathyatra Event

            OnDevoteeProcessingSignal signal = new()
            {
                devotee = devotee,
                isFromTemple = true,
                exitPointTransform = facilityExitPoint
            };
            signalManager.SendSignal(signal);
        }
        else if (visitor is SaadhuStateManager saadhu)
        {
            OnSaadhuProcessingSignal signal = new()
            {
                saadhu = saadhu,
                isFromTemple = true,
                exitPointTransform = facilityExitPoint
            };
            signalManager.SendSignal(signal);
        }
    }

    protected override void OpenUpgradeMenu()
    {
        PlayTapSFXForFacility();

        //This is not required anymore
        //CustomDebug.Log(GetType().Name, "Open Temple Upgrade Menu");

        //var signalManager = ServiceLocator.GetService<ISignalManager>();

        //OpenMandirUpgradeUISignal signal = new();

        //signalManager.SendSignal(signal);
    }

    protected override void OnBuildingUpgraded(OnDivinityLevelIncreased signal = null)
    {
        if (signal != null)
        {
            facilityLevel++;

            var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
            punyaPerDevoteeServed = (long)(config.TemplePunya * divinityLevel * config.BuildingPunyaMultiplier);

            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.LevelUp, AnalyticsProviders.Firebase,
                   new AnalyticsParameter(AnalyticsParameterNames.Building, facilityType.ToString()),
                   new AnalyticsParameter(AnalyticsParameterNames.DivinityLevel, SaveSystemHelper.GameData.Data.divinityLevel));

            SaveData();
            //facilityAnimator.UpgradeTemple((facilityLevel - 1));
        }

        var selectedFacilityBasedOnDirection = this.facilityPrefabsBasedOnFacing.GetUpgradeSpriteBasedOnFacilityDirection(facilityDirection, facilityLevel);

        if (this.facilityPrefabsBasedOnFacing is TempleFacilityFacingConfigSO facilityFacingConfigSO)
        {
            var entryExitPositions = facilityFacingConfigSO.GetEntryExitPositionBasedOnFacingDirection(facilityDirection, facilityLevel);
            UpdateEntryExitPositions(entryExitPositions.entryPosition, entryExitPositions.exitPosition);

            var signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager.SendSignal(new TempleEntryExitPointsChangedSignal { Temple = this });
        }

        facilitySprite.sprite = selectedFacilityBasedOnDirection;

        UpdateCollider();
    }

    public void UpdateCollider()
    {
        if (facilitySprite.sprite == null)
            return;

        boxCollider2D ??= GetComponent<BoxCollider2D>();

        Bounds spriteBounds = facilitySprite.sprite.bounds;

        boxCollider2D.size = spriteBounds.size;
        boxCollider2D.offset = spriteBounds.center;
    }


    // Mission tracking
    private readonly Dictionary<int, string> spawnMissionMap = new()
    {
        //{ 1, "M002" },
        //{ 2, "M009" },
        //{ 3, null } // Placeholder if needed in the future
    };

    private readonly Dictionary<int, string> upgradeMissionMap = new()
    {
        //{ 1, "M004" },
        //{ 2, "M024" },
        //{ 3, "M047" }
    };

    protected override void UpdateSpawnMissionTracker()
    {
        if (spawnMissionMap.TryGetValue(facilityInstanceCount, out string missionId) && missionId != null)
        {
            MissionEvents.OnMissionProgress?.Invoke(missionId, 1);
        }
    }

    protected override void UpdateUpgradeMissionTracker()
    {
        if (upgradeMissionMap.TryGetValue(facilityInstanceCount, out string missionId))
        {
            MissionEvents.OnMissionProgress?.Invoke(missionId, 1);
        }
    }

    protected override void LoadData()
    {
        var facilitySaveMasterData = SaveSystemHelper.Facilities.Data;
        var templeSaveData = facilitySaveMasterData.templeSaveData.templeData;
        capacityLevel = templeSaveData.capacityLevel;
        serveTimeLevel = templeSaveData.serveTimeLevel;
        volunteerLevel = templeSaveData.volunteerLevel;
        specialItemLevel = templeSaveData.specialItemLevel;
        facilityLevel = templeSaveData.facilityLevel;
        isUnlocked = templeSaveData.isFacilityUnlocked;
    }

    protected override void SaveData()
    {
        var facilitySaveMasterData = SaveSystemHelper.Facilities.Data;
        var facilitySaveData = facilitySaveMasterData.templeSaveData.templeData;

        facilitySaveData.capacityLevel = capacityLevel;
        facilitySaveData.serveTimeLevel = serveTimeLevel;
        facilitySaveData.volunteerLevel = volunteerLevel;
        facilitySaveData.specialItemLevel = specialItemLevel;
        facilitySaveData.facilityLevel = facilityLevel;
        facilitySaveData.isFacilityUnlocked = isUnlocked;

        Save();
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

    public void PlayRenovationDoneAudio()
    {
        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager.PlayAudioClip(RenovationSoundSFXString);
    }

    public void FireDoneUpgradingSignal()
    {
        GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(false);

        signalManager.SendSignal(new OnTempleUpgradeAnimationCompleteSignal());
    }
}

public class OnDevoteeExitedFromTemple
{

}