using System.Collections;
using System.Collections.Generic;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Input;
using PrimaryMeta;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

public class ShivaController : Facility
{
    private const string STATEPARAMETER = "State";
    [SerializeField] private Animator shivaFacilityAnimator;
    [SerializeField] private ShivaFacilityConfig shivaFacilityConfig;
    [SerializeField] private GameObject shivaStatue;
    [SerializeField] private GameObject shivaConstruction;
    //[SerializeField] private int facilityLevel = 1;
    private bool hasUnlockedShivaStatue = false;
    private ISignalManager signalManager;

    private IDevoteePrayerManager devoteeVisitMultiplier;
    private Dictionary<IVisitor, Coroutine> activeVisitors = new Dictionary<IVisitor, Coroutine>();

    [SerializeField] private EconomyConfig config;

    protected override void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();

        devoteeVisitMultiplier = ServiceLocator.GetService<IDevoteePrayerManager>();
        signalManager = ServiceLocator.GetService<ISignalManager>();

        var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
        punyaPerDevoteeServed = (long)(config.ShivaStatuePunya * divinityLevel * config.BuildingPunyaMultiplier);
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnDivinityLevelIncreased>(HandleShivaVisibility);
        signalManager.AddListener<OnTempleRenovationStartedSignal>(ShivaStatueRenovationStarted);
        signalManager.AddListener<OnTempleRenovationCompletedSignal>(OnRenovationComplete);
        signalManager.AddListener<OnDivinityLevelIncreased>(OnBuildingUpgraded);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<OnDivinityLevelIncreased>(HandleShivaVisibility);
        signalManager.RemoveListener<OnTempleRenovationStartedSignal>(ShivaStatueRenovationStarted);
        signalManager.RemoveListener<OnTempleRenovationCompletedSignal>(OnRenovationComplete);
        signalManager.RemoveListener<OnDivinityLevelIncreased>(OnBuildingUpgraded);
    }

    protected override void OnBuildingUpgraded(OnDivinityLevelIncreased signal = null)
    {
        if (signal != null)
        {
            var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
            punyaPerDevoteeServed = (long)(config.ShivaStatuePunya * divinityLevel * config.BuildingPunyaMultiplier);
        }
    }

    private void ShivaStatueRenovationStarted(OnTempleRenovationStartedSignal signal = null)
    {
        var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;

        if(divinityLevel >= 8) {
            return;
        }

        bool isShivaStatueUnlocked = divinityLevel >= shivaFacilityConfig.ShivaUnlockLevel;
        if (isShivaStatueUnlocked)
        {
            int maxShivaAnimInt = (facilityLevel - 1) * 3;
            int upgradingShivaAnimInt = 1 + (facilityLevel - 1) * 3;

			int animInt = facilityLevel == 3 ? maxShivaAnimInt : upgradingShivaAnimInt;
            UpgradeShivaStatue(animInt);
        }
    }

    private void OnRenovationComplete(OnTempleRenovationCompletedSignal signal = null)
    {
        var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
        bool isShivaStatueUnlocked = divinityLevel >= shivaFacilityConfig.ShivaUnlockLevel;

        if (isShivaStatueUnlocked && hasUnlockedShivaStatue)
        {
            GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(true);

            var camera = ServiceLocator.GetService<CameraMovement>();

            OnRenovated();

            //camera.PanCameraToTargetDestination(
            //    target: this.transform,
            //    zoomLevel: 40,
            //    shouldLockCamera: false,
            //    callback: OnRenovated);
        }
        else
        {
            OnRenovated();
        }
    }

    private void OnRenovated()
    {
        var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
        bool isShivaStatueUnlocked = divinityLevel >= shivaFacilityConfig.ShivaUnlockLevel;
        if (isShivaStatueUnlocked)
        {
            int animInt = 2 + (facilityLevel - 1) * 3;
            UpgradeShivaStatue(animInt);

            //var templeUpgradeManager = ServiceLocator.GetService<TempleUpgradeManager>();
            //templeUpgradeManager.IncreamentDivinityLevel();
        }
    }

    protected override void Start()
    {
        LoadData();
        HandleShivaStatue();
    }

    private void HandleShivaStatue()
    {
        var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
        punyaPerDevoteeServed = (long)(config.ShivaStatuePunya * divinityLevel * config.BuildingPunyaMultiplier);

        bool isShivaStatueUnlocked = divinityLevel >= shivaFacilityConfig.ShivaUnlockLevel;

        if(isShivaStatueUnlocked && hasUnlockedShivaStatue)
        {
            shivaStatue.SetActive(isShivaStatueUnlocked);
            shivaConstruction.SetActive(!isShivaStatueUnlocked);
        }

        UpgradeShivaStatue((facilityLevel - 1) * 3);
    }

    private void HandleShivaVisibility(OnDivinityLevelIncreased signal = null)
    {
        var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
        bool isShivaStatueUnlocked = divinityLevel >= shivaFacilityConfig.ShivaUnlockLevel;

        bool isFirstTimeUnlock = !SaveSystemHelper.Facilities.Data.isShivaStatueUnlocked;

        if (isShivaStatueUnlocked)
        {
            if (isFirstTimeUnlock)
            {
                hasUnlockedShivaStatue = true;

                HandleShivaStatue();

                SaveData();
            }
            else
            {
                if (divinityLevel < GameManager.MAX_DIVNITY_LEVEL)
                {
                    facilityLevel++;
                    facilityLevel = Mathf.Clamp(facilityLevel, 1, 3);
                }

                //UpgradeShivaStatue((facilityLevel - 1) * 3);

                SaveData();
            }
        }
    }

    public void FireDoneUpgradingSignal()
    {
        GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(false);

        signalManager.SendSignal(new OnTempleUpgradeAnimationCompleteSignal());
    }

    public void UpgradeShivaStatue(int stateValue)
    {
        shivaFacilityAnimator.SetInteger(STATEPARAMETER, stateValue);
    }

    protected override void LoadData()
    {
        var facilitySaveMasterData = SaveSystemHelper.Facilities.Data;
        facilityLevel = facilitySaveMasterData.shivaFacilityLevel;
        facilityLevel = Mathf.Clamp(facilityLevel, 1, 3);
        hasUnlockedShivaStatue = facilitySaveMasterData.isShivaStatueUnlocked;
    }

    protected override void SaveData()
    {
        var facilitySaveMasterData = SaveSystemHelper.Facilities.Data;
        facilitySaveMasterData.isShivaStatueUnlocked = hasUnlockedShivaStatue;
        facilitySaveMasterData.shivaFacilityLevel = facilityLevel;
        Save();
    }

    protected override void UpdateSpawnMissionTracker()
    {
        //throw new System.NotImplementedException();
    }

    protected override void UpdateUpgradeMissionTracker()
    {
        //throw new System.NotImplementedException();
    }

    public override void OnVisitorEntered(IVisitor visitor)
    {
        Coroutine visitorCoroutine = StartCoroutine(ProcessVisitor(visitor));
        activeVisitors.Add(visitor, visitorCoroutine);

        currentCapacityCount++;
        facilityWorldUIHandler?.UpdateCapacityUI();
    }

    public override bool IsSpaceAvailableInFacility()
    {
        return hasUnlockedShivaStatue && facilityLevel == 3; //This is max level for shiva. Hack 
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

        activeVisitors.Remove(visitor);

        signalManager ??= ServiceLocator.GetService<ISignalManager>();
        GenerateRevenue();

        if (visitor is DevoteeStateManager devotee)
        {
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