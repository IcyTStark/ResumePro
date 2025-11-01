using System.Collections.Generic;
using UnityEngine;
using Utils.Signals;
using Utils.ServiceLocator;
using System.Linq;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;
using UnityEngine.Purchasing;
using System.Collections;

public class FacilityPlacementManager : MonoBehaviour
{
    [Header("Unlock Price SO: ")]
    [SerializeField] private FacilityUnlockPriceSO facilityUnlockPrice;

    [Header("Dynamic Facility Mapping: ")]
    [SerializeField] private DynamicFacilityMapping dynamicFacilityMapping;

    [Header("Save Data: ")]
    [SerializeField] private FacilitiesMasterSaveData facilitiesMasterSaveData = new();

    private ISignalManager signalManager;

    // ✅ NEW: Track if buttons have been initialized with saved data
    [SerializeField] private bool buttonsInitialized = false;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
        LoadData();
        SetPrices();

        // ✅ Load button states FIRST, then mark as initialized
        UpdatePlacementIconFromLoadData();

        buttonsInitialized = true; // ✅ NOW it's safe to call UpdateAndSaveData()

        Debug.LogError($"[FacilityPlacement] ✅ Buttons initialized - UpdateAndSaveData() now allowed");
    }

    private void SetPrices()
    {
        var facilityButtons = dynamicFacilityMapping.GetFacilityUnlockButtons();

        for (int i = 0; i < facilityButtons.Count; i++)
        {
            var button = facilityButtons[i];

            var match = facilityUnlockPrice.FacilityUnlockPrices
                .Find(x => x.facilityType == button.FacilityType);

            if (match != null && match.unlockPrice.Count > 0)
            {
                button.UnlockPrice = match.unlockPrice[0]; // first element
            }
            else
            {
                Debug.LogWarning($"No unlock price configured for {button.FacilityType}");
            }
        }
    }

    private void OnEnable()
    {
        signalManager.AddListener<UpdatePlacementIconSignal>(UpdatePlacementUI);
        signalManager.AddListener<OnSpecialMandirSpawnTimerStarted>(OnKarthikeyaUnlockStarted);
        signalManager.AddListener<OnSpecialMandirTimerCompleted>(OnKarthikeyaUnlockCompleted);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<UpdatePlacementIconSignal>(UpdatePlacementUI);
        signalManager.RemoveListener<OnSpecialMandirSpawnTimerStarted>(OnKarthikeyaUnlockStarted);
        signalManager.RemoveListener<OnSpecialMandirTimerCompleted>(OnKarthikeyaUnlockCompleted);
    }

    // ✅ NEW: Track when Karthikeya unlock happens
    private void OnKarthikeyaUnlockStarted(OnSpecialMandirSpawnTimerStarted signal)
    {
        Debug.Log($"[FacilityPlacement] 🚨 Karthikeya unlock started: {signal.facility}");
    }

    private void OnKarthikeyaUnlockCompleted(OnSpecialMandirTimerCompleted signal)
    {
        Debug.Log($"[FacilityPlacement] ✅ Karthikeya unlock completed: {signal.facility}");
    }

    private void Start()
    {
        // Now update UI
        UpdatePlacementUI();
    }

    private void UpdatePlacementUI(UpdatePlacementIconSignal updatePlacementIconSignal = null)
    {
        StartCoroutine(WaitForButtonInitialization());
    }

    private IEnumerator WaitForButtonInitialization()
    {
        Debug.LogError("[FacilityPlacement] ✅ Spawn Logic Something");

        yield return new WaitUntil(() => buttonsInitialized == true);

        HandlePlacementIconBasedOnDivinityLevel();
    }

    private void UpdatePlacementIconFromLoadData()
    {
        if (facilitiesMasterSaveData?.facilityData == null)
        {
            Debug.LogError("[FacilityPlacement] No facility data found!");
            return;
        }

        var facilityButtons = dynamicFacilityMapping.GetFacilityUnlockButtons();

        Debug.Log($"[FacilityPlacement] 📥 Loading button states from save data:");

        foreach (var button in facilityButtons)
        {
            var facilityData = facilitiesMasterSaveData.facilityData
                .FirstOrDefault(d => d.facilityType == button.FacilityType);

            if (facilityData?.facilitySaveData != null && facilityData.facilitySaveData.Count > 0)
            {
                bool savedState = facilityData.facilitySaveData[0].isFacilityUnlocked;
                button.IsUnlockedBuildingSpawned = savedState;

                Debug.Log($"  {button.FacilityType}: loaded unlocked={savedState}");
            }
            else
            {
                Debug.LogWarning($"  {button.FacilityType}: No save data found");
            }
        }

        OnPlacementMapSaveDataFetchedSignal signal = new();
        signalManager.SendSignal(signal);

        Debug.LogError($"[FacilityPlacement] ✅ Button states loaded - now safe to call UpdateAndSaveData()");
    }

    private void HandlePlacementIconBasedOnDivinityLevel()
    {
        var gameData = SaveSystemHelper.GameData.Data;
        int currentDivinityLevel = gameData.divinityLevel;

        var facilityButtons = dynamicFacilityMapping.GetFacilityUnlockButtons();

        foreach (var button in facilityButtons)
        {
            bool shouldShowButton = button.UnlockLevel <= currentDivinityLevel && !button.IsUnlockedBuildingSpawned;
            button.gameObject.SetActive(shouldShowButton);
        }

        // ✅ CRITICAL FIX: Only save if buttons have been initialized
        if (buttonsInitialized)
        {
            UpdateAndSaveData();
        }
        else
        {
            Debug.LogWarning("[FacilityPlacement] ⚠️ Skipping UpdateAndSaveData - buttons not initialized yet");
        }
    }

    private void UpdateAndSaveData()
    {
        if (facilitiesMasterSaveData?.facilityData == null)
            return;

        // ✅ Add safety check
        if (!buttonsInitialized)
        {
            Debug.LogWarning("[FacilityPlacement] ⚠️ UpdateAndSaveData called before buttons initialized - SKIPPING");
            return;
        }

        var facilityButtons = dynamicFacilityMapping.GetFacilityUnlockButtons();

        // ✅ LOG BEFORE UPDATE
        Debug.Log($"[FacilityPlacement] 🔍 BEFORE UpdateAndSaveData:");
        foreach (var button in facilityButtons)
        {
            var facilityData = facilitiesMasterSaveData.facilityData
                .FirstOrDefault(f => f.facilityType == button.FacilityType);
            if (facilityData?.facilitySaveData != null && facilityData.facilitySaveData.Count > 0)
            {
                Debug.Log($"  {button.FacilityType}: SaveData={facilityData.facilitySaveData[0].isFacilityUnlocked}, Button={button.IsUnlockedBuildingSpawned}");
            }
        }

        // Update save data based on current button states
        foreach (var button in facilityButtons)
        {
            var facilityData = facilitiesMasterSaveData.facilityData
                .FirstOrDefault(f => f.facilityType == button.FacilityType);

            if (facilityData?.facilitySaveData != null && facilityData.facilitySaveData.Count > 0)
            {
                facilityData.facilitySaveData[0].isFacilityUnlocked = button.IsUnlockedBuildingSpawned;
            }
        }

        // ✅ LOG AFTER UPDATE
        Debug.Log($"[FacilityPlacement] 🔍 AFTER UpdateAndSaveData:");
        foreach (var button in facilityButtons)
        {
            var facilityData = facilitiesMasterSaveData.facilityData
                .FirstOrDefault(f => f.facilityType == button.FacilityType);
            if (facilityData?.facilitySaveData != null && facilityData.facilitySaveData.Count > 0)
            {
                Debug.Log($"  {button.FacilityType}: SaveData={facilityData.facilitySaveData[0].isFacilityUnlocked}, Button={button.IsUnlockedBuildingSpawned}");
            }
        }

        Save();
    }

    [NaughtyAttributes.Button]
    private void LoadData()
    {
        Debug.Log($"[FacilityPlacement] 🔄 LoadData() called - Stack Trace:");
        Debug.Log(System.Environment.StackTrace);

        facilitiesMasterSaveData = SaveSystemHelper.Facilities.Data;
        FillDefaultData();
    }

    private void FillDefaultData()
    {
        Debug.Log($"[FacilityPlacement] 🔧 FillDefaultData() START");

        var facilityButtons = dynamicFacilityMapping.GetFacilityUnlockButtons();

        if (facilitiesMasterSaveData.facilityData == null)
        {
            Debug.LogWarning($"[FacilityPlacement] ⚠️ facilityData was NULL, creating new list");
            facilitiesMasterSaveData.facilityData = new List<FacilityData>();
        }

        foreach (var button in facilityButtons)
        {
            var existingData = facilitiesMasterSaveData.facilityData
                .FirstOrDefault(d => d.facilityType == button.FacilityType);

            if (existingData == null)
            {
                Debug.Log($"[FacilityPlacement] ➕ Creating NEW data for {button.FacilityType}");
                // ✅ NEW: Use FALSE as default, don't use button state
                var newFacilityData = new FacilityData
                {
                    facilityType = button.FacilityType,
                    facilitySaveData = new List<FacilitySaveData>
                    {
                        new FacilitySaveData
                        {
                            isFacilityUnlocked = false  // ✅ Always start false for new facilities
                        }
                    }
                };

                facilitiesMasterSaveData.facilityData.Add(newFacilityData);
            }
            else if (existingData.facilitySaveData == null || existingData.facilitySaveData.Count == 0)
            {
                Debug.Log($"[FacilityPlacement] 🔧 Initializing empty list for {button.FacilityType}");
                // ✅ NEW: Only initialize if empty, preserve existing data
                existingData.facilitySaveData = new List<FacilitySaveData>
                {
                    new FacilitySaveData
                    {
                        isFacilityUnlocked = false  // ✅ Default to false
                    }
                };
            }
            else
            {
                // ✅ If data exists, DON'T touch it - preserve the saved state
                Debug.Log($"[FacilityPlacement] ✅ Preserving {button.FacilityType}: unlocked={existingData.facilitySaveData[0].isFacilityUnlocked}");
            }
        }

        CleanupObsoleteFacilityData(facilityButtons);

        Debug.Log($"[FacilityPlacement] 🔧 FillDefaultData() END");

        // ✅ Only save if we added new facilities, not on every load
        bool hasNewFacilities = facilityButtons.Any(button =>
            !facilitiesMasterSaveData.facilityData.Any(d => d.facilityType == button.FacilityType));

        if (hasNewFacilities)
        {
            Save();
        }
    }

    private void CleanupObsoleteFacilityData(List<FacilityUnlockButton> currentButtons)
    {
        var currentFacilityTypes = currentButtons.Select(b => b.FacilityType).ToHashSet();

        // Remove save data for facility types that no longer exist in config
        facilitiesMasterSaveData.facilityData = facilitiesMasterSaveData.facilityData
            .Where(data => currentFacilityTypes.Contains(data.facilityType))
            .ToList();
    }

    private void Save()
    {
        SaveSystemHelper.Facilities.Data = facilitiesMasterSaveData;
        SaveSystemHelper.Facilities?.MarkAsDirty();

        SaveSystemHelper.KarthikeyaSaveData?.MarkAsDirty();

        Debug.Log($"[FacilityPlacement] 💾 Saved facility data - marked as dirty");
    }

    public DynamicFacilityMapping GetDynamicFacilityMapping()
    {
        return dynamicFacilityMapping;
    }

    // Auto unlock methods below...

    [NaughtyAttributes.Button("Auto Unlock Eligible Buildings")]
    public void AutoUnlockEligibleBuildings()
    {
        var gameData = SaveSystemHelper.GameData.Data;
        int currentDivinityLevel = gameData.divinityLevel;

        if (currentDivinityLevel <= 0)
        {
            Debug.LogWarning("[Auto Unlock] Divinity level is 0 or less. No buildings to unlock.");
            return;
        }

        var facilityButtons = dynamicFacilityMapping.GetFacilityUnlockButtons();
        var unlockedBuildings = new List<string>();
        var alreadyUnlockedBuildings = new List<string>();

        Debug.Log($"[Auto Unlock] Checking buildings for divinity level {currentDivinityLevel}...");

        foreach (var button in facilityButtons)
        {
            // Skip if building is already unlocked/spawned
            if (button.IsUnlockedBuildingSpawned)
            {
                alreadyUnlockedBuildings.Add($"{button.FacilityType} (Level {button.UnlockLevel})");
                continue;
            }

            // Check if player meets unlock requirement
            if (button.UnlockLevel <= currentDivinityLevel)
            {
                // Check if player has enough currency (if not free)
                if (button.UnlockPrice > 0)
                {
                    var collection = EconomyManager.Instance.GetCurrencyAmountRaw(CurrencyType.punya);
                    var cost = new MantissaExponent(button.UnlockPrice, 0);

                    if (!collection.IsGreaterThanOrEqual(cost))
                    {
                        Debug.LogWarning($"[Auto Unlock] Not enough Punya for {button.FacilityType}. Required: {button.UnlockPrice}");
                        continue;
                    }

                    // Spend the currency
                    //EconomyManager.Instance.SpendCurrency(CurrencyType.punya, button.UnlockPrice);
                    Debug.Log($"[Auto Unlock] Spent {button.UnlockPrice} Punya for {button.FacilityType}");
                }

                // Mark as unlocked and spawn the facility
                button.IsUnlockedBuildingSpawned = true;

                // Trigger facility spawn through the button's unlock system
                var methodInfo = typeof(FacilityUnlockButton).GetMethod("SpawnFacility",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                methodInfo?.Invoke(button, null);

                unlockedBuildings.Add($"{button.FacilityType} (Level {button.UnlockLevel})");

                // Log analytics for the unlock
                AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.Unlock,
                    AnalyticsProviders.Firebase,
                    new AnalyticsParameter(AnalyticsParameterNames.Building, button.FacilityType.ToString()),
                    new AnalyticsParameter(AnalyticsParameterNames.DivinityLevel, currentDivinityLevel),
                    new AnalyticsParameter(AnalyticsParameterNames.PunyaSpent, button.UnlockPrice));
            }
        }

        // Update UI and save data
        UpdatePlacementUI();

        // Log results
        if (unlockedBuildings.Count > 0)
        {
            Debug.Log($"[Auto Unlock] Successfully unlocked {unlockedBuildings.Count} buildings:\n" +
                     string.Join("\n", unlockedBuildings));

            // Send completion signal
            signalManager?.SendSignal(new UpdatePlacementIconSignal());
        }
        else
        {
            Debug.Log("[Auto Unlock] No new buildings were unlocked.");
        }

        if (alreadyUnlockedBuildings.Count > 0)
        {
            Debug.Log($"[Auto Unlock] {alreadyUnlockedBuildings.Count} buildings were already unlocked:\n" +
                     string.Join("\n", alreadyUnlockedBuildings));
        }
    }

    [NaughtyAttributes.Button("Auto Unlock (Free - Debug Only)")]
    public void AutoUnlockEligibleBuildingsFree()
    {
        var gameData = SaveSystemHelper.GameData.Data;
        int currentDivinityLevel = gameData.divinityLevel;

        if (currentDivinityLevel <= 0)
        {
            Debug.LogWarning("[Auto Unlock Free] Divinity level is 0 or less. No buildings to unlock.");
            return;
        }

        var facilityButtons = dynamicFacilityMapping.GetFacilityUnlockButtons();
        var unlockedBuildings = new List<string>();

        Debug.Log($"[Auto Unlock Free] Unlocking all eligible buildings for divinity level {currentDivinityLevel}...");

        foreach (var button in facilityButtons)
        {
            // Skip if already unlocked
            if (button.IsUnlockedBuildingSpawned)
                continue;

            // Check level requirement
            if (button.UnlockLevel <= currentDivinityLevel)
            {
                // Mark as unlocked and spawn facility (no currency cost)
                button.IsUnlockedBuildingSpawned = true;

                // Trigger facility spawn
                var methodInfo = typeof(FacilityUnlockButton).GetMethod("SpawnFacility",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                methodInfo?.Invoke(button, null);

                unlockedBuildings.Add($"{button.FacilityType} (Level {button.UnlockLevel})");
            }
        }

        // Update UI and save
        UpdatePlacementUI();

        if (unlockedBuildings.Count > 0)
        {
            Debug.Log($"[Auto Unlock Free] Successfully unlocked {unlockedBuildings.Count} buildings:\n" +
                     string.Join("\n", unlockedBuildings));

            signalManager?.SendSignal(new UpdatePlacementIconSignal());
        }
        else
        {
            Debug.Log("[Auto Unlock Free] No buildings were eligible for unlocking.");
        }
    }

    public void AutoUnlockIfAffordable(bool spendCurrency = true)
    {
        var gameData = SaveSystemHelper.GameData.Data;
        int currentDivinityLevel = gameData.divinityLevel;
        var currentPunya = EconomyManager.Instance.GetCurrencyAmountRaw(CurrencyType.punya);

        var facilityButtons = dynamicFacilityMapping.GetFacilityUnlockButtons();
        var unlockedBuildings = new List<string>();

        foreach (var button in facilityButtons)
        {
            if (button.IsUnlockedBuildingSpawned || button.UnlockLevel > currentDivinityLevel)
                continue;

            var cost = new MantissaExponent(button.UnlockPrice, 0);

            // Check if we can afford this building
            if (!spendCurrency || button.UnlockPrice == 0 || currentPunya.IsGreaterThanOrEqual(cost))
            {
                if (spendCurrency && button.UnlockPrice > 0)
                {
                    EconomyManager.Instance.SpendCurrency(CurrencyType.punya, button.UnlockPrice);
                    currentPunya = EconomyManager.Instance.GetCurrencyAmountRaw(CurrencyType.punya);
                }

                button.IsUnlockedBuildingSpawned = true;

                var methodInfo = typeof(FacilityUnlockButton).GetMethod("SpawnFacility",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                methodInfo?.Invoke(button, null);

                unlockedBuildings.Add($"{button.FacilityType} (Cost: {button.UnlockPrice})");
            }
        }

        if (unlockedBuildings.Count > 0)
        {
            UpdatePlacementUI();
            signalManager?.SendSignal(new UpdatePlacementIconSignal());
            Debug.Log($"[Auto Unlock Affordable] Unlocked {unlockedBuildings.Count} buildings:\n" +
                     string.Join("\n", unlockedBuildings));
        }
    }
}