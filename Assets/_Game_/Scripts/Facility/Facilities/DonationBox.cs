using UnityEngine;
using System;
using System.Collections;
using Utils.ServiceLocator;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.MissionSystem;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Core;
using PrimaryMeta;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.MissionSystem.Core;
using Utils.Signals;
using Nukebox.Games.Mission;
using Nukebox.Games;

/// <summary>
/// DonationBox is a passive facility that generates Punya over time without requiring devotees.
/// It accumulates currency while the player is online or offline and has a storage capacity limit.
/// </summary>
public class DonationBox : MonoBehaviour
{
    #region Properties

    [Header("Donation Box Identity")]
    [SerializeField] private int instanceId = 1;
    public int InstanceId => instanceId;

    [Header("Generation Settings")]
    [SerializeField] private float punyaPerMinute = 10f;
    public float PunyaPerMinute => punyaPerMinute;

    [SerializeField] private int generationLevel = 0;
    public int GenerationLevel => generationLevel;

    [SerializeField] private long currentGenerationUpgradeCost;
    public long CurrentGenerationUpgradeCost => currentGenerationUpgradeCost;

    [Header("Storage Settings")]
    [SerializeField] private long storageCapacity = 1000;
    public long StorageCapacity => storageCapacity;

    [SerializeField] private long currentStoredPunya = 0;
    public long CurrentStoredPunya => currentStoredPunya;

    [SerializeField] private int storageLevel = 0;
    public int StorageLevel => storageLevel;

    [SerializeField] private long currentStorageUpgradeCost;
    public long CurrentStorageUpgradeCost => currentStorageUpgradeCost;

    [Header("Level & Star Rating")]
    [SerializeField] private int facilityLevel = 1;
    public int FacilityLevel => facilityLevel;

    [SerializeField] private int starRating = 1;
    public int StarRating => starRating;

    [Header("State")]
    [SerializeField] private bool isUnlocked = false;
    public bool IsUnlocked => isUnlocked;

    private float generationInterval = 60f; // 1 minute
    private DateTime lastSaveTime;
    private Coroutine generationCoroutine;

    [Header("UI References")]
    [SerializeField] private GameObject collectPunyaButton;
    [SerializeField] private DonationBoxWorldUI worldUI;

    [Header("Upgrade Configuration")]
    [SerializeField] private DonationBoxUpgradesSO upgradeConfig;

    [Header("Visual & Audio")]
    [SerializeField] private Animator donationBoxAnimator;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [SerializeField] private DonationBoxMissionIdSO donationBoxMissionIdSO;

    private const string UNLOCK_AUDIO = "Facility Unlock";
    private const string UPGRADE_AUDIO = "Upgrade Facility";
    private const string COLLECT_AUDIO = "Punya";

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        LoadData();
    }

    private void Start()
    {
        if (isUnlocked)
        {
            Initialize();
        }
    }

    private void OnDestroy()
    {
        SaveLastActiveTime();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            SaveLastActiveTime();
        }
        else
        {
            CalculateOfflineProgression();
        }
    }

    private void OnApplicationQuit()
    {
        SaveLastActiveTime();
    }

    #endregion

    #region Initialization

    public void Unlock()
    {
        if (isUnlocked)
        {
            Debug.LogWarning("[DonationBox] Already unlocked!");
            return;
        }

        isUnlocked = true;
        Initialize();

        // Play unlock animation
        donationBoxAnimator?.SetTrigger("Unlock");

        // Play unlock sound
        FeedbackManager.Instance?.PlayAudioClip(UNLOCK_AUDIO);

        // Analytics
        AnalyticsManager.Instance?.LogEvent(
            AnalyticsEventNames.FacilityUnlocked,
            AnalyticsProviders.Firebase,
            new AnalyticsParameter("facility_type", "DonationBox"),
            new AnalyticsParameter("instance_id", instanceId)
        );

        bool missionExists = GameMissionListener.Instance.MissionManagerLong.IsMissionExist(donationBoxMissionIdSO.SpawnMissionID);
        if (missionExists)
        {
            MissionEvents.OnMissionProgress?.Invoke(donationBoxMissionIdSO.SpawnMissionID, 1);
            Debug.Log($"[DonationBox] Triggered generation mission M0418 for level {generationLevel}");
        }
        SaveData();

        Debug.Log($"[DonationBox] Unlocked! Instance: {instanceId}");
    }

    private void Initialize()
    {
        // Initialize World UI
        if (worldUI != null)
        {
            worldUI.Initialize(this);
        }
        else
        {
            Debug.LogWarning("[DonationBox] World UI not assigned!");
        }

        // Load values from upgrade config
        UpdateValuesFromConfig();

        // Calculate offline progression
        CalculateOfflineProgression();

        // Start generation
        StartGeneration();

        // Update UI
        UpdateUI();

        Debug.Log($"[DonationBox] Initialized. Generation: {punyaPerMinute}/min, Storage: {storageCapacity}");
    }

    #endregion

    #region Save/Load System

    private void LoadData()
    {
        DonationBoxMasterSaveData saveData = SaveSystemHelper.DonationBox.Data;

        if (saveData?.donationBoxes == null)
        {
            InitializeDefaultSaveData();
            return;
        }

        var boxData = saveData.donationBoxes.Find(d => d.instanceId == this.instanceId);

        if (boxData != null)
        {
            isUnlocked = boxData.isUnlocked;
            generationLevel = boxData.generationLevel;
            storageLevel = boxData.storageLevel;
            currentStoredPunya = boxData.currentStoredPunya;
            facilityLevel = boxData.facilityLevel;
            starRating = boxData.starRating;

            // Load last save time
            if (!string.IsNullOrEmpty(boxData.lastActiveTime))
            {
                if (DateTime.TryParse(boxData.lastActiveTime, out DateTime parsedTime))
                {
                    lastSaveTime = parsedTime;
                }
                else
                {
                    lastSaveTime = DateTime.Now;
                }
            }
            else
            {
                lastSaveTime = DateTime.Now;
            }

            Debug.Log($"[DonationBox] Loaded data for instance {instanceId}");
        }
        else
        {
            Debug.LogWarning($"[DonationBox] No save data found for instance {instanceId}");
        }
    }

    private void InitializeDefaultSaveData()
    {
        // Create default save structure if it doesn't exist
        DonationBoxMasterSaveData saveData = new DonationBoxMasterSaveData();
        saveData.donationBoxes = new System.Collections.Generic.List<DonationBoxSaveData>();

        SaveSystemHelper.DonationBox.Data = saveData;
        Debug.Log("[DonationBox] Initialized default save data");
    }

    private void SaveData()
    {
        // Ensure DonationBox save handler exists
        if (SaveSystemHelper.DonationBox == null)
        {
            Debug.LogError("[SaveData] SaveSystemHelper.DonationBox is null — cannot save data.");
            return;
        }

        var saveData = SaveSystemHelper.DonationBox.Data;

        // Ensure save data and donation box list exist
        if (saveData == null || saveData.donationBoxes == null)
        {
            Debug.LogWarning("[SaveData] Save data or donation box list was null. Initializing defaults...");
            InitializeDefaultSaveData();
            saveData = SaveSystemHelper.DonationBox.Data;

            if (saveData == null || saveData.donationBoxes == null)
            {
                Debug.LogError("[SaveData] Failed to initialize DonationBox save data — aborting save.");
                return;
            }
        }

        // Find or create this donation box entry
        var boxData = saveData.donationBoxes.Find(d => d != null && d.instanceId == this.instanceId);
        if (boxData == null)
        {
            boxData = new DonationBoxSaveData { instanceId = this.instanceId };
            saveData.donationBoxes.Add(boxData);
        }

        // Update fields
        boxData.isUnlocked = isUnlocked;
        boxData.generationLevel = generationLevel;
        boxData.storageLevel = storageLevel;
        boxData.currentStoredPunya = currentStoredPunya;
        boxData.facilityLevel = facilityLevel;
        boxData.starRating = starRating;
        boxData.lastActiveTime = DateTime.Now.ToString();

        // Save changes
        SaveSystemHelper.DonationBox.Data = saveData;
        SaveSystemHelper.DonationBox.MarkAsDirty();

        _ = SaveSystemHelper.SaveAllDataAsync();
    }

    private void SaveLastActiveTime()
    {
        lastSaveTime = DateTime.Now;
        SaveData();
    }

    #endregion

    #region Punya Generation

    private void StartGeneration()
    {
        if (generationCoroutine == null)
        {
            generationCoroutine = StartCoroutine(GeneratePunyaCoroutine());
        }
    }

    private void StopGeneration()
    {
        if (generationCoroutine != null)
        {
            StopCoroutine(generationCoroutine);
            generationCoroutine = null;
        }
    }

    private IEnumerator GeneratePunyaCoroutine()
    {
        while (isUnlocked)
        {
            yield return new WaitForSeconds(generationInterval);

            if (currentStoredPunya < storageCapacity)
            {
                GeneratePunya();
            }
            else
            {
                Debug.Log("[DonationBox] Storage full! Cannot generate more punya.");
                UpdateUI();
            }
        }
    }

    private void GeneratePunya()
    {
        long punyaToAdd = (long)punyaPerMinute;

        // Don't exceed storage capacity
        if (currentStoredPunya + punyaToAdd > storageCapacity)
        {
            punyaToAdd = storageCapacity - currentStoredPunya;
        }

        if (punyaToAdd > 0)
        {
            currentStoredPunya += punyaToAdd;

            Debug.Log($"[DonationBox] Generated {punyaToAdd} Punya. Current: {currentStoredPunya}/{storageCapacity}");

            UpdateUI();
            SaveData();
        }
    }

    private void CalculateOfflineProgression()
    {
        if (!isUnlocked)
            return;

        if (lastSaveTime == DateTime.MinValue || lastSaveTime == default(DateTime))
        {
            lastSaveTime = DateTime.Now;
            return;
        }

        TimeSpan offlineTime = DateTime.Now - lastSaveTime;
        double minutesOffline = offlineTime.TotalMinutes;

        if (minutesOffline > 0)
        {
            long offlinePunya = (long)(minutesOffline * punyaPerMinute);

            // Cap at storage capacity
            long spaceAvailable = storageCapacity - currentStoredPunya;
            offlinePunya = Math.Min(offlinePunya, spaceAvailable);

            if (offlinePunya > 0)
            {
                currentStoredPunya += offlinePunya;

                Debug.Log($"[DonationBox] Offline for {minutesOffline:F2} minutes. Generated {offlinePunya} Punya.");

                UpdateUI();
                SaveData();
            }
        }
    }

    #endregion

    #region Collection

    public void CollectPunya()
    {
        if (currentStoredPunya <= 0)
        {
            Debug.LogWarning("[DonationBox] No punya to collect!");
            return;
        }

        long collectedAmount = currentStoredPunya;

        var signalManager = ServiceLocator.GetService<ISignalManager>();
        signalManager.SendSignal(new ShowTrailEvent
        {
            callback = () =>
            {
                var templeBoosterManager = ServiceLocator.GetService<TempleBoosterManager>();

                collectedAmount = templeBoosterManager.IsAartiActive() ? (collectedAmount / 2) : collectedAmount;

                // Award punya to player
                EconomyManager.Instance.AddCurrency(
                    Nukebox.Games.CurrencySystem.Enum.CurrencyType.punya,
                    collectedAmount
                );
            }
        });

        Debug.Log($"[DonationBox] Collected {collectedAmount} Punya!");

        // Play collection sound
        FeedbackManager.Instance?.PlayAudioClip(COLLECT_AUDIO);

        // Play collection animation
        donationBoxAnimator?.SetTrigger("Collect");

        // Update missions
        //MissionEvents.OnMissionProgress?.Invoke("M_DONATION_BOX_COLLECT", 1);
        //MissionEvents.OnMissionProgress?.Invoke("M_DONATION_BOX_TOTAL_COLLECTED", collectedAmount);

        // Analytics
        AnalyticsManager.Instance?.LogEvent(
            "donation_box_collect",
            AnalyticsProviders.Firebase,
            new AnalyticsParameter("amount", collectedAmount),
            new AnalyticsParameter("instance_id", instanceId)
        );

        // Reset stored punya
        currentStoredPunya = 0;

        UpdateUI();
        SaveData();
    }

    #endregion

    #region Upgrades

    private void OnBuildingUpgraded()
    {
        // Update punya generation rate based on facility level
        UpdateValuesFromConfig();

        // Play upgrade animation
       // donationBoxAnimator?.SetTrigger("Upgrade");

        UpdateUI();
    }

    public void UpgradeGeneration()
    {
        if (upgradeConfig == null)
        {
            Debug.LogError("[DonationBox] Upgrade config not assigned!");
            return;
        }

        int maxLevel = upgradeConfig.GetMaxGenerationLevel();

        if (generationLevel >= maxLevel)
        {
            Debug.LogWarning("[DonationBox] Generation already at max level!");
            return;
        }

        // Check if player has enough punya
        long cost = currentGenerationUpgradeCost;

        var collection = EconomyManager.Instance.GetCurrencyAmountRaw(
    Nukebox.Games.CurrencySystem.Enum.CurrencyType.punya
);
        var costMantissa = new MantissaExponent(cost, 0);
        bool canAfford = collection.IsGreaterThanOrEqual(costMantissa);

        if (!canAfford)
        {
            Debug.LogWarning($"[DonationBox] Cannot afford generation upgrade! Need {cost} punya.");
            return;
        }

        // Deduct cost
        EconomyManager.Instance.SpendCurrency(
            Nukebox.Games.CurrencySystem.Enum.CurrencyType.punya,
            cost
        );

        // Upgrade
        generationLevel++;

        // Update facility level and star rating
        UpdateFacilityLevel();

        // Update building (handles visual upgrade)
        OnBuildingUpgraded();

        // Update values
        UpdateValuesFromConfig();

        // Analytics
        AnalyticsManager.Instance?.LogEvent(
            AnalyticsEventNames.LevelUp,
            AnalyticsProviders.Firebase,
            new AnalyticsParameter("building", "DonationBox"),
            new AnalyticsParameter("upgrade_type", "generation"),
            new AnalyticsParameter("new_level", generationLevel)
        );

        UpdateGenerationMissions();

        SaveData();

        Debug.Log($"[DonationBox] Generation upgraded to level {generationLevel}. Rate: {punyaPerMinute}/min");
    }

    public void UpgradeStorage()
    {
        if (upgradeConfig == null)
        {
            Debug.LogError("[DonationBox] Upgrade config not assigned!");
            return;
        }

        int maxLevel = upgradeConfig.GetMaxStorageLevel();

        if (storageLevel >= maxLevel)
        {
            Debug.LogWarning("[DonationBox] Storage already at max level!");
            return;
        }

        // Check if player has enough punya
        long cost = currentStorageUpgradeCost;
        var collection = EconomyManager.Instance.GetCurrencyAmountRaw(
            Nukebox.Games.CurrencySystem.Enum.CurrencyType.punya
        );
        var costMantissa = new MantissaExponent(cost, 0);
        bool canAfford = collection.IsGreaterThanOrEqual(costMantissa);

        if (!canAfford)
        {
            Debug.LogWarning($"[DonationBox] Cannot afford storage upgrade! Need {cost} punya.");
            return;
        }

        // Deduct cost
        EconomyManager.Instance.SpendCurrency(
            Nukebox.Games.CurrencySystem.Enum.CurrencyType.punya,
            currentStorageUpgradeCost
        );

        // Upgrade
        storageLevel++;

        // Update values
        UpdateValuesFromConfig();

        // Change visual appearance
        UpdateVisualAppearance();

        // Play upgrade animation
        donationBoxAnimator?.SetTrigger("StorageUpgrade");

        // Play upgrade sound
        FeedbackManager.Instance?.PlayAudioClip(UNLOCK_AUDIO);

        // Update UI
        UpdateUI();

        // Analytics
        AnalyticsManager.Instance?.LogEvent(
            "donation_box_upgrade",
            AnalyticsProviders.Firebase,
            new AnalyticsParameter("upgrade_type", "storage"),
            new AnalyticsParameter("new_level", storageLevel),
            new AnalyticsParameter("new_capacity", storageCapacity)
        );

        UpdateStorageMissions();

        SaveData();

        Debug.Log($"[DonationBox] Storage upgraded to level {storageLevel}. Capacity: {storageCapacity}");
    }

    private void UpdateFacilityLevel()
    {
        if (upgradeConfig == null)
            return;

        facilityLevel = generationLevel + 1;

        // Calculate facility level based on generation upgrades
        int maxLevel = upgradeConfig != null ? upgradeConfig.GetMaxGenerationLevel() : 50;

        if (CanShowDonationBoxAnimator(generationLevel, maxLevel))
        {
            donationBoxAnimator?.SetTrigger("Upgrade");
            FeedbackManager.Instance?.PlayAudioClip(UPGRADE_AUDIO);
        }
    }

    /// <summary>
    /// Returns true if the milestone just changed (progress reset to 0)
    /// </summary>
    private bool CanShowDonationBoxAnimator(int currentLevel, int maxLevel)
    {
        if (upgradeConfig == null)
            return false;

        int milestoneCycles = upgradeConfig.GetMilestoneCycles();
        if (milestoneCycles <= 0)
            return false;

        int levelsPerCycle = maxLevel / milestoneCycles;
        if (levelsPerCycle == 0)
            return false;

        // Calculate progress within the current milestone cycle
        int currentCycleProgress = currentLevel % levelsPerCycle;

        // milestone changed if progress is 0 (new cycle started)
        return currentCycleProgress == 0;
    }

    private void UpdateValuesFromConfig()
    {
        if (upgradeConfig == null)
        {
            Debug.LogWarning("[DonationBox] Upgrade config not assigned!");
            return;
        }

        // Get generation values
        var generationData = upgradeConfig.GetGenerationData(generationLevel);
        punyaPerMinute = generationData.punyaPerMinute;
        currentGenerationUpgradeCost = generationData.upgradeCost;

        // Get storage values
        var storageData = upgradeConfig.GetStorageData(storageLevel);
        storageCapacity = storageData.capacity;
        currentStorageUpgradeCost = storageData.upgradeCost;
    }

    private void UpdateVisualAppearance()
    {
        if (upgradeConfig == null || spriteRenderer == null)
            return;

        Sprite newSprite = upgradeConfig.GetSpriteForStorageLevel(storageLevel);
        if (newSprite != null)
        {
            spriteRenderer.sprite = newSprite;
        }
    }

    #endregion

    #region UI Updates

    private void UpdateUI()
    {
        UpdateCollectButtonVisibility();
        UpdateProgressBar();

        if (worldUI != null)
        {
            worldUI.UpdateUI();
        }
    }

    private void UpdateCollectButtonVisibility()
    {
        if (collectPunyaButton == null)
            return;

        bool shouldShow;

        if (upgradeConfig.EnableCollectOnlyWhenFull)
        {
            shouldShow = currentStoredPunya >= storageCapacity;
        }
        else
        {
            shouldShow = currentStoredPunya > 0;
        }

        if (collectPunyaButton.activeSelf != shouldShow)
        {
            collectPunyaButton.SetActive(shouldShow);
        }
    }


    private void UpdateProgressBar()
    {
        if (worldUI != null)
        {
            float fillAmount = storageCapacity > 0 ? (float)currentStoredPunya / storageCapacity : 0f;
            worldUI.UpdateProgressBar(fillAmount);
        }
    }

    #endregion

    #region User Interaction

    private void OnMouseUpAsButton()
    {
        if (!isUnlocked)
        {
            Debug.Log("[DonationBox] Not unlocked yet!");
            return;
        }

        // Open upgrade menu
        OpenUpgradeMenu();
    }

    private void OpenUpgradeMenu()
    {
        var signalManager = ServiceLocator.GetService<ISignalManager>();

        if (signalManager != null)
        {
            var camera = ServiceLocator.GetService<CameraMovement>();

            camera.PanCameraToTargetDestination(
                target: this.transform,
                zoomLevel: 18,
                shouldLockCamera: true,
                callback: () =>
                {
                    OpenDonationBoxUISignal signal = new OpenDonationBoxUISignal
                    {
                        donationBox = this
                    };

                    signalManager.SendSignal(signal);
                });

        }

        Debug.Log("[DonationBox] Opening upgrade menu");
    }

    #endregion

    #region Mission Tracking

    private void UpdateGenerationMissions()
    {
        foreach (var item in donationBoxMissionIdSO.DonationBoxMissionIds)
        {
            bool missionExists = GameMissionListener.Instance.MissionManagerLong.IsMissionExist(item);
            if (missionExists)
            {
                var currentProgress = GameMissionListener.Instance.MissionManagerLong.GetMission(item);
                long increment = facilityLevel - currentProgress.CurrentProgress;
                MissionEvents.OnMissionProgress?.Invoke(item, increment);
                Debug.Log($"[DonationBox] Triggered generation mission {item} for level {generationLevel}");
            }
        }

    }

    private void UpdateStorageMissions()
    {
        foreach (var item in donationBoxMissionIdSO.DonationBoxCapacityMissionIds)
        {
            bool missionExists = GameMissionListener.Instance.MissionManagerLong.IsMissionExist(item);
            if (missionExists)
            {
                var currentProgress = GameMissionListener.Instance.MissionManagerLong.GetMission(item);
                long increment = (storageLevel + 1) - currentProgress.CurrentProgress;
                MissionEvents.OnMissionProgress?.Invoke(item, increment);
                Debug.Log($"[DonationBox] Triggered generation mission {item} for level {storageCapacity}");
                Debug.Log($"[DonationBox]>> Triggered generation mission {item} for level {currentProgress.CurrentProgress}");
            }
        }
    }

    #endregion
}

#region Save Data Classes

[Serializable]
public class DonationBoxSaveData
{
    public int instanceId;
    public bool isUnlocked;
    public int generationLevel;
    public int storageLevel;
    public long currentStoredPunya;
    public int facilityLevel;
    public int starRating;
    public string lastActiveTime;

    public DonationBoxSaveData()
    {
        instanceId = 1;
        isUnlocked = false;
        generationLevel = 0;
        storageLevel = 0;
        currentStoredPunya = 0;
        facilityLevel = 1;
        starRating = 1;
        lastActiveTime = string.Empty;
    }
}

[Serializable]
public class DonationBoxMasterSaveData
{
    public System.Collections.Generic.List<DonationBoxSaveData> donationBoxes;

    public DonationBoxMasterSaveData()
    {
        donationBoxes = new System.Collections.Generic.List<DonationBoxSaveData>();
    }
}

#endregion

#region Signals

public class OpenDonationBoxUISignal
{
    public DonationBox donationBox;
}

#endregion