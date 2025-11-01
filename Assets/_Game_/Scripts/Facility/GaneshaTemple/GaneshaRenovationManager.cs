using System;
using NaughtyAttributes;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;
using Utils.Timer;

public enum GaneshaRenovationStatus
{
    NOT_AVAILABLE,
    AVAILABLE,
    IN_PROGRESS,
    COMPLETED_CURRENT_DIVINITY,
    ALL_COMPLETED
}

public class GaneshaRenovationManager : MonoBehaviour
{
    [Header("Config: ")]
    [SerializeField] private GaneshUnlockConfigSO ganeshaConfig;
    public GaneshUnlockConfigSO GaneshaConfig => ganeshaConfig;

    [SerializeField][ReadOnly] private GaneshaRenovationStatus currentStatus;
    public GaneshaRenovationStatus CurrentStatus => currentStatus;

    private int upgradeTime;
    public int UpgradeTime => upgradeTime;

    private ISignalManager signalManager;
    private UtcTimerUtility timerUtility;
    private bool isTimerRunning;

    private void Awake()
    {
        ServiceLocator.RegisterService(this);
        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnGaneshaRenovationButtonClicked>(StartRenovation);
        signalManager.AddListener<OnGaneshaRenovationEnded>(CompleteRenovation);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<OnGaneshaRenovationButtonClicked>(StartRenovation);
        signalManager.RemoveListener<OnGaneshaRenovationEnded>(CompleteRenovation);
    }

    private void Start()
    {
        // IMPORTANT: Check for completed renovations first before updating status
        CheckForCompletedRenovation();
        UpdateRenovationStatus();
        StartTimerIfNeeded();
    }

    /// <summary>
    /// Checks if a renovation was supposed to finish while the game was closed
    /// </summary>
    private void CheckForCompletedRenovation()
    {
        var ganeshaData = SaveSystemHelper.Facilities.Data.ganeshaSaveData;

        // If there's no end time set, no renovation was in progress
        if (string.IsNullOrEmpty(ganeshaData.endRenovationTime))
            return;

        // If there's an end time, check if it has passed
        if (DateTime.TryParse(ganeshaData.endRenovationTime, out var endTime))
        {
            if (DateTime.UtcNow >= endTime)
            {
                Debug.Log($"[GaneshaRenovation] Renovation was supposed to finish at {endTime}, completing now...");

                // Complete the renovation that finished while game was closed
                CompleteRenovation(null);
            }
        }
    }

    public void UpdateRenovationStatus()
    {
        var gameData = SaveSystemHelper.GameData.Data;
        var ganeshaData = SaveSystemHelper.Facilities.Data.ganeshaSaveData;

        int currentDivinity = gameData.divinityLevel;

        // Check if renovation is currently in progress
        if (IsRenovationInProgress())
        {
            currentStatus = GaneshaRenovationStatus.IN_PROGRESS;
            return;
        }

        // Check if all renovations are completed
        if (ganeshaConfig.HasCompletedAllRenovations(currentDivinity) &&
            HasCompletedRenovationForDivinity(ganeshaConfig.GetHighestDivinityLevel()))
        {
            currentStatus = GaneshaRenovationStatus.ALL_COMPLETED;
            return;
        }

        // Check if renovation is available for current divinity
        if (ganeshaConfig.IsRenovationAvailableForDivinity(currentDivinity))
        {
            // Check if already completed for this divinity
            if (HasCompletedRenovationForDivinity(currentDivinity))
            {
                currentStatus = GaneshaRenovationStatus.COMPLETED_CURRENT_DIVINITY;
            }
            else
            {
                currentStatus = GaneshaRenovationStatus.AVAILABLE;
            }
            return;
        }

        // No renovation available for current divinity
        currentStatus = GaneshaRenovationStatus.NOT_AVAILABLE;
    }

    private bool IsRenovationInProgress()
    {
        var ganeshaData = SaveSystemHelper.Facilities.Data.ganeshaSaveData;

        if (string.IsNullOrEmpty(ganeshaData.endRenovationTime))
            return false;

        if (DateTime.TryParse(ganeshaData.endRenovationTime, out var endTime))
        {
            return DateTime.UtcNow < endTime;
        }

        return false;
    }

    private bool HasCompletedRenovationForDivinity(int divinityLevel)
    {
        var ganeshaData = SaveSystemHelper.Facilities.Data.ganeshaSaveData;
        return ganeshaData.completedRenovations.Contains(divinityLevel);
    }

    public int GetNextAvailableDivinityLevel()
    {
        var gameData = SaveSystemHelper.GameData.Data;
        return ganeshaConfig.GetNextAvailableDivinityLevel(gameData.divinityLevel);
    }

    private void StartRenovation(OnGaneshaRenovationButtonClicked signal)
    {
        var gameData = SaveSystemHelper.GameData.Data;
        var ganeshaData = SaveSystemHelper.Facilities.Data.ganeshaSaveData;

        upgradeTime = ganeshaConfig.GetRenovationTimeForDivinity(gameData.divinityLevel);

        ganeshaData.endRenovationTime = DateTime.UtcNow.AddSeconds(upgradeTime).ToString();
        ganeshaData.startRenovationTime = DateTime.UtcNow.ToString();
        ganeshaData.originalTotalDuration = upgradeTime;
        ganeshaData.adSkippedTime = 0f;
        ganeshaData.currentRenovatingDivinity = gameData.divinityLevel;

        SaveData();
        StartTimer();

        // Trigger renovation started signal
        signalManager?.SendSignal(new OnGaneshaRenovationStartedSignal());

        UpdateRenovationStatus();
    }

    private void StartTimer()
    {
        if (isTimerRunning)
            return;

        var ganeshaData = SaveSystemHelper.Facilities.Data.ganeshaSaveData;
        var endTimeString = ganeshaData.endRenovationTime;
        var startTimeString = ganeshaData.startRenovationTime;
        float originalDuration = ganeshaData.originalTotalDuration;
        float adSkippedTime = ganeshaData.adSkippedTime;

        if (DateTime.TryParse(endTimeString, out var endTime) && DateTime.TryParse(startTimeString, out var startTime))
        {
            // Double-check: if time has already passed, complete immediately
            if (DateTime.UtcNow >= endTime)
            {
                Debug.Log($"[GaneshaRenovation] Timer start detected renovation already finished, completing...");
                CompleteRenovation(null);
                return;
            }

            isTimerRunning = true;

            timerUtility = UtcTimerUtility.CreatePersistedTimer(
                endTime,
                OnTick,
                () => CompleteRenovation(null),
                startTime,
                originalDuration,
                adSkippedTime,
                true
            );
        }
    }

    private void StartTimerIfNeeded()
    {
        if (IsRenovationInProgress())
        {
            StartTimer();
            // Only send started signal if we're actually starting a timer (not if renovation was already completed)
            if (IsRenovationInProgress())
            {
                signalManager?.SendSignal(new OnGaneshaRenovationStartedSignal());
            }
        }
    }

    private void OnTick(TimeSpan span, float progress)
    {
        signalManager?.SendSignal(new OnGaneshaRenovationProgress
        {
            span = span,
            progress = progress
        });
    }

    private void CompleteRenovation(OnGaneshaRenovationEnded signal)
    {
        isTimerRunning = false;

        var ganeshaData = SaveSystemHelper.Facilities.Data.ganeshaSaveData;

        Debug.Log($"[GaneshaRenovation] Completing renovation for divinity level {ganeshaData.currentRenovatingDivinity}");

        // Add completed renovation to list
        if (!ganeshaData.completedRenovations.Contains(ganeshaData.currentRenovatingDivinity))
        {
            ganeshaData.completedRenovations.Add(ganeshaData.currentRenovatingDivinity);
            Debug.Log($"[GaneshaRenovation] Added divinity {ganeshaData.currentRenovatingDivinity} to completed renovations. Total completed: {ganeshaData.completedRenovations.Count}");
        }

        // Clear renovation timer data
        ganeshaData.endRenovationTime = "";
        ganeshaData.startRenovationTime = "";
        ganeshaData.originalTotalDuration = 0;
        ganeshaData.adSkippedTime = 0;
        ganeshaData.currentRenovatingDivinity = 0;

        // Save data before triggering signals
        SaveData();

        UpdateRenovationStatus();

        TriggerAnalytics();

        // Trigger renovation completed signal
        signalManager?.SendSignal(new OnGaneshaRenovationCompletedSignal());
    }

    public void DeductTimeAsync(float inSeconds)
    {
        var ganeshaData = SaveSystemHelper.Facilities.Data.ganeshaSaveData;
        var newEndTime = timerUtility.ReduceTimer(inSeconds);
        ganeshaData.endRenovationTime = newEndTime.ToString();
        ganeshaData.adSkippedTime = timerUtility.AdSkippedTime;

        SaveData();
    }

    private void TriggerAnalytics()
    {
        var gameData = SaveSystemHelper.GameData.Data;

        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.LevelUp, AnalyticsProviders.Firebase,
            new AnalyticsParameter(AnalyticsParameterNames.Building, "GaneshaTemple"),
            new AnalyticsParameter(AnalyticsParameterNames.DivinityLevel, gameData.divinityLevel));
    }

    private void SaveData()
    {
        SaveSystemHelper.Facilities.MarkAsDirty();
    }

    public string GetRemainingTime()
    {
        if (!IsRenovationInProgress())
            return "";

        var ganeshaData = SaveSystemHelper.Facilities.Data.ganeshaSaveData;

        if (DateTime.TryParse(ganeshaData.endRenovationTime, out var endTime))
        {
            var timeSpan = endTime - DateTime.UtcNow;
            if (timeSpan.TotalSeconds <= 0)
                return "00:00:00";

            int hours = (int)timeSpan.TotalHours;
            int minutes = timeSpan.Minutes;
            int seconds = timeSpan.Seconds;

            return $"{hours:00}:{minutes:00}:{seconds:00}";
        }

        return "";
    }

#if UNITY_EDITOR
    [Button("Force Complete Current Renovation")]
    private void ForceCompleteRenovation()
    {
        if (Application.isPlaying && IsRenovationInProgress())
        {
            CompleteRenovation(null);
        }
    }

    [Button("Debug Renovation Status")]
    private void DebugRenovationStatus()
    {
        var ganeshaData = SaveSystemHelper.Facilities.Data.ganeshaSaveData;
        Debug.Log($"[GaneshaRenovation] Current Status: {currentStatus}");
        Debug.Log($"[GaneshaRenovation] End Time: {ganeshaData.endRenovationTime}");
        Debug.Log($"[GaneshaRenovation] Completed Renovations: [{string.Join(", ", ganeshaData.completedRenovations)}]");
        Debug.Log($"[GaneshaRenovation] Current Time: {DateTime.UtcNow}");

        if (!string.IsNullOrEmpty(ganeshaData.endRenovationTime) && DateTime.TryParse(ganeshaData.endRenovationTime, out var endTime))
        {
            Debug.Log($"[GaneshaRenovation] Time Remaining: {(endTime - DateTime.UtcNow).TotalSeconds} seconds");
        }
    }
#endif
}

// Signals for Ganesha Renovation
public class OnGaneshaRenovationButtonClicked { }
public class OnGaneshaRenovationStartedSignal { }
public class OnGaneshaRenovationCompletedSignal { }
public class OnGaneshaRenovationEnded { }
public class OnGaneshaRenovationProgress
{
    public TimeSpan span;
    public float progress;
}