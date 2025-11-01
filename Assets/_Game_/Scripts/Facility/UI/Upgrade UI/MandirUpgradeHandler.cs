using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

using Utils.Signals;
using Utils.ServiceLocator;

using TMPro;
using Nukebox.Games.FTUE.Controller;
using PrimaryMeta;
using Nukebox.Games.Core;
using System;
using Nukebox.Games.Aarathi;
using Nukebox.Games.Facilities.Facilities;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.Ads;
using Nukebox.Games.UI;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.MissionSystem.UI;
using Nukebox.Games.Mission.Manager;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.MissionSystem.Core;

public class MandirUpgradeHandler : MonoBehaviour, IAndroidBackButtonReceiver
{
    private const int pecentageMultiplier = 100;

    [Header("Button References: ")]
    [SerializeField] private Button closeButton;
    [SerializeField] private Button adsButton;
    [SerializeField] private Button visitTemple;

    [Header("UI Booster Button References: ")]
    [SerializeField] private Button aartiButton;
    [SerializeField] private Button vipDarshanButton;
    [SerializeField] private Button bhajanButton;

    [Header("Upgrade Items References: ")]
    [SerializeField] private UpgradeMenuHUDItemBase[] upgradeMenuHUDItemBases;

    [Header("Temple Current Level Reference: ")]
    [SerializeField] private TextMeshProUGUI currentDivinityLevel;
    [SerializeField] private TextMeshProUGUI speedUpText;

    [Header("Waiting for Mission UI References: ")]
    [SerializeField] private GameObject completeMissionToAdvanceText;
    [SerializeField] private TextMeshProUGUI progressPercentageText;
    [SerializeField] private Slider missionCompletionProgressSlider;

    [Header("Renovation Button: ")]
    [SerializeField] private Button renovateButton;

    [Header("Renovation References: ")]
    [SerializeField] private GameObject renovationItemParent;
    [SerializeField] private Slider renovationProgressSlider;
    [SerializeField] private TextMeshProUGUI renovationProgressText;

    private ISignalManager signalManager;

    private TempleUpgradeManager templeUpgradeManager;

    private Action<OnBoosterActivatedSignal> _boosterSignalHandler;
    private Action<OpenFacilityUpgradeUISignal> _upgradeUISignalHandler;
    private Action<OnRathIntroductionSignal> _rathIntroductionSignalHandler;
    private Action<OnTempleRenovationCompletedSignal> _templeRenovationCompleteSignalHandler;

    private void Awake()
    {
        AddButtonListeners();

        _boosterSignalHandler = HandleCloseSignal;
        _upgradeUISignalHandler = HandleCloseSignal;
        _rathIntroductionSignalHandler = HandleCloseSignal;
        _templeRenovationCompleteSignalHandler = HandleCloseSignal;

        signalManager = ServiceLocator.GetService<ISignalManager>();
        signalManager?.AddListener<OnRenovationProgress>(UpdateSlider);

        BackButtonDispatcher.Instance.AddReceiver(this);
    }

    private void HandleCloseSignal<T>(T signal)
    {
        CloseFacilityUI();
    }

    private void OnEnable()
    {
        signalManager.AddListener(_boosterSignalHandler);
        signalManager.AddListener(_upgradeUISignalHandler);
        signalManager.AddListener(_rathIntroductionSignalHandler);
        signalManager.AddListener(_templeRenovationCompleteSignalHandler);

        signalManager.AddListener<OnMissionDataUpdatedSignal>(SetupUI);
        FTUEManager.SignalBus += CloseMandirUIAfterRenovateComplete;
        SetupCanvasOverride();

        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += OnLanguageChange;
    }

    private void OnLanguageChange()
    {
        string speedUpLoca = LocalizationManager.Instance.Service.Get("Renovation_Speed_UP", speedUpText);
        speedUpLoca = SafeFormatter.TryFormat(speedUpLoca, $"{Mathf.CeilToInt(templeUpgradeManager.TempleUpgradeTimeConfig.SpeedUpTimeInSeconds) / 60}");
        speedUpText.text = speedUpLoca;
    }

    private void SetupCanvasOverride()
    {
        var ftueManager = GetFTUEManager();
        if (ftueManager == null || ftueManager.IsRunning)
        {
            return;
        }

        DisableCanvasOverride();
    }

    private FTUEManager GetFTUEManager()
    {
        try
        {
            return ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[{nameof(MandirUpgradeHandler)}] Failed to get FTUEManager: {ex.Message}");
            return null;
        }
    }

    private void DisableCanvasOverride()
    {
        if (renovateButton == null)
        {
            Debug.LogWarning($"[{nameof(MissionManagerUI)}] RenovateButton is null, cannot disable canvas override.");
            return;
        }

        if (renovateButton.TryGetComponent(out Canvas canvas))
        {
            canvas.overrideSorting = false;
            Debug.Log($"[{nameof(MissionManagerUI)}] Disabled canvas override sorting for renovate button.");
        }
        else
        {
            Debug.LogWarning($"[{nameof(MissionManagerUI)}] No Canvas component found on renovate button.");
        }
    }

    private void OnDisable()
    {
        signalManager.RemoveListener(_boosterSignalHandler);
        signalManager.RemoveListener(_upgradeUISignalHandler);
        signalManager.RemoveListener(_rathIntroductionSignalHandler);
        signalManager.RemoveListener(_templeRenovationCompleteSignalHandler);

        signalManager.RemoveListener<OnMissionDataUpdatedSignal>(SetupUI);
        FTUEManager.SignalBus -= CloseMandirUIAfterRenovateComplete;

        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= OnLanguageChange;
    }

    private void OnDestroy()
    {
        visitTemple.onClick.RemoveListener(VisitTemple);
        signalManager?.RemoveListener<OnRenovationProgress>(UpdateSlider);
        BackButtonDispatcher.Instance?.RemoveReceiver(this);

    }

    private void CloseMandirUIAfterRenovateComplete(string obj)
    {
        if (obj == "CloseMandir")
        {
            CloseFacilityUI();
        }
    }

    private void AddButtonListeners()
    {
        closeButton.onClick.AddListener(() =>
        {
            var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            feedbackManager.PlayUIButtonSound(isCloseButton: true);

            CloseFacilityUI();
        });

        renovateButton.onClick.AddListener(() =>
        {
            var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            feedbackManager.PlayUIButtonSound();

            AssignButtonFunction();
        });

        string speedUpLoca = LocalizationManager.Instance.Service.Get("Renovation_Speed_UP", speedUpText);
        speedUpLoca = SafeFormatter.TryFormat(speedUpLoca, $"{Mathf.CeilToInt(templeUpgradeManager.TempleUpgradeTimeConfig.SpeedUpTimeInSeconds) / 60}");
        speedUpText.text = speedUpLoca;

        adsButton.onClick.AddListener(() =>
        {
            AdsManager.Instance.ShowAd(AdsPlacement.SpeedUp, (success, result) =>
            {
                if (success)
                {
                    AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.AdWatch, AnalyticsProviders.Firebase,
                        new AnalyticsParameter(AnalyticsParameterNames.Placement, AdsPlacement.SpeedUp));
                    templeUpgradeManager.DeductTimeAsync(templeUpgradeManager.TempleUpgradeTimeConfig.SpeedUpTimeInSeconds);
                }
            });
        });

        visitTemple.onClick.AddListener(VisitTemple);
    }

    private void VisitTemple()
    {
        OpenAaratiMenu signal = new()
        {
            templeType = TempleType.Shiv_Temple
        };

        TriggerShivaVisitMission();

        signalManager?.SendSignal(signal);
        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.Mandir,
            AnalyticsProviders.Firebase,
            new AnalyticsParameter(AnalyticsParameterNames.UpgradeType, "Mandir"),
            new AnalyticsParameter(AnalyticsParameterNames.UpgradeLevel, SaveSystemHelper.GameData.Data.divinityLevel));
    }

    public Dictionary<int, string> shivaVisitTempleVisitMission = new Dictionary<int, string>()
    {
        { 5, "M0183" },
        { 9, "M0190" },
        { 10, "M0191" }
    };

    private void TriggerShivaVisitMission()
    {
        GameData gameData = SaveSystemHelper.GameData.Data;

        int currentDivintyLevel = gameData.divinityLevel;

        foreach (var item in shivaVisitTempleVisitMission)
        {
            if (item.Key == currentDivintyLevel)
            {
                MissionEvents.OnMissionProgress?.Invoke(item.Value, 1);
            }
        }
    }

    public void InitializeAndOpen()
    {
        templeUpgradeManager ??= ServiceLocator.GetService<TempleUpgradeManager>();

        string speedUpLoca = LocalizationManager.Instance.Service.Get("Renovation_Speed_UP", speedUpText);
        speedUpLoca = SafeFormatter.TryFormat(speedUpLoca, $"{Mathf.CeilToInt(templeUpgradeManager.TempleUpgradeTimeConfig.SpeedUpTimeInSeconds) / 60}");
        speedUpText.text = speedUpLoca;

        SetupUI();

        signalManager = ServiceLocator.GetService<ISignalManager>();
        //Enable the pop-up
        signalManager?.SendSignal<FTUEActionListenerSignal>(null);
        gameObject.SetActive(true);
    }

    private void AssignButtonFunction()
    {
        OpenRenovationUISignal signal = new();
        signalManager.SendSignal(signal);
        signalManager?.SendSignal<FTUEActionListenerSignal>(null);
        CloseFacilityUI();
    }

    private void SetupUI(OnMissionDataUpdatedSignal signal = null)
    {
        currentDivinityLevel.text = SaveSystemHelper.GameData.Data.divinityLevel.ToString();

        InitializeBoostersItems();

        HandleUIItemsBasedOnTempleState();

        HandleWaitingForRenovationItems();
    }

    private void InitializeBoostersItems()
    {
        for (int i = 0; i < upgradeMenuHUDItemBases.Length; i++)
        {
            upgradeMenuHUDItemBases[i].Initialize();
        }
    }

    private void HandleUIItemsBasedOnTempleState()
    {
        //When waiting for mission to be completed
        completeMissionToAdvanceText.SetActive(templeUpgradeManager.TempleCurrentStatus == TempleStatus.WAITING_FOR_MISSION_COMPLETION);
        progressPercentageText.gameObject.SetActive(templeUpgradeManager.TempleCurrentStatus == TempleStatus.WAITING_FOR_MISSION_COMPLETION);
        missionCompletionProgressSlider.transform.parent.gameObject.SetActive(templeUpgradeManager.TempleCurrentStatus == TempleStatus.WAITING_FOR_MISSION_COMPLETION);

        //When ready for renovation
        var gameData = SaveSystemHelper.GameData.Data;
        if (gameData.divinityLevel < 9)
        {
            renovateButton.gameObject.SetActive(templeUpgradeManager.TempleCurrentStatus == TempleStatus.READY_FOR_RENOVATION);
        }
        else
        {
            renovateButton.gameObject.SetActive(false);
        }


        //When renovating
        renovationItemParent.SetActive(templeUpgradeManager.TempleCurrentStatus == TempleStatus.RENOVATING);
    }

    private void HandleWaitingForRenovationItems()
    {
        if (templeUpgradeManager.TempleCurrentStatus != TempleStatus.WAITING_FOR_MISSION_COMPLETION)
            return;

        float missionCompletePercentage = (float)templeUpgradeManager.GetClaimedMissionCount() / (float)templeUpgradeManager.GetTotalMissionCount();

        missionCompletionProgressSlider.value = missionCompletePercentage;

        progressPercentageText.text = $"{Mathf.RoundToInt(missionCompletePercentage * pecentageMultiplier)}%";
    }

    private void UpdateSlider(OnRenovationProgress onRenovation)
    {
        renovationProgressSlider.value = onRenovation.progress;
    }

    #region Close Functionality
    public void CloseFacilityUI()
    {
        signalManager.SendSignal<HideHandTap>(null);
        gameObject.SetActive(false);
        var camera = ServiceLocator.GetService<CameraMovement>();
        camera?.HandleCameraLockState(false);
    }

    public void OnBackKeyPressed()
    {
        CloseFacilityUI();
    }
    #endregion
}