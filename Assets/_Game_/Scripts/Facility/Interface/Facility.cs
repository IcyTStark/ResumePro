using UnityEngine;
using NaughtyAttributes;
using Utils.ServiceLocator;
using Utils.Signals;

using NavMeshPlus.Components;

using System.Collections;
using System.Collections.Generic;
using Nukebox.Games.MissionSystem.Core;
using Nukebox.Games.MissionSystem;
using Nukebox.Games.MissionSystem.Interfaces;
using Nukebox.Games.CurrencySystem.Economy;
using UnityEngine.EventSystems;
using Nukebox.Games.CC.Facility.Sounds;
using PrimaryMeta;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Core;
using System.Linq;
using TMPro;
using System;
using Nukebox.Games.Facilities;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.BoosterEffects.Signals;
using Newtonsoft.Json;

[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(FacilityWorldUIHandler))]
[RequireComponent(typeof(NavMeshModifier))]
[RequireComponent(typeof(VFXPlayer))]
public abstract class Facility : MonoBehaviour, IFacility
{
    #region Shoe Locker Mission Trackers
    public Dictionary<int, List<string>> addBhaktsMissions = new Dictionary<int, List<string>>()
{
        {1, new List<string> { "M0136", "M099", "M123" } }

    //{ 1, new List<string> { "M079", "M081", "M095", "M103", "M110", "M0163" } }, // Shoe Locker 1/A
    //{ 2, new List<string> { "M099", "M123", "M0136", } },                                 // Shoe Locker 2/B
    //{ 3, new List<string> { "M097", "M130", "M0168" } }                                  // Shoe Locker 3/C
};

    public Dictionary<int, List<string>> capacityUpgradeMissions = new Dictionary<int, List<string>>()
{
        {1, new List<string> { "M0174", "M086", "M104", "M116" } }

    //{ 1, new List<string> { "M078", "M080", "M094", "M113", "M0178" } },      // Shoe Locker 1/A
    //{ 2, new List<string> { "M086", "M104", "M116", "M0174" } },      // Shoe Locker 2/B
    //{ 3, new List<string> { "M091", "M108", "M119", "M0175" } }                        // Shoe Locker 3/C
};
    #endregion

    #region Souvenir Mission Trackers
    public Dictionary<int, List<string>> souvenirSevakMissions = new Dictionary<int, List<string>>()
{
        {1, new List<string> { "M081", "M0163" } }

    //{ 1, new List<string> { "M079", "M081", "M095", "M103", "M110", "M0163" } }, // Shoe Locker 1/A
    //{ 2, new List<string> { "M099", "M123", "M0136", } },                                 // Shoe Locker 2/B
    //{ 3, new List<string> { "M097", "M130", "M0168" } }                                  // Shoe Locker 3/C
};

    public Dictionary<int, List<string>> souvenirCapacityMission = new Dictionary<int, List<string>>()
{
        {1, new List<string> { "M080", "M094", "M0178" } }

    //{ 1, new List<string> { "M078", "M080", "M094", "M113", "M0178" } },      // Shoe Locker 1/A
    //{ 2, new List<string> { "M086", "M104", "M116", "M0174" } },      // Shoe Locker 2/B
    //{ 3, new List<string> { "M091", "M108", "M119", "M0175" } }                        // Shoe Locker 3/C
};
    #endregion

    #region Flower Shop Mission Trackers
    public Dictionary<int, List<string>> flowerShopAddBhaktsMissions = new Dictionary<int, List<string>>()
    {
        { 1, new List<string> { "M087", "M0164", "M0165" } }            // Flower Shop A
    };

    public Dictionary<int, List<string>> flowerShopAddFlowerMissions = new Dictionary<int, List<string>>()
    {
        { 1, new List<string> { "M0145", "M0146", "M0147" } }
    };

    public Dictionary<int, List<string>> flowerShopCapacityUpgradeMissions = new Dictionary<int, List<string>>()
    {
        { 1, new List<string> { "M100", "M111", "M088" } }
    };
    #endregion

    #region Prasad Counter Mission Trackers 
    public Dictionary<int, List<string>> prasadCounterAddBhaktsMissions = new Dictionary<int, List<string>>()
    {
        { 1, new List<string> { "M083", "M118", "M0166" } },                    // Prasad Counter A
    };

    public Dictionary<int, List<string>> prasadCounterCapacityUpgradeMissions = new Dictionary<int, List<string>>()
    {
        { 1, new List<string> { "M084", "M098", "M112" } }          // Prasad Counter A
    };

    public Dictionary<int, List<string>> prasadCounterPrasadMissions = new Dictionary<int, List<string>>()
    {
        { 1, new List<string> { "M0151", "M0152", "M0153" } }           // Prasad Counter A
    };
    #endregion

    #region Bhojanalaya Mission Trackers

    public Dictionary<int, List<string>> bhojanalayaCapacityUpgradeMissions = new Dictionary<int, List<string>>()
    {
        { 1, new List<string> { "M124" } }
    };


    public Dictionary<int, List<string>> bhojanalayaFoodMissions = new Dictionary<int, List<string>>()
{
    { 1, new List<string> { "M0160", "M0161", "M0162" } },           // Bhojanalaya A
};
    #endregion

    #region Book shop Mission Trackers

    public Dictionary<int, List<string>> bookshopAddBhaktsMissions = new Dictionary<int, List<string>>()
    {
        { 1, new List<string> { "M085", "M095", "M114" } }
    };

    public Dictionary<int, List<string>> bookshopCapacityUpgradeMissions = new Dictionary<int, List<string>>()
    {
        { 1, new List<string> { "M082", "M138", "M115" } }
    };

    public Dictionary<int, List<string>> bookShopBookMissions = new Dictionary<int, List<string>>()
    {
        { 1, new List<string> { "M0142", "M0143", "M0144" } }          // Book Shop
    };
    #endregion

    #region Diya Shop Mission Trackers

    public Dictionary<int, List<string>> diyaShopAddBhaktsMissions = new Dictionary<int, List<string>>()
    {
        { 1, new List<string> { "M092", "M109", "M127" } }
    };

    public Dictionary<int, List<string>> diyaShopCapacityUpgradeMissions = new Dictionary<int, List<string>>()
    {
        { 1, new List<string> { "M096", "M137", "M121" } }
    };

    public Dictionary<int, List<string>> diyaShopDiyaMissions = new Dictionary<int, List<string>>()
    {
        { 1, new List<string> { "M0148", "M0149", "M0150" } }
    };
    #endregion

    #region Cloth shop Mission Trackers
    public Dictionary<int, List<string>> clothShopAddBhaktsMissions = new Dictionary<int, List<string>>()
    {
        { 1, new List<string> { "M089", "M105", "M125" } }
    };

    public Dictionary<int, List<string>> clothShopCapacityUpgradeMissions = new Dictionary<int, List<string>>()
    {
        { 1, new List<string> { "M090", "M139", "M126" } }
    };

    public Dictionary<int, List<string>> clothShopClothMissions = new Dictionary<int, List<string>>()
    {
        { 1, new List<string> { "M0154", "M0155", "M0156" } }
    };


    #endregion

    [Header("Mission Configuration")]
    [SerializeField] private FacilitySpawnMissionConfigSO spawnMissionConfig;
    [SerializeField] private FacilityOtherUpgradesMissionConfigSO missionConfig;

    protected Action OnCapacityUpdatedEvent;
    protected Action OnBhaktHiredEvent;
    protected Action OnSpecialItemUpgradedEvent;

    public int Level { get; protected set; } = 1;

    [Header("Entry & Exit Points: ")]
    [SerializeField] protected Transform facilityEntryPoint;
    public Transform FacilityEntryPoint => facilityEntryPoint;

    [SerializeField] protected Transform facilityExitPoint;
    public Transform FacilityExitPoint => facilityExitPoint;

    [Header("Facility Data: ")]
    [SerializeField] protected FacilityTypes facilityType;
    public FacilityTypes FacilityType => facilityType;

    [SerializeField] private int priorityVisitOrder;
    public int PriorityVisitOrder => priorityVisitOrder;

    [SerializeField] protected int facilityLevel = 1;
    public int FacilityLevel => facilityLevel;

    [SerializeField] private int numberOfUpgrades;

    [ReadOnly][SerializeField] protected float revenue;
    [ReadOnly][SerializeField] protected bool isUnlocked;

    [Header("Capacity Controller: ")]
    [SerializeField] protected int maxCapacityCount;
    public int MaxCapacityCount => maxCapacityCount;

    [SerializeField]
    [ReadOnly] protected int currentCapacityCount;
    public int CurrentCapacityCount
    {
        get => currentCapacityCount;
        set => currentCapacityCount = value;
    }

    [SerializeField] protected int capacityLevel = 0;
    public int CapacityLevel => capacityLevel;

    [SerializeField] protected long currentCapacityUpgradeAmount;
    public long CurrentCapacityUpgradeAmount => currentCapacityUpgradeAmount;

    [Header("Serve Time Controller: ")]
    [SerializeField] protected float serveTime;
    public float ServeTime => serveTime;

    [SerializeField] protected int serveTimeLevel = 0;
    public int ServeTimeLevel => serveTimeLevel;

    private float localServeTime;
    public float LocalServeTime => localServeTime;

    [SerializeField] protected long currentServeTimeUpgradeAmount;
    public long CurrentServeTimeUpgradeAmount => currentServeTimeUpgradeAmount;

    [Header("Volunteer Controller: ")]
    [SerializeField] protected int volunteers;
    public int Volunteers => volunteers;

    [SerializeField] protected int volunteerLevel = 0;
    public int VolunteerLevel => volunteerLevel;

    [SerializeField] protected long currentVolunteerUpgradeAmount;
    public long CurrentVolunteerUpgradeAmount => currentVolunteerUpgradeAmount;

    [Header("Special Time Controller: ")]
    [SerializeField] protected long extraPunyaFromSpecialItem;

    [SerializeField] protected int specialItemLevel = 0;
    public int SpecialItemLevel => specialItemLevel;

    [SerializeField] protected long currentSpecialItemUpgradeAmount;
    public long CurrentSpecialItemUpgradeAmount => currentSpecialItemUpgradeAmount;

    [Header("SO Configs")]
    [SerializeField] protected FacilityUIConfigSO facilityUIConfigSO;
    public FacilityUIConfigSO FacilityUIConfigSO => facilityUIConfigSO;

    [SerializeField] protected BaseFacilityUpgradesSO facilityUpgradeData;
    public BaseFacilityUpgradesSO FacilityUpgradeData => facilityUpgradeData;

    [SerializeField] protected FacilityFacingConfigSo facilityPrefabsBasedOnFacing;
    public FacilityFacingConfigSo FacilityPrefabsBasedOnFacing => facilityPrefabsBasedOnFacing;

    [Header("Cached Reference: ")]
    [ReadOnly][SerializeField] protected FacilityWorldUIHandler facilityWorldUIHandler;

    protected Coroutine serveTimeCouroutine;

    [SerializeField] protected Queue<IVisitor> visitorsQueue = new();
    [SerializeField] protected Queue<IVisitor> visitorsWaitingQueue = new();

    [Header("Visual: ")]
    [SerializeField] protected SpriteRenderer facilitySprite;
    [SerializeField][ReadOnly] protected FacilityDirections facilityDirection;

    [Header("VFX: ")]
    [SerializeField] protected VFXPlayer vfxPlayer;
    [SerializeField] protected GameObject upgradeVFX;

    [SerializeField] protected int facilityInstanceCount;
    public int FacilityInstanceCount => facilityInstanceCount;

    [SerializeField] protected bool hasSpawned;
    public bool HasSpawned => hasSpawned;

    [SerializeField] public long punyaPerDevoteeServed = 5;
    public long PunyaPerDevoteeServed => punyaPerDevoteeServed;

    [SerializeField] protected FacilityAnimator facilityAnimator;
    public FacilityAnimator FacilityAnimatorRef => facilityAnimator;

    [SerializeField] protected Transform shadowsChildren;

    private const string facilityUnlockAudioName = "Facility Unlock";
    private const string facilityUpgradeAudioName = "Upgrade Facility";

    public int VisitorsQueueCount => visitorsQueue.Count;

    [SerializeField] private TextMeshPro instanceText;
    [SerializeField] private GameObject vipBoosterParticle;
    [SerializeField] private GameObject vipBoosterParticleParent;

    protected virtual void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
        signalManager.AddListener<OnBoosterEffectActivatedSignal>(OnBoosterActivated);
        signalManager.AddListener<OnBoosterResumedSignal>(OnBoosterResumed);
        signalManager.AddListener<OnBoosterDeactivatedSignal>(OnBoosterDeactivated);
    }

    protected virtual void OnDestroy()
    {
        signalManager.RemoveListener<OnBoosterEffectActivatedSignal>(OnBoosterActivated);
        signalManager.RemoveListener<OnBoosterResumedSignal>(OnBoosterResumed);
        signalManager.RemoveListener<OnBoosterDeactivatedSignal>(OnBoosterDeactivated);
    }

    private void OnBoosterDeactivated(OnBoosterDeactivatedSignal signal)
    {
        CheckAndSetVIPBoosterVfx();
    }

    private void OnBoosterResumed(OnBoosterResumedSignal signal)
    {
        CheckAndSetVIPBoosterVfx();
    }

    private void OnBoosterActivated(OnBoosterEffectActivatedSignal signal)
    {
        CheckAndSetVIPBoosterVfx();
    }

    private void CheckAndSetVIPBoosterVfx()
    {
        var templeBoosterManager = ServiceLocator.GetService<TempleBoosterManager>();
        if (templeBoosterManager == null || vipBoosterParticle == null || !isUnlocked || vipBoosterParticleParent == null)
            return;

        bool isActive = templeBoosterManager.IsVipDarshanActive();

        // Handle SetActive on the base object
        if (vipBoosterParticle.activeSelf != isActive)
            vipBoosterParticle.SetActive(isActive);

        // Handle Instantiate/Destroy logic
        if (isActive && vipBoosterVfxInstance == null)
        {
            vipBoosterVfxInstance = SimplePool.Spawn(vipBoosterParticle, transform.position, Quaternion.identity);
            vipBoosterVfxInstance.transform.SetParent(vipBoosterParticleParent.transform, worldPositionStays: false);
            vipBoosterVfxInstance.transform.localPosition = Vector3.zero;
        }
        else if (!isActive && vipBoosterVfxInstance != null)
        {
            SimplePool.Despawn(vipBoosterVfxInstance);
            vipBoosterVfxInstance = null;
        }
    }

    protected virtual void Start()
    {
        var facilityManager = ServiceLocator.GetService<FacilityManager>();
        facilityManager.RegisterFacility(this);

        facilityWorldUIHandler ??= GetComponent<FacilityWorldUIHandler>();
        facilityWorldUIHandler.Initialize(this);

        spawnMissionConfig ??= Resources.Load<FacilitySpawnMissionConfigSO>("FacilitySpawnMissionConfigSO");
        missionConfig ??= Resources.Load<FacilityOtherUpgradesMissionConfigSO>("FacilityOtherUpgradesMissionConfigSO");

        bool isSpecialFacility = this is Temple || this is Satsang || this is GaneshaTemple || this is PublicSchool || this is Orphanage || this is ShivaController || this is Karthikeya;

        if (!isSpecialFacility)
        {
            // Use instance-specific punya value
            punyaPerDevoteeServed = facilityUpgradeData.GetPunyaAwardedPerServe(facilityInstanceCount);
        }
    }

    #region Spawn Facility
    public virtual void SpawnUnlockedFacility(Vector3 position, FacilityDirections facilityDirections, int instanceCount)
    {
        var selectedFacilityBasedOnDirection = facilityPrefabsBasedOnFacing.GetPrefabForDirection(facilityDirections);

        GameObject facilityGO = Instantiate(selectedFacilityBasedOnDirection, position, Quaternion.identity);
        facilityGO.name = $"{facilityType} {instanceCount}";

        var facilityComponent = facilityGO.GetComponent<Facility>();
        if (facilityComponent == null)
        {
            Debug.LogError($"Spawned facility prefab is missing 'Facility' component.");
            return;
        }

        facilityComponent.Initialize(position, facilityDirections, instanceCount);
    }

    public virtual void Initialize(Vector3 position, FacilityDirections direction, int count)
    {
        transform.position = position;
        facilityDirection = direction;
        facilityInstanceCount = count;

        facilityAnimator = GetComponent<FacilityAnimator>();
        facilityAnimator?.SpawnFacility();

        facilityWorldUIHandler ??= GetComponent<FacilityWorldUIHandler>();

        spawnMissionConfig ??= Resources.Load<FacilitySpawnMissionConfigSO>("FacilitySpawnMissionConfigSO");

        missionConfig ??= Resources.Load<FacilityOtherUpgradesMissionConfigSO>("FacilityOtherUpgradesMissionConfigSO");

        LoadData();

        isUnlocked = true;

        CheckAndSetVIPBoosterVfx();

        OnBuildingUpgraded();

        SetValuesFromUpgrades();

        UpdateSpawnMissionTracker();

        HandleShadows();

        SetInstanceText();
    }

    protected virtual void SetInstanceText()
    {
        if (!instanceText)
            return;

        var facilityInstanceText = facilityInstanceCount switch
        {
            1 => "A",
            2 => "B",
            3 => "C",
            _ => "A"
        };

        instanceText.text = facilityInstanceText;
    }

    protected virtual void HandleShadows()
    {
        bool isSpecialFacility = this is Temple || this is Satsang || this is GaneshaTemple || this is PublicSchool || this is Orphanage || this is ShivaController || this is Karthikeya;
        if (isSpecialFacility)
            return;

        if (shadowsChildren == null)
            return;

        for (int i = 1; i <= shadowsChildren.childCount; i++)
        {
            shadowsChildren.GetChild((i - 1)).gameObject.SetActive(i == facilityLevel);
        }
    }

    protected virtual void LoadData()
    {
        FacilitiesMasterSaveData facilitySaveMasterData = SaveSystemHelper.Facilities.Data;

        if (facilitySaveMasterData?.facilityData == null)
            return;

        var facilityData = facilitySaveMasterData.facilityData.Find(f => f.facilityType == this.facilityType);
        if (facilityData?.facilitySaveData == null ||
            facilityInstanceCount <= 0 ||
            facilityData.facilitySaveData.Count < facilityInstanceCount)
            return;

        var facilitySaveData = facilityData.facilitySaveData[facilityInstanceCount - 1];
        if (facilitySaveData != null)
        {
            capacityLevel = facilitySaveData.capacityLevel;
            serveTimeLevel = facilitySaveData.serveTimeLevel;
            volunteerLevel = facilitySaveData.volunteerLevel;
            specialItemLevel = facilitySaveData.specialItemLevel;
            facilityLevel = facilitySaveData.facilityLevel;
            isUnlocked = facilitySaveData.isFacilityUnlocked;
        }

        //if (VersionDetector.shouldControlGameLoading)
        //{
        //    SaveData();
        //    return;
        //}

        //if (facilityUpgradeData is FacilityUpgradesSO facilityUpgrades && this is not WaterCleanse)
        //{
        //    bool changed = false;
        //    string context = $"{facilityType}_{facilityInstanceCount}";
        //    string label = $"[UpgradeRemap:{context}]";

        //    Debug.LogError($"{label} Remapping upgrade levels...");

        //    // Use instance-specific counts
        //    int serveTimeMax = facilityUpgrades.GetServeTimeCount(facilityInstanceCount);
        //    if (serveTimeMax > 0)
        //    {
        //        UpgradeLevelUtils.SetIfChanged($"ServeTimeLevel_{context}", serveTimeLevel, ref changed);
        //        int newServeTimeLevel = UpgradeLevelUtils.RemapLevel($"ServeTimeLevel_{context}", $"ServeTimeMaxAtSave_{context}", serveTimeMax);
        //        Debug.LogError($"{label} ServeTime - Old: {serveTimeLevel}, Max: {serveTimeMax}, Remapped: {newServeTimeLevel}");
        //        serveTimeLevel = newServeTimeLevel;

        //        UpgradeLevelUtils.SetIfChanged($"ServeTimeMaxAtSave_{context}", serveTimeMax, ref changed);
        //    }

        //    int capacityMax = facilityUpgrades.GetCapacityCount(facilityInstanceCount);
        //    if (capacityMax > 0)
        //    {
        //        UpgradeLevelUtils.SetIfChanged($"CapacityLevel_{context}", capacityLevel, ref changed);
        //        int newCapacityLevel = UpgradeLevelUtils.RemapLevel($"CapacityLevel_{context}", $"CapacityMaxAtSave_{context}", capacityMax);
        //        Debug.LogError($"{label} Capacity - Old: {capacityLevel}, Max: {capacityMax}, Remapped: {newCapacityLevel}");
        //        capacityLevel = newCapacityLevel;

        //        UpgradeLevelUtils.SetIfChanged($"CapacityMaxAtSave_{context}", capacityMax, ref changed);
        //    }

        //    int volunteerMax = facilityUpgrades.GetVolunteersCount(facilityInstanceCount);
        //    if (volunteerMax > 0)
        //    {
        //        UpgradeLevelUtils.SetIfChanged($"VolunteersLevel_{context}", volunteerLevel, ref changed);
        //        int newVolunteerLevel = UpgradeLevelUtils.RemapLevel($"VolunteersLevel_{context}", $"VolunteersMaxAtSave_{context}", volunteerMax);
        //        Debug.LogError($"{label} Volunteers - Old: {volunteerLevel}, Max: {volunteerMax}, Remapped: {newVolunteerLevel}");
        //        volunteerLevel = newVolunteerLevel;

        //        UpgradeLevelUtils.SetIfChanged($"VolunteersMaxAtSave_{context}", volunteerMax, ref changed);
        //    }

        //    int specialItemMax = facilityUpgrades.GetSpecialItemCount(facilityInstanceCount);
        //    if (specialItemMax > 0)
        //    {
        //        UpgradeLevelUtils.SetIfChanged($"SpecialItemLevel_{context}", specialItemLevel, ref changed);
        //        int newSpecialItemLevel = UpgradeLevelUtils.RemapLevel($"SpecialItemLevel_{context}", $"SpecialItemMaxAtSave_{context}", specialItemMax);
        //        Debug.Log($"{label} SpecialItem - Old: {specialItemLevel}, Max: {specialItemMax}, Remapped: {newSpecialItemLevel}");
        //        specialItemLevel = newSpecialItemLevel;
        //        UpgradeLevelUtils.SetIfChanged($"SpecialItemMaxAtSave_{context}", specialItemMax, ref changed);
        //    }

        //    // Facility Level calculation using instance-specific data
        //    int upgradesPerCycle = serveTimeMax / facilityUpgrades.GetServeTimeCycles(facilityInstanceCount);
        //    facilityLevel = Mathf.Min((serveTimeLevel / upgradesPerCycle) + 1, facilityUpgrades.GetServeTimeCycles(facilityInstanceCount));
        //    Debug.LogError($"{label} FacilityLevel - ServeTimeLevel: {serveTimeLevel}, Upgrades/Cycle: {upgradesPerCycle}, Final Level: {facilityLevel}");

        //    if (changed)
        //    {
        //        Debug.Log($"{label} Upgrade config changed and updated.");
        //    }
        //}

        SaveData();
    }

    protected virtual void SaveData()
    {
        var facilitySaveMasterData = SaveSystemHelper.Facilities.Data;
        if (facilitySaveMasterData?.facilityData == null)
            return;

        var facilityData = facilitySaveMasterData.facilityData.Find(f => f.facilityType == this.facilityType);
        if (facilityData?.facilitySaveData == null ||
            facilityInstanceCount <= 0 ||
            facilityData.facilitySaveData.Count < facilityInstanceCount)
            return;

        var facilitySaveData = facilityData.facilitySaveData[facilityInstanceCount - 1];
        if (facilitySaveData != null)
        {
            facilitySaveData.capacityLevel = capacityLevel;
            facilitySaveData.serveTimeLevel = serveTimeLevel;
            facilitySaveData.volunteerLevel = volunteerLevel;
            facilitySaveData.specialItemLevel = specialItemLevel;
            facilitySaveData.facilityLevel = facilityLevel;
            facilitySaveData.isFacilityUnlocked = isUnlocked;
            SaveSystemHelper.Facilities.Data = facilitySaveMasterData;
            Save();
        }
    }

    protected async void Save()
    {
        SaveSystemHelper.Facilities.MarkAsDirty();
        await SaveSystemHelper.SaveAllDataAsync();
        //await SaveManager.Instance.SaveAsync();
    }

    protected virtual void UpdateSpawnMissionTracker()
    {
        if (spawnMissionConfig == null)
        {
            Debug.LogWarning("FacilitySpawnMissionConfig not assigned!");
            return;
        }

        string missionId = spawnMissionConfig.GetSpawnMissionForFacility(facilityType);

        if (!string.IsNullOrEmpty(missionId))
        {
            bool isExist = GameMissionListener.Instance.MissionManagerLong.IsMissionExist(missionId);
            if (isExist)
            {
                MissionEvents.OnMissionProgress?.Invoke(missionId, 1);
                Debug.Log($"Triggered spawn mission {missionId} for {facilityType}");
            }
        }
        else
        {
            Debug.Log($"No spawn mission configured for {facilityType}");
        }
    }
    #endregion

    #region Upgrade Facility
    public virtual void UpgradeFacility()
    {
        facilityAnimator.UpgradeFacility();

        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager.PlayAudioClip(facilityUpgradeAudioName);

        //PlayUpgradeVFX();

        if (this is not Temple)
        {
            TriggerUpgradeAnalytics();
            OnBuildingUpgraded();
        }

        UpdateUpgradeMissionTracker();

        SaveData();

        HandleShadows();
    }

    private void TriggerUpgradeAnalytics()
    {
        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.LevelUp, AnalyticsProviders.Firebase,
                           new AnalyticsParameter(AnalyticsParameterNames.Building, facilityType.ToString()),
                           new AnalyticsParameter(AnalyticsParameterNames.DivinityLevel, SaveSystemHelper.GameData.Data.divinityLevel));
    }

    protected virtual void PlayTapSFXForFacility()
    {
        var sfxClip = SoundClipDataFetcher.FetchSoundClip(facilityType);
        if (!string.IsNullOrEmpty(sfxClip))
            FeedbackManager.Instance.PlayAudioClip(sfxClip);
    }

    protected abstract void OnBuildingUpgraded(OnDivinityLevelIncreased signal = null);

    protected virtual void PlayUpgradeVFX()
    {
        //Play VFX Here
        vfxPlayer.PlayVFX(upgradeVFX, 2f);
    }

    protected virtual void UpdateUpgradeMissionTracker()
    {

    }

    #endregion

    #region Upgrade Values
    public virtual void UpgradeCapacity()
    {
        int maxCapacityCount = facilityUpgradeData.GetCapacityCount(facilityInstanceCount);

        if (capacityLevel <= maxCapacityCount - 1)
        {
            //AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.N_item_purchase, AnalyticsProviders.Firebase,
            //       new AnalyticsParameter(AnalyticsParameterNames.UpgradeType, "capacity"),
            //       new AnalyticsParameter(AnalyticsParameterNames.Facility, AnalyticsEventNames.GetFacilityName(facilityType, FacilityInstanceCount)),
            //       new AnalyticsParameter(AnalyticsParameterNames.PunyaSpent, currentCapacityUpgradeAmount));

            capacityLevel++;
            SetValuesFromUpgrades();
            facilityWorldUIHandler.UpdateCapacityUI();

            var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            feedbackManager.PlayAudioClip(facilityUnlockAudioName);

            OnCapacityUpdatedEvent?.Invoke();

            int maxCapacityCountUpdated = facilityUpgradeData.GetCapacityCount(facilityInstanceCount);
            if (capacityLevel == maxCapacityCountUpdated)
            {
                facilityAnimator.PlayMinorUpgrade();
            }
        }

        SaveData();
    }

    public virtual void UpgradeServeTime()
    {
        if (facilityUpgradeData is FacilityUpgradesSO facilityUpgrades)
        {
            int maxServeTimeCount = facilityUpgrades.GetServeTimeCount(facilityInstanceCount);

            if (serveTimeLevel <= maxServeTimeCount - 1)
            {
                //AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.N_item_purchase, AnalyticsProviders.Firebase,
                //   new AnalyticsParameter(AnalyticsParameterNames.UpgradeType, "serveTime"),
                //   new AnalyticsParameter(AnalyticsParameterNames.Facility, AnalyticsEventNames.GetFacilityName(facilityType, FacilityInstanceCount)),
                //   new AnalyticsParameter(AnalyticsParameterNames.PunyaSpent, currentServeTimeUpgradeAmount));

                serveTimeLevel++;

                int totalUpgrades = maxServeTimeCount;
                int upgradesPerCycle = totalUpgrades / facilityUpgrades.GetServeTimeCycles(facilityInstanceCount);
                facilityLevel = Mathf.Min((serveTimeLevel / upgradesPerCycle) + 1, facilityUpgrades.GetServeTimeCycles(facilityInstanceCount));

                SetValuesFromUpgrades();
            }
        }

        SaveData();
    }

    public virtual void UpgradeVolunteers()
    {
        if (facilityUpgradeData is FacilityUpgradesSO facilityUpgrades)
        {
            int maxVolunteersCount = facilityUpgrades.GetVolunteersCount(facilityInstanceCount);

            if (volunteerLevel <= maxVolunteersCount - 1)
            {
                //AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.N_item_purchase, AnalyticsProviders.Firebase,
                //   new AnalyticsParameter(AnalyticsParameterNames.UpgradeType, "volunteers"),
                //   new AnalyticsParameter(AnalyticsParameterNames.Facility, AnalyticsEventNames.GetFacilityName(facilityType, FacilityInstanceCount)),
                //   new AnalyticsParameter(AnalyticsParameterNames.PunyaSpent, currentVolunteerUpgradeAmount));

                volunteerLevel++;
                UpdateVolunteerMissionTracker();
                SetValuesFromUpgrades();

                var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
                feedbackManager.PlayAudioClip(facilityUnlockAudioName);
                OnBhaktHiredEvent?.Invoke();

                if (volunteerLevel == maxVolunteersCount)
                {
                    facilityAnimator.PlayMinorUpgrade();
                }
            }
        }

        SaveData();
    }

    private void UpdateVolunteerMissionTracker()
    {
        MissionEvents.OnMissionProgress?.Invoke("M035", 1);
        MissionEvents.OnMissionProgress?.Invoke("M071", 1);
    }

    public virtual void UpgradeSpecialItem()
    {
        if (facilityUpgradeData is FacilityUpgradesSO facilityUpgrades)
        {
            int maxSpecialItemCount = facilityUpgrades.GetSpecialItemCount(facilityInstanceCount);

            if (specialItemLevel <= maxSpecialItemCount - 1)
            {
                string specialItemName = this switch
                {
                    Bhojanalaya => "fooditem",
                    PrasadCounter => "prasads",
                    FlowerShop => "flowers",
                    _ => "specialItem"
                };

                //AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.N_item_purchase, AnalyticsProviders.Firebase,
                //   new AnalyticsParameter(AnalyticsParameterNames.UpgradeType, specialItemName),
                //   new AnalyticsParameter(AnalyticsParameterNames.Facility, AnalyticsEventNames.GetFacilityName(facilityType, FacilityInstanceCount)),
                //   new AnalyticsParameter(AnalyticsParameterNames.PunyaSpent, CurrentSpecialItemUpgradeAmount));

                specialItemLevel++;
                SetValuesFromUpgrades();

                var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
                feedbackManager.PlayAudioClip(facilityUnlockAudioName);

                OnSpecialItemUpgradedEvent?.Invoke();

                if (specialItemLevel == maxSpecialItemCount)
                {
                    facilityAnimator.PlayMinorUpgrade();
                }
            }
        }

        SaveData();
    }
    #endregion

    public virtual bool IsSpaceAvailableInFacility()
    {
        return currentCapacityCount < MaxCapacityCount;
    }

    public virtual void OnVisitorEnteredWaitingList(IVisitor visitor)
    {
        visitorsWaitingQueue.Enqueue(visitor);
        FTUEManager.SignalBus?.Invoke("WaitingQueue");
    }

    private void AdmitVisitorsForWaititngList(int inDevoteesCount)
    {
        for (int i = 0; i < inDevoteesCount; i++)
        {
            if (visitorsWaitingQueue.TryDequeue(out IVisitor visitor))
            {
                if (visitor is DevoteeStateManager devotee)
                {
                    var signalManager = ServiceLocator.GetService<ISignalManager>();

                    OnDevoteeWaitingSignal signal = new()
                    {
                        devotee = devotee
                    };

                    signalManager.SendSignal(signal);
                }
            }
        }
    }

    protected void UpdateEntryExitPositions(Vector3 entryPosition, Vector3 exitPosition)
    {
        this.facilityEntryPoint.localPosition = entryPosition;
        this.facilityExitPoint.localPosition = exitPosition;
    }

    public virtual void OnVisitorEntered(IVisitor visitor)
    {
        if (currentCapacityCount < maxCapacityCount)
        {
            // Bring in the devotee
            currentCapacityCount++;
            facilityWorldUIHandler.UpdateCapacityUI();

            visitorsQueue.Enqueue(visitor);
        }

        if (serveTimeCouroutine == null)
        {
            serveTimeCouroutine = StartCoroutine(StartServing());
        }
    }

    protected virtual IEnumerator StartServing()
    {
        while (currentCapacityCount > 0)
        {
            float elapsedTime = 0f;

            while (elapsedTime < serveTime)
            {
                elapsedTime += Time.deltaTime;

                float currentElapsedProgress = elapsedTime / serveTime;

                facilityWorldUIHandler.UpdateFillAmount(currentElapsedProgress);
                yield return null;
            }

            OnServeTimeCompleted();
            facilityWorldUIHandler.UpdateFillAmount();
        }

        // Stop the coroutine reference when finished
        serveTimeCouroutine = null;
    }

    protected virtual void OnServeTimeCompleted()
    {
        int devoteesToExit = volunteers;

        OnVisitorServeCompleted(devoteesToExit);

        currentCapacityCount = Mathf.Max(0, currentCapacityCount - devoteesToExit);

        if (visitorsWaitingQueue.Count > 0)
        {
            int spotsAvailable = maxCapacityCount;
            int devoteesToAdmit = Mathf.Min(spotsAvailable, visitorsWaitingQueue.Count);

            AdmitVisitorsForWaititngList(devoteesToAdmit);
        }

        facilityWorldUIHandler.UpdateCapacityUI();
    }

    public virtual void OnVisitorServeCompleted(int devoteesToExit)
    {
        for (int i = 0; i < devoteesToExit; i++)
        {
            if (visitorsQueue.TryDequeue(out IVisitor visitor))
            {
                if (visitor is DevoteeStateManager devotee)
                {
                    var signalManager = ServiceLocator.GetService<ISignalManager>();
                    GenerateRevenue();

                    OnDevoteeProcessingSignal signal = new()
                    {
                        devotee = devotee
                    };

                    signalManager.SendSignal(signal);
                }
            }
        }
    }

    private void SetValuesFromUpgrades()
    {
        bool isSpecialFacility = this is Temple || this is Satsang || this is GaneshaTemple || this is PublicSchool || this is Orphanage || this is ShivaController || this is Karthikeya;
        if (isSpecialFacility)
            return;

        // Use instance-specific methods
        maxCapacityCount = facilityUpgradeData.GetCapacityForLevel(capacityLevel, facilityInstanceCount).capacityValue;
        currentCapacityUpgradeAmount = facilityUpgradeData.GetCapacityForLevel(capacityLevel, facilityInstanceCount).upgradeCost;

        if (facilityUpgradeData is FacilityUpgradesSO facilityUpgrades)
        {
            serveTime = facilityUpgrades.GetServeTimeForLevel(serveTimeLevel, facilityInstanceCount).serveTimeValue;
            currentServeTimeUpgradeAmount = facilityUpgrades.GetServeTimeForLevel(serveTimeLevel, facilityInstanceCount).upgradeCost;

            volunteers = facilityUpgrades.GetVolunteerForLevel(volunteerLevel, facilityInstanceCount).volunteers;
            currentVolunteerUpgradeAmount = facilityUpgrades.GetVolunteerForLevel(volunteerLevel, facilityInstanceCount).upgradeCost;

            extraPunyaFromSpecialItem = facilityUpgrades.GetSpecialItemForLevel(specialItemLevel, facilityInstanceCount).specialItemValue;
            currentSpecialItemUpgradeAmount = facilityUpgrades.GetSpecialItemForLevel(specialItemLevel, facilityInstanceCount).upgradeCost;
        }
    }

    public virtual void GenerateRevenue()
    {
        EconomyManager.Instance.AddCurrency(Nukebox.Games.CurrencySystem.Enum.CurrencyType.punya, punyaPerDevoteeServed);
    }

    #region On Facility Click
    private Vector3 _mouseDownPosition;
    private float _clickThreshold = 10f; // pixels
    protected ISignalManager signalManager;
    private GameObject vipBoosterVfxInstance;

    protected virtual void OnMouseDown()
    {
        _mouseDownPosition = Input.mousePosition;
    }

    protected virtual void OnMouseUpAsButton()
    {
        if (EventSystemExtension.IsPointerOverUIObject(EventSystem.current))
            return;

        FTUEManager.SignalBus?.Invoke("HandTapOtherActionDone");

        float distance = Vector3.Distance(_mouseDownPosition, Input.mousePosition);
        if (distance > _clickThreshold)
            return; // Considered a drag, not a click

        var camera = ServiceLocator.GetService<CameraMovement>();

        camera.PanCameraToTargetDestination(
            target: this.transform,
            zoomLevel: facilityPrefabsBasedOnFacing != null ? facilityPrefabsBasedOnFacing.FacilityZoomLevel : 24f,
            shouldLockCamera: true,
            callback: OpenUpgradeMenu);

        var signalManager = ServiceLocator.GetService<ISignalManager>();

        signalManager?.SendSignal(new CloseRathyatraBottomHUDSignal());
    }

    protected virtual void OpenUpgradeMenu()
    {
        //Play SFX here
        PlayTapSFXForFacility();

        var signalManager = ServiceLocator.GetService<ISignalManager>();

        OpenFacilityUpgradeUISignal signal = new()
        {
            facilityToUpgrade = this,
            numberOfUpgrades = numberOfUpgrades
        };

        signalManager.SendSignal(signal);
    }
    #endregion

    public void UpdateMissions(Dictionary<int, List<string>> mission, int value)
    {
        Debug.Log("[CapacityMission] Incoming value: " + value);

        if (mission.ContainsKey(facilityInstanceCount))
        {
            Debug.Log($"[CapacityMission] Found missions for facilityInstanceCount: {facilityInstanceCount}");

            var allCounter = mission[facilityInstanceCount];

            for (int i = 0; i < allCounter.Count; i++)
            {
                string missionId = allCounter[i];
                Debug.Log($"[CapacityMission] Processing mission: {missionId}");

                var missionData = Nukebox.Games.MissionSystem.GameMissionListener.Instance.MissionManagerLong.GetMission(missionId);

                long currentProgress = missionData?.CurrentProgress ?? 0;
                long progress = value - currentProgress;

                Debug.Log($"[CapacityMission] Current progress: {currentProgress}, New value: {value}, Delta: {progress}");

                MissionEvents.OnMissionProgress?.Invoke(missionId, progress);

                Debug.Log($"[CapacityMission] Invoked OnMissionProgress for {missionId} with progress {progress}");
            }
        }
        else
        {
            Debug.LogWarning($"[CapacityMission] No missions found for facilityInstanceCount: {facilityInstanceCount}");
        }
    }

    public void UpdateMissions(UpgradeType upgradeType, int value)
    {
        if (missionConfig == null)
        {
            Debug.LogWarning("FacilityOtherUpgradesMissionConfig not assigned!");
            return;
        }

        Debug.Log($"[Mission] Incoming value for {upgradeType}: {value}");

        string[] missions = missionConfig.GetMissionsForFacilityAction(facilityType, upgradeType);

        if (missions == null || missions.Length == 0)
        {
            Debug.LogWarning($"[Mission] No missions found for {facilityType} - {upgradeType}");
            return;
        }

        foreach (string missionId in missions)
        {
            Debug.Log($"[Mission] Processing mission: {missionId}");

            var missionData = GameMissionListener.Instance.MissionManagerLong.GetMission(missionId);
            long currentProgress = missionData?.CurrentProgress ?? 0;
            long progress = value - currentProgress;

            Debug.Log($"[Mission] Current progress: {currentProgress}, New value: {value}, Delta: {progress}");

            MissionEvents.OnMissionProgress?.Invoke(missionId, progress);
            Debug.Log($"[Mission] Invoked OnMissionProgress for {missionId} with progress {progress}");
        }
    }
}

// Create an interface that both types implement
public interface IVisitor { }

public class TempleEntryExitPointsChangedSignal
{
    public Temple Temple { get; set; }
}