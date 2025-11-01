using UnityEngine;
using NaughtyAttributes;
using TMPro;
using DG.Tweening;
using UnityEngine.UI;
using System;
using Utils.Signals;
using Utils.ServiceLocator;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Ads;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.UI;
using Nukebox.Input;
using PrimaryMeta;
using Nukebox.Games.MissionSystem.Core;
using System.Collections.Generic;

public class GaneshaUIController : MonoBehaviour, IAndroidBackButtonReceiver
{
    [Header("Button References: ")]
    [SerializeField] private Button visitMandirButton;
    [SerializeField] private Button disabledVisitMandirButton;
    [SerializeField] private Button renovateButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button adsButton;

    [Header("UI State GameObjects: ")]
    [SerializeField] private GameObject renovateTempleObject;
    [SerializeField] private GameObject renovateDisabledObject;
    [SerializeField] private GameObject renovationCompletedObject;
    [SerializeField] private GameObject renovationProgressObject;

    [Header("Tooltip UI: ")]
    [SerializeField] private GameObject tooltipProgressGameobject;

    [Header("Progress UI References: ")]
    [SerializeField] private Slider renovationProgressSlider;
    [SerializeField] private TextMeshProUGUI renovationProgressText;

    [Header("Text References: ")]
    [SerializeField] private TextMeshProUGUI unlockLevelText;
    [SerializeField] private TextMeshProUGUI nextRenovationLevelText;
    [SerializeField] private TextMeshProUGUI speedUpText;

    [Header("SO References: ")]
    [SerializeField] private GaneshUnlockConfigSO ganeshaConfig;

    private ISignalManager signalManager;
    private GaneshaRenovationManager renovationManager;

    [SerializeField] private DeityVisitMissionConfigSO ganeshVisitMissionConfig;

    private void Awake()
    {
        AssignButtonFunction();
        signalManager = ServiceLocator.GetService<ISignalManager>();
        BackButtonDispatcher.Instance.AddReceiver(this);
    }

    private void OnEnable()
    {
        //signalManager.AddListener<OnGaneshaFacilityClickedSignal>(OnFacilityClicked);
        signalManager.AddListener<OnGaneshaRenovationStartedSignal>(OnRenovationStarted);
        signalManager.AddListener<OnGaneshaRenovationCompletedSignal>(OnRenovationCompleted);
        signalManager.AddListener<OnGaneshaRenovationProgress>(UpdateRenovationProgress);
    }

    private void OnDisable()
    {
        //signalManager.RemoveListener<OnGaneshaFacilityClickedSignal>(OnFacilityClicked);
        signalManager.RemoveListener<OnGaneshaRenovationStartedSignal>(OnRenovationStarted);
        signalManager.RemoveListener<OnGaneshaRenovationCompletedSignal>(OnRenovationCompleted);
        signalManager.RemoveListener<OnGaneshaRenovationProgress>(UpdateRenovationProgress);
    }

    private void Start()
    {
        ganeshVisitMissionConfig = Resources.Load<DeityVisitMissionConfigSO>("DeityVisitMissionConfigSO");
    }

    private void CloseUIThroughSignal<T>(T signal)
    {
        CloseGaneshaUI();
    }

    private void AssignButtonFunction()
    {
        renovateButton.onClick.AddListener(RenovateGaneshaMandir);
        //disabledVisitMandirButton.onClick.AddListener(ShowTooltip);
        visitMandirButton.onClick.AddListener(VisitMandir);
        closeButton.onClick.AddListener(CloseGaneshaUI);

        // Setup speed up button
        if (speedUpText != null && ganeshaConfig != null)
        {
            var speedUpLoca = LocalizationManager.Instance.Service.Get("Renovation_Speed_UP", speedUpText);
            speedUpLoca = SafeFormatter.TryFormat(speedUpLoca, $"{Mathf.CeilToInt(ganeshaConfig.SpeedUpTimeInSeconds) / 60}");
            speedUpText.text = speedUpLoca;
        }

        adsButton.onClick.AddListener(() =>
        {
            AdsManager.Instance.ShowAd(AdsPlacement.SpeedUp, (success, result) =>
            {
                if (success && renovationManager != null)
                {
                    AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.AdWatch, AnalyticsProviders.Firebase,
                        new AnalyticsParameter(AnalyticsParameterNames.Placement, AdsPlacement.SpeedUp));
                }
            });
        });
    }

    private void RemoveButtonFunctions()
    {
        renovateButton.onClick.RemoveListener(RenovateGaneshaMandir);
        //disabledVisitMandirButton.onClick.RemoveListener(ShowTooltip);
        visitMandirButton.onClick.RemoveListener(VisitMandir);
        closeButton.onClick.RemoveListener(CloseGaneshaUI);
        adsButton.onClick.RemoveAllListeners();
    }

    //private void OnFacilityClicked(OnGaneshaFacilityClickedSignal signal)
    //{
    //    SetupUI();
    //}

    public void SetupUI()
    {
        renovationManager = ServiceLocator.GetService<GaneshaRenovationManager>();

        if (renovationManager == null)
        {
            Debug.LogError("GaneshaRenovationManager not found!");
            return;
        }

        UpdateUIBasedOnRenovationStatus();

        // Bring camera focus and show UI
        var camera = ServiceLocator.GetService<CameraMovement>();
        camera?.HandleCameraLockState(true);

        gameObject.SetActive(true);
    }

    private void UpdateUIBasedOnRenovationStatus()
    {
        // Hide all UI states first
        HideAllUIStates();

        var gameData = SaveSystemHelper.GameData.Data;
        var status = renovationManager.CurrentStatus;

        switch (status)
        {
            case GaneshaRenovationStatus.AVAILABLE:
                ShowRenovateTempleUI();
                break;

            case GaneshaRenovationStatus.IN_PROGRESS:
                ShowRenovationProgressUI();
                break;

            case GaneshaRenovationStatus.COMPLETED_CURRENT_DIVINITY:
                ShowRenovateDisabledUI();
                break;

            case GaneshaRenovationStatus.ALL_COMPLETED:
                ShowRenovationCompletedUI();
                break;

            case GaneshaRenovationStatus.NOT_AVAILABLE:
            default:
                ShowRenovateDisabledUI();
                break;
        }

        // Update visit button availability
        UpdateVisitButtonAvailability(status);
    }

    private void HideAllUIStates()
    {
        renovateTempleObject.SetActive(false);
        renovateDisabledObject.SetActive(false);
        renovationCompletedObject.SetActive(false);
        renovationProgressObject.SetActive(false);
        //tooltipProgressGameobject.SetActive(false);
    }

    private void ShowRenovateTempleUI()
    {
        renovateTempleObject.SetActive(true);
    }

    private void ShowRenovateDisabledUI()
    {
        renovateDisabledObject.SetActive(true);
        //tooltipProgressGameobject.SetActive(true);

        int nextLevel = renovationManager.GetNextAvailableDivinityLevel();
        nextRenovationLevelText.text = nextLevel.ToString();

        //if (nextLevel > 0 && nextRenovationLevelText != null)
        //{
        //    var nextRenovationText = LocalizationManager.Instance.Service.Get("Next_Renovation_Level", nextRenovationLevelText);
        //    nextRenovationLevelText.text = SafeFormatter.TryFormat(nextRenovationText, nextLevel);
        //}
        //else if (nextRenovationLevelText != null)
        //{
        //    nextRenovationLevelText.text = LocalizationManager.Instance.Service.Get("No_More_Renovations", nextRenovationLevelText);
        //}
    }

    private void ShowRenovationCompletedUI()
    {
        renovationCompletedObject.SetActive(true);
    }

    private void ShowRenovationProgressUI()
    {
        renovationProgressObject.SetActive(true);

        // Start updating progress
        InvokeRepeating(nameof(UpdateProgressText), 0f, 1f);
    }

    private void UpdateVisitButtonAvailability(GaneshaRenovationStatus status)
    {
        // Enable visit if renovation is completed or not in progress
        //bool canVisit = status != GaneshaRenovationStatus.IN_PROGRESS &&
        //               status != GaneshaRenovationStatus.NOT_AVAILABLE;

        //visitMandirButton.gameObject.SetActive(canVisit);
        //disabledVisitMandirButton.gameObject.SetActive(!canVisit);
    }

    private void UpdateProgressText()
    {
        if (renovationManager != null && renovationManager.CurrentStatus == GaneshaRenovationStatus.IN_PROGRESS)
        {
            string remainingTime = renovationManager.GetRemainingTime();
            if (renovationProgressText != null)
            {
                renovationProgressText.text = remainingTime;
            }
        }
        else
        {
            CancelInvoke(nameof(UpdateProgressText));
        }
    }

    private void ShowTooltip()
    {
      //  tooltipProgressGameobject.SetActive(true);

        var gameData = SaveSystemHelper.GameData.Data;
        int nextLevel = renovationManager.GetNextAvailableDivinityLevel();

        if (nextLevel > 0 && unlockLevelText != null)
        {
            var tooltipText = LocalizationManager.Instance.Service.Get("Unlock_At_Divinity", unlockLevelText);
            unlockLevelText.text = SafeFormatter.TryFormat(tooltipText, nextLevel);
        }
        else if (unlockLevelText != null)
        {
            unlockLevelText.text = LocalizationManager.Instance.Service.Get("Max_Level_Reached", unlockLevelText);
        }
    }

    private void RenovateGaneshaMandir()
    {
        if (renovationManager != null && renovationManager.CurrentStatus == GaneshaRenovationStatus.AVAILABLE)
        {
            var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            feedbackManager?.PlayUIButtonSound();

            OnGaneshaRenovationButtonClicked signal = new();
            signalManager.SendSignal(signal);

            // Update UI immediately
            UpdateUIBasedOnRenovationStatus();
        }
    }

    private void VisitMandir()
    {
        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager?.PlayUIButtonSound();

        OnGaneshaVisitButtonClickedSignal signal = new();
        signalManager.SendSignal(signal);

        TriggerGaneshVisitMission();
    }

    private void TriggerGaneshVisitMission()
    {
        if (ganeshVisitMissionConfig == null)
        {
            Debug.LogWarning("DeityVisitMissionConfig not assigned!");
            return;
        }

        GameData gameData = SaveSystemHelper.GameData.Data;
        int currentDivinityLevel = gameData.divinityLevel;

        string missionId = ganeshVisitMissionConfig.GetGaneshVisitMissionForLevel(currentDivinityLevel);

        if (!string.IsNullOrEmpty(missionId))
        {
            MissionEvents.OnMissionProgress?.Invoke(missionId, 1);
            Debug.Log($"Triggered Ganesh visit mission {missionId} at divinity level {currentDivinityLevel}");
        }
    }

    private void CloseGaneshaUI()
    {
        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager?.PlayUIButtonSound(true);

        var camera = ServiceLocator.GetService<CameraMovement>();
        camera?.HandleCameraLockState(false);

        gameObject.SetActive(false);
    }

    // Signal handlers
    private void OnRenovationStarted(OnGaneshaRenovationStartedSignal signal)
    {
        UpdateUIBasedOnRenovationStatus();
    }

    private void OnRenovationCompleted(OnGaneshaRenovationCompletedSignal signal)
    {
        CancelInvoke(nameof(UpdateProgressText));
        UpdateUIBasedOnRenovationStatus();

        // Show completion effect or notification
        Debug.Log("Ganesha renovation completed!");

        // Play completion sound
        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager?.PlayAudioClip("Renovation Complete");
    }

    private void UpdateRenovationProgress(OnGaneshaRenovationProgress progress)
    {
        if (renovationProgressSlider != null)
        {
            renovationProgressSlider.value = progress.progress;
        }
    }

    public void OnBackKeyPressed()
    {
        CloseGaneshaUI();
    }

    private void OnDestroy()
    {
        RemoveButtonFunctions();
        CancelInvoke();
        BackButtonDispatcher.Instance?.RemoveReceiver(this);
    }
}

public class OnGaneshaVisitButtonClickedSignal
{

}

public class OnGaneshaFacilityClickedSignal
{

}