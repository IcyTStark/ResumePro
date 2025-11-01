using UnityEngine;

using Utils.Signals;
using Utils.ServiceLocator;

using NaughtyAttributes;
using Nukebox.Games.MissionSystem;
using System;
using Nukebox.Games.Facilities.Facilities;
using Utils.Timer;
using System.Threading.Tasks;
using Nukebox.Games.Analytics.Core;
using static UnityEngine.UISystemProfilerApi;
using Nukebox.Games.GameSaveSystem.Data;

public enum TempleStatus
{
    WAITING_FOR_MISSION_COMPLETION,
    READY_FOR_RENOVATION,
    RENOVATING
}

public class TempleUpgradeManager : MonoBehaviour
{
    [Header("Config: ")]
    [SerializeField] private TempleUpgradeTimeConfig templeUpgradeTimeConfig;
    public TempleUpgradeTimeConfig TempleUpgradeTimeConfig => templeUpgradeTimeConfig;

    private int upgradeTime;
    public int UpgradeTime => upgradeTime;

    private float localTime;
    public float LocalTime => localTime;

    [SerializeField] [ReadOnly] private TempleStatus templeCurrentStatus;
    public TempleStatus TempleCurrentStatus => templeCurrentStatus;

    private bool isTempleRenovating = false;
    public bool IsTempleRenovating => templeCurrentStatus == TempleStatus.RENOVATING;

    private GameData gameData;
    private ISignalManager signalManager;
    private UpdatePlacementIconSignal updatePlacementIconSignal;

    private void Awake()
    {
        ServiceLocator.RegisterService(this);
        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnRenovationButtonClicked>(RenovateTemple);
        signalManager.AddListener<OnMissionCompleteSignal>(SetCurrentTempleStatus);
        signalManager.AddListener<OnRenovationEnded>(CompleteTempleRenovation);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<OnRenovationButtonClicked>(RenovateTemple);
        signalManager.RemoveListener<OnMissionCompleteSignal>(SetCurrentTempleStatus);
        signalManager.RemoveListener<OnRenovationEnded>(CompleteTempleRenovation);
    }

    private void Start()
    {
        gameData = SaveSystemHelper.GameData.Data;
        templeCurrentStatus = SaveSystemHelper.Facilities.Data.templeSaveData.currentTempleStatus;
        upgradeTime = templeUpgradeTimeConfig.ReturnUpgradeTimeBasedOnDivinity(gameData.divinityLevel);

        SetCurrentTempleStatus();
        StartTimer();
    }

    private void SetCurrentTempleStatus(OnMissionCompleteSignal signal = null)
    {
        if (templeCurrentStatus != TempleStatus.RENOVATING)
        {
            bool isAllMissionsCompleted = GameMissionListener.Instance.MissionManagerLong.DidClaimAllMissionFromCurrentPool();

            templeCurrentStatus = isAllMissionsCompleted ? TempleStatus.READY_FOR_RENOVATION : TempleStatus.WAITING_FOR_MISSION_COMPLETION;
            SaveSystemHelper.Facilities.Data.templeSaveData.currentTempleStatus = templeCurrentStatus;
            SaveData();
        }
    }

    public void DeductTimeAsync(float inSeconds)
    {
        var facilitiesMasterSaveData = SaveSystemHelper.Facilities.Data;
        var newEndTime = timerUtility.ReduceTimer(inSeconds);
        facilitiesMasterSaveData.templeSaveData.endRenovationTime = newEndTime.ToString();
        facilitiesMasterSaveData.templeSaveData.endRenovationTime = newEndTime.ToString();
        facilitiesMasterSaveData.templeSaveData.adSkippedTime = timerUtility.AdSkippedTime;

        SaveData();
        //localTime = Mathf.Max(0f, localTime - inSeconds);

         //timerUtility.ForceProgressUpdate();
    }

    private void CompleteTempleRenovation()
    {
        localTime = 0f;

        isTimerRunning = false;

        // Notify that renovation is complete
        signalManager?.SendSignal(new OnTempleRenovationCompletedSignal());

        //IncreamentDivinityLevel();
        templeCurrentStatus = TempleStatus.WAITING_FOR_MISSION_COMPLETION;
        signalManager?.SendSignal(new OnTempleRenovationTimerEnded());
        SetCurrentTempleStatus();
    }

    public string GetRemainingTime()
    {
        int hours = Mathf.FloorToInt(localTime / 3600);
        int minutes = Mathf.FloorToInt((localTime % 3600) / 60);
        int seconds = Mathf.FloorToInt(localTime % 60);

        string remainingTimeText = $"{hours:00}:{minutes:00}:{seconds:00}";
        return remainingTimeText;
    }

    private void RenovateTemple(OnRenovationButtonClicked signal)
    {
        upgradeTime = templeUpgradeTimeConfig.ReturnUpgradeTimeBasedOnDivinity(gameData.divinityLevel);
        var facilitiesMasterSaveData = SaveSystemHelper.Facilities.Data;

        facilitiesMasterSaveData.templeSaveData.endRenovationTime = DateTime.UtcNow.AddSeconds(upgradeTime).ToString();
        facilitiesMasterSaveData.templeSaveData.startRenovationTime = DateTime.UtcNow.ToString();
        facilitiesMasterSaveData.templeSaveData.originalTotalDuration = upgradeTime;
        facilitiesMasterSaveData.templeSaveData.adSkippedTime = 0f;
        SaveSystemHelper.Facilities.MarkAsDirty();
        StartTimer();

        //templeCurrentStatus = TempleStatus.RENOVATING;
        //signalManager?.SendSignal<OnTempleRenovationStartedSignal>();
    }

    private UtcTimerUtility timerUtility;
    private bool isTimerRunning;

    private void StartTimer() //OnTempleRenovationStartedSignal signal
    {
        if (isTimerRunning)
            return;
        var facilitiesMasterSaveData = SaveSystemHelper.Facilities.Data;
        var endTimeString = facilitiesMasterSaveData.templeSaveData.endRenovationTime;
        var startTimeString = facilitiesMasterSaveData.templeSaveData.startRenovationTime;
        float originalDuration = facilitiesMasterSaveData.templeSaveData.originalTotalDuration;
        float adSkippedTime = facilitiesMasterSaveData.templeSaveData.adSkippedTime;

        if (DateTime.TryParse(endTimeString, out var endTime) && DateTime.TryParse(startTimeString,out var startTime))
        {
            if (templeCurrentStatus == TempleStatus.RENOVATING && DateTime.UtcNow > endTime)
            {
                CompleteTempleRenovation();
                return;
            }

            if (endTime < DateTime.UtcNow)
                return;

            templeCurrentStatus = TempleStatus.RENOVATING;
            SaveSystemHelper.Facilities.Data.templeSaveData.currentTempleStatus = templeCurrentStatus;

            isTimerRunning = true;

            signalManager?.SendSignal<OnTempleRenovationStartedSignal>();

            timerUtility = UtcTimerUtility.CreatePersistedTimer(
            endTime,
            OnTick,
            CompleteTempleRenovation,
            startTime,
            originalDuration,
            adSkippedTime,
            true
        );
        }

        SaveData();
    }

    private void OnTick(TimeSpan span, float progress)
    {
        //timerText.text = $"{(int)span.TotalMinutes:00}:{span.Seconds:00}";
        signalManager?.SendSignal(new OnRenovationProgress {
            facility = FacilityTypes.TEMPLE,
            span = span,
            progress = progress });
    }

    public async void SaveData()
    {

    }

    public void IncreamentDivinityLevel()
    {
        if (GameMissionListener.Instance.MissionManagerLong.DidClaimAllMissionFromCurrentPool())
        {
            gameData.divinityLevel++;
            Save();
            signalManager?.SendSignal(new OnDivinityLevelIncreased { divinityLevel = gameData.divinityLevel });
            TriggerAnalytics(gameData.divinityLevel);
            SendNewDivinityLevelSignal();
        }
    }

    private void TriggerAnalytics(int divinityLevel)
    {
        var eventName = AnalyticsEventNames.SngDivinityIncreased.Replace("{x}", divinityLevel+"");
        AnalyticsManager.Instance.LogEvent(eventName, AnalyticsProviders.Singular);

        //Divinity
        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.Div_levelup, AnalyticsProviders.Firebase,
                    new AnalyticsParameter(AnalyticsParameterNames.DivinityLevel, divinityLevel));
    }

    private void SendNewDivinityLevelSignal()
    {
        updatePlacementIconSignal ??= new UpdatePlacementIconSignal();
        signalManager.SendSignal(updatePlacementIconSignal);
    }

    private async void Save()
    {
        SaveSystemHelper.GameData.Data = gameData;
    }

    public int GetUnClaimedMissionCount()
    {
        return GameMissionListener.Instance.MissionManagerLong.GetTotalUnClaimedMissionsInActivePool();
    }

    public int GetClaimedMissionCount()
    {
        return GameMissionListener.Instance.MissionManagerLong.GetTotalClaimedMissionsInActivePool();
    }

    public int GetTotalMissionCount()
    {
        return GameMissionListener.Instance.MissionManagerLong.GetTotalMissionsInActivePool();
    }
}

public class OnTempleRenovationCompletedSignal
{

}

public class OnTempleRenovationStartedSignal
{

}

public class OnMissionCompleteSignal
{

}

public class OnTempleRenovationTimerEnded
{

}