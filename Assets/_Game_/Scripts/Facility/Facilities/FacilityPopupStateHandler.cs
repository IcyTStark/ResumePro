using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.MissionSystem;
using Nukebox.Games.StaticCoroutineScheduler;
using Nukebox.Games.Core;
using System;
using Nukebox.Games.Facilities.Facilities;
using Nukebox.Games.MissionSystem.Core;
using System.Collections.Generic;
using Nukebox.Games.FTUE.Controller;

public class FacilityPopupStateHandler : MonoBehaviour
{
    [Header("Parent Objects")]
    [SerializeField] protected GameObject speedUpParent;
    [SerializeField] protected GameObject renovateParent;
    [SerializeField] protected GameObject visitParent;

    [Header("Timer Elements")]
    [SerializeField] protected GameObject timerBg;

    [Header("Buttons")]
    [SerializeField] protected Button renovateButton;
    [SerializeField] protected Button visitButton;

    protected TempleUpgradeManager templeUpgradeManager;
    protected ISignalManager signalManager;

    [SerializeField] protected DeityVisitMissionConfigSO deilVisitMissionConfig;

    protected virtual void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();

        SetupButtonListeners();
    }

    protected virtual void Start()
    {
        templeUpgradeManager = ServiceLocator.GetService<TempleUpgradeManager>();
        deilVisitMissionConfig = Resources.Load<DeityVisitMissionConfigSO>("DeityVisitMissionConfigSO");
    }

    protected virtual void OnEnable()
    {
        // Listen for renovation state changes
        signalManager?.AddListener<OnTempleRenovationStartedSignal>(OnRenovationStarted);
        signalManager?.AddListener<OnTempleRenovationCompletedSignal>(OnRenovationCompleted);

        // Listen for mission completion to update UI
        signalManager?.AddListener<OnMissionCompleteSignal>(OnMissionCompleted);

        FTUEManager.SignalBus += OpenShivAarati;
        FTUEManager.SignalBus += OpenRenovatePopup;

        // Update UI when popup opens
        StaticCoroutineScheduler.Schedule(() => UpdateUIBasedOnState(), 0);
    }

    protected virtual void OpenShivAarati(string obj)
    {
        if (obj == "ClickedOnSprite_VisitTempleButton")
        {
            FTUEManager.SignalBus -= OpenShivAarati;
            OnVisitClicked();
        }
    }

    protected virtual void OpenRenovatePopup(string obj)
    {
        if (obj == "ClickedOnSprite_RenovateButtonFromMandirUI")
        {
            FTUEManager.SignalBus -= OpenRenovatePopup;
            OnRenovateClicked();
        }
    }

    protected virtual void OnDisable()
    {
        signalManager?.RemoveListener<OnTempleRenovationStartedSignal>(OnRenovationStarted);
        signalManager?.RemoveListener<OnTempleRenovationCompletedSignal>(OnRenovationCompleted);
        signalManager?.RemoveListener<OnMissionCompleteSignal>(OnMissionCompleted);

        FTUEManager.SignalBus -= OpenShivAarati;
        FTUEManager.SignalBus -= OpenRenovatePopup;
    }

    protected virtual void SetupButtonListeners()
    {
        if (renovateButton != null)
        {
            renovateButton.onClick.AddListener(OnRenovateClicked);
        }

        if (visitButton != null)
        {
            visitButton.onClick.AddListener(OnVisitClicked);
        }
    }

    protected virtual void UpdateUIBasedOnState()
    {
        if (templeUpgradeManager == null)
        {
            templeUpgradeManager = ServiceLocator.GetService<TempleUpgradeManager>();
            if (templeUpgradeManager == null) return;
        }

        TempleStatus currentStatus = templeUpgradeManager.TempleCurrentStatus;

        // Check mission completion status
        bool isCurrentDivinityMissionCompleted = GameMissionListener.Instance.MissionManagerLong.DidClaimAllMissionFromCurrentPool();
        bool isAllMissionsCompleted = GameMissionListener.Instance.MissionManagerLong.DidClaimAllMissions();
        var gameData = SaveSystemHelper.GameData.Data;

        // Hide all parents first
        speedUpParent?.SetActive(false);
        renovateParent?.SetActive(false);
        visitParent?.SetActive(false);

        // Show timer background for renovating state
        timerBg?.SetActive(currentStatus == TempleStatus.RENOVATING);

        // Determine which state to show based on mission completion and temple status
        if (currentStatus == TempleStatus.RENOVATING)
        {
            ShowRenovatingState();
        }
        else if (ShouldShowRenovateButton(isCurrentDivinityMissionCompleted, isAllMissionsCompleted, gameData))
        {
            ShowRenovateState();
        }
        else
        {
            ShowVisitState();
        }
    }

    protected virtual bool ShouldShowRenovateButton(bool isCurrentDivinityMissionCompleted, bool isAllMissionsCompleted, GameData gameData)
    {
        return isCurrentDivinityMissionCompleted &&
               !isAllMissionsCompleted &&
               gameData.divinityLevel < GameManager.MAX_DIVNITY_LEVEL &&
               templeUpgradeManager.TempleCurrentStatus != TempleStatus.RENOVATING;
    }

    protected virtual void ShowRenovateState()
    {
        renovateParent?.SetActive(true);
        Debug.Log("[FacilityPopup] Showing renovate state");
    }

    protected virtual void ShowRenovatingState()
    {
        var gameData = SaveSystemHelper.GameData.Data;
        speedUpParent?.SetActive(gameData.divinityLevel > 0);
        timerBg?.SetActive(true);
        Debug.Log("[FacilityPopup] Showing renovating state with speed up option");
    }

    protected virtual void ShowVisitState()
    {
        visitParent?.SetActive(true);
        Debug.Log("[FacilityPopup] Showing visit state");
    }

    #region Button Handlers

    protected virtual void OnRenovateClicked()
    {
        // Check if renovation is allowed based on mission completion
        bool isCurrentDivinityMissionCompleted = GameMissionListener.Instance.MissionManagerLong.DidClaimAllMissionFromCurrentPool();
        bool isAllMissionsCompleted = GameMissionListener.Instance.MissionManagerLong.DidClaimAllMissions();
        var gameData = SaveSystemHelper.GameData.Data;

        if (ShouldShowRenovateButton(isCurrentDivinityMissionCompleted, isAllMissionsCompleted, gameData))
        {
            // Start renovation process
            //OpenRenovationUISignal signal = new();
            //signalManager.SendSignal(signal);

            OnRenovationButtonClicked signal = new();
            signalManager.SendSignal(signal);
            signalManager?.SendSignal<FTUEActionListenerSignal>(null);

            // Update UI immediately
            //UpdateUIBasedOnState();

            Debug.Log("[FacilityPopup] Renovation started");
        }
        else
        {
            Debug.LogWarning("[FacilityPopup] Cannot start renovation - missions not completed or other conditions not met");
        }
    }

    protected virtual void OnVisitClicked()
    {
        OpenAaratiMenu signal = new()
        {
            templeType = TempleType.Shiv_Temple
        };

        TriggerVisitMission();

        signalManager?.SendSignal(signal);

        LogAnalytics();
    }

    protected virtual void LogAnalytics()
    {
        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.Mandir,
            AnalyticsProviders.Firebase,
            new AnalyticsParameter(AnalyticsParameterNames.UpgradeType, "Mandir"),
            new AnalyticsParameter(AnalyticsParameterNames.UpgradeLevel, SaveSystemHelper.GameData.Data.divinityLevel));
    }

    protected virtual Dictionary<int, string> GetShivaVisitMissionMapping()
    {
        return new Dictionary<int, string>()
        {
            { 5, "M0183" },
            { 9, "M0190" },
            { 10, "M0191" }
        };
    }

    protected virtual void TriggerVisitMission()
    {
        if (deilVisitMissionConfig == null)
        {
            Debug.LogWarning("DeityVisitMissionConfig not assigned!");
            return;
        }

        GameData gameData = SaveSystemHelper.GameData.Data;
        int currentDivinityLevel = gameData.divinityLevel;

        string missionId = deilVisitMissionConfig.GetShivaVisitMissionForLevel(currentDivinityLevel);

        if (!string.IsNullOrEmpty(missionId))
        {
            MissionEvents.OnMissionProgress?.Invoke(missionId, 1);
            Debug.Log($"Triggered Shiva visit mission {missionId} at divinity level {currentDivinityLevel}");
        }
    }

    #endregion

    #region Signal Handlers

    protected virtual void OnRenovationStarted(OnTempleRenovationStartedSignal signal)
    {
        UpdateUIBasedOnState();
    }

    protected virtual void OnRenovationCompleted(OnTempleRenovationCompletedSignal signal)
    {
        UpdateUIBasedOnState();
    }

    protected virtual void OnMissionCompleted(OnMissionCompleteSignal signal)
    {
        // Update UI when missions are completed to potentially show renovate button
        UpdateUIBasedOnState();
    }

    #endregion
}