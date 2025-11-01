using System.Collections.Generic;
using UnityEngine;
using Utils.Signals;
using Utils.ServiceLocator;
using Nukebox.Games.GameSaveSystem.Data;
using System;
using Utils.Timer;
using Nukebox.Games.Facilities.Facilities;

[Serializable]
public class SpecialMandirSOHolder
{
    public FacilityTypes facilityType;
    public SpecialMandirConfigBase configScriptableObject;
}

public class SpecialMandirSpawnManager : MonoBehaviour
{
    [SerializeField] private SpecialMandirSOHolder[] specialMandirSOHolder;

    private Dictionary<FacilityTypes, SpecialMandirConfigBase> facilityConfigs = new Dictionary<FacilityTypes, SpecialMandirConfigBase>();
    private Dictionary<FacilityTypes, UtcTimerUtility> activeTimers = new Dictionary<FacilityTypes, UtcTimerUtility>();

    public Dictionary<FacilityTypes, SpecialMandirConfigBase> FacilityConfigs => facilityConfigs;

    private ISignalManager signalManager;

    private void Awake()
    {
        ServiceLocator.RegisterService(this);
        InitializeFacilityConfigs();
        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    private void Start()
    {
        ResumeActiveTimers();
    }

    private void InitializeFacilityConfigs()
    {
        foreach (var holder in specialMandirSOHolder)
        {
            if (holder.configScriptableObject != null)
            {
                facilityConfigs[holder.facilityType] = holder.configScriptableObject;
            }
            else
            {
                Debug.LogWarning($"[SpecialMandirSpawnManager] Missing config for facility: {holder.facilityType}");
            }
        }

        Debug.Log($"[SpecialMandirSpawnManager] Initialized {facilityConfigs.Count} facility configs");
    }

    private void ResumeActiveTimers()
    {
        foreach (var facilityType in facilityConfigs.Keys)
        {
            var saveData = GetFacilitySaveData(facilityType);
            if (saveData == null) continue;

            // Check if there's an active renovation
            if (saveData.mandirRenovationStatus == MandirRenovationStatus.IN_PROGRESS &&
                !string.IsNullOrEmpty(saveData.endRenovationTime))
            {
                if (DateTime.TryParse(saveData.endRenovationTime, out var endTime))
                {
                    // FIX 2: Handle already completed timers
                    if (endTime <= DateTime.UtcNow)
                    {
                        Debug.Log($"[SpecialMandirSpawnManager] Timer for {facilityType} already completed, finishing now");
                        CompleteTimer(facilityType);
                    }
                    else
                    {
                        Debug.Log($"[SpecialMandirSpawnManager] Resuming timer for {facilityType}");
                        signalManager?.SendSignal(new OnSpecialMandirSpawnTimerStarted { facility = facilityType });
                        StartTimerForFacility(facilityType);
                    }
                }
            }
        }
    }

    #region Public API

    public void StartSpawnTimer(FacilityTypes facility)
    {
        if (!facilityConfigs.TryGetValue(facility, out var config))
        {
            Debug.LogError($"[SpecialMandirSpawnManager] No config found for facility: {facility}");
            return;
        }

        var saveData = GetFacilitySaveData(facility);
        if (saveData == null) return;

        saveData.mandirRenovationStatus = MandirRenovationStatus.NOT_STARTERD;

        int spawnTime = config.GetSpawnTimeInSeconds();
          Debug.Log($"[SpecialMandirSpawnManager] Starting spawn timer for {facility}: {spawnTime}s");

        signalManager?.SendSignal(new OnSpecialMandirSpawnTimerStarted { facility = facility });

        StartTimerWithDuration(facility, spawnTime);
    }

    public void StartRenovationTimer(FacilityTypes facility)
    {
        if (!facilityConfigs.TryGetValue(facility, out var config))
        {
            Debug.LogError($"[SpecialMandirSpawnManager] No config found for facility: {facility}");
            return;
        }

        var saveData = GetFacilitySaveData(facility);
        if (saveData == null) return;

        int renovationTime = config.GetRenovationTimeForLevel(saveData.Level);
        Debug.Log($"[SpecialMandirSpawnManager] Starting renovation for {facility} level {saveData.Level}: {renovationTime}s");
        StartTimerWithDuration(facility, renovationTime);
    }

    public void SkipTimeWithAd(FacilityTypes facility)
    {
        if (!facilityConfigs.TryGetValue(facility, out var config))
        {
            Debug.LogError($"[SpecialMandirSpawnManager] No config found for facility: {facility}");
            return;
        }

        var saveData = GetFacilitySaveData(facility);
        if (saveData == null || saveData.mandirRenovationStatus != MandirRenovationStatus.IN_PROGRESS)
        {
            Debug.LogWarning($"[SpecialMandirSpawnManager] Cannot skip - no active timer for {facility}");
            return;
        }

        if (!activeTimers.TryGetValue(facility, out var timer))
        {
            Debug.LogWarning($"[SpecialMandirSpawnManager] No active timer found for {facility}");
            return;
        }

        float speedUpTime = config.GetSpeedUpTimeInSeconds();

        var newEndTime = timer.ReduceTimer(speedUpTime);

        saveData.endRenovationTime = newEndTime.ToString();
        saveData.adSkippedTime = timer.AdSkippedTime;

        MarkFacilityDataDirty(facility);

        Debug.Log($"[SpecialMandirSpawnManager] Skipped {speedUpTime}s for {facility}");
    }

    public TimeSpan? GetRemainingTime(FacilityTypes facility)
    {
        var saveData = GetFacilitySaveData(facility);
        if (saveData == null || saveData.mandirRenovationStatus != MandirRenovationStatus.IN_PROGRESS)
            return null;

        if (DateTime.TryParse(saveData.endRenovationTime, out var endTime))
        {
            var remaining = endTime - DateTime.UtcNow;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        return null;
    }

    public bool IsProcessing(FacilityTypes facility)
    {
        var saveData = GetFacilitySaveData(facility);
        return saveData != null && saveData.mandirRenovationStatus == MandirRenovationStatus.IN_PROGRESS;
    }

    public int GetMaxLevel(FacilityTypes facility)
    {
        if (facilityConfigs.TryGetValue(facility, out var config))
        {
            return config.GetMaxLevel();
        }
        return 0;
    }

    #endregion

    #region Timer Management

    private void StartTimerWithDuration(FacilityTypes facility, float durationInSeconds)
    {
        var saveData = GetFacilitySaveData(facility);
        if (saveData == null) return;

        DateTime now = DateTime.UtcNow;
        saveData.startRenovationTime = now.ToString();
        saveData.endRenovationTime = now.AddSeconds(durationInSeconds).ToString();
        saveData.originalTotalDuration = durationInSeconds;
        saveData.adSkippedTime = 0f;
        saveData.mandirRenovationStatus = MandirRenovationStatus.IN_PROGRESS;

        MarkFacilityDataDirty(facility);

        StartTimerForFacility(facility);
    }

    private void StartTimerForFacility(FacilityTypes facility)
    {
        // Stop existing timer if any
        if (activeTimers.TryGetValue(facility, out var existingTimer))
        {
            existingTimer.StopTimer();
            activeTimers.Remove(facility);
        }

        var saveData = GetFacilitySaveData(facility);
        if (saveData == null) return;

        if (DateTime.TryParse(saveData.endRenovationTime, out var endTime) &&
            DateTime.TryParse(saveData.startRenovationTime, out var startTime))
        {
            // FIX 3: Complete timer if already finished
            if (DateTime.UtcNow >= endTime)
            {
                Debug.Log($"[SpecialMandirSpawnManager] Timer for {facility} already finished");
                CompleteTimer(facility);
                return;
            }

            saveData.mandirRenovationStatus = MandirRenovationStatus.IN_PROGRESS;
            MarkFacilityDataDirty(facility);

            var timer = UtcTimerUtility.CreatePersistedTimer(
                endTime,
                (span, progress) => OnTick(facility, span, progress),
                () => CompleteTimer(facility),
                startTime,
                saveData.originalTotalDuration,
                saveData.adSkippedTime,
                true
            );

            activeTimers[facility] = timer;

            Debug.Log($"[SpecialMandirSpawnManager] Timer started for {facility}, ends at {endTime}");
        }
    }

    private void OnTick(FacilityTypes facility, TimeSpan span, float progress)
    {
        signalManager?.SendSignal(new OnRenovationProgress
        {
            facility = facility,
            span = span,
            progress = progress
        });
    }

    private void CompleteTimer(FacilityTypes facility)
    {
        Debug.Log($"[SpecialMandirSpawnManager] Completing timer for {facility}");

        var saveData = GetFacilitySaveData(facility);
        if (saveData == null) return;

        // Remove from active timers
        activeTimers.Remove(facility);

        // Clear timer data
        saveData.endRenovationTime = string.Empty;
        saveData.startRenovationTime = string.Empty;
        saveData.originalTotalDuration = 0f;
        saveData.adSkippedTime = 0f;
        saveData.mandirRenovationStatus = MandirRenovationStatus.NOT_STARTERD;

        MarkFacilityDataDirty(facility);

        // Send completion signal
        signalManager?.SendSignal(new OnSpecialMandirTimerCompleted { facility = facility });
    }

    #endregion

    #region Save System Integration

    private SpecialMandirSaveDataBase GetFacilitySaveData(FacilityTypes facility)
    {
        switch (facility)
        {
            case FacilityTypes.KARTHIKEYA:
                return SaveSystemHelper.KarthikeyaSaveData?.Data;

            // Add new facilities here:
            // case FacilityTypes.DEVI:
            //     return SaveSystemHelper.DeviSaveData?.Data;

            default:
                Debug.LogError($"[SpecialMandirSpawnManager] No save data handler for facility: {facility}");
                return null;
        }
    }

    private void MarkFacilityDataDirty(FacilityTypes facility)
    {
        switch (facility)
        {
            case FacilityTypes.KARTHIKEYA:
                SaveSystemHelper.KarthikeyaSaveData?.MarkAsDirty();
                break;

            // Add new facilities here:
            // case FacilityTypes.DEVI:
            //     SaveSystemHelper.DeviSaveData?.MarkAsDirty();
            //     break;

            default:
                Debug.LogWarning($"[SpecialMandirSpawnManager] Cannot mark dirty - no handler for: {facility}");
                break;
        }
    }

    #endregion
}

public enum MandirRenovationStatus
{
    NOT_STARTERD,
    IN_PROGRESS,
    COMPLETED
}

public class OnSpecialMandirTimerCompleted
{
    public FacilityTypes facility;
}

public class OnSpecialMandirSpawnTimerStarted
{
    public FacilityTypes facility;
}