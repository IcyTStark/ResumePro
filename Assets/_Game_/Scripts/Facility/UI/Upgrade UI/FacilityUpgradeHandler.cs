using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

using Utils.Signals;
using Utils.ServiceLocator;

using DG.Tweening;
using PrimaryMeta;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Core;
using System;
using Nukebox.Games.UI;
using Nukebox.Games.Mission.Manager;
using Nukebox.Games.Utils;
using Nukebox.Games.MissionSystem.UI;
using Nukebox.Games.StaticCoroutineScheduler;
using Nukebox.Games.Feature.SaadhuRudraModule.Data;

public class FacilityUpgradeHandler : MonoBehaviour, IAndroidBackButtonReceiver
{
    [SerializeField] private GameObject blackBg;
    [SerializeField] private GameObject holdToContinueTooltip;

    [Header("Text References: ")]
    [SerializeField] private TextMeshProUGUI headingText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private Transform cardTransform;

    [Header("Icon References: ")]
    [SerializeField] private Image facilityImage;

    [Header("Progress Bar References: ")]
    [SerializeField] private Slider facilityLevelSlider;
    [SerializeField] private TextMeshProUGUI facilityPercentCompleteText;

    [Header("Facility Upgrade Template References: ")]
    [SerializeField] private GameObject facilityUpgradeTemplate;
    [SerializeField] private Transform upgradeParentTransfrom;

    [Header("Button References: ")]
    [SerializeField] private Button closeButton;

    [Header("Upgrade References: ")]
    [SerializeField] private ServeTimeHandlerUI serveTime;
    [SerializeField] private CapacityHandlerUI capacity;
    [SerializeField] private VolunteerHandlerUI volunteer;
    [SerializeField] private SpecialItemHandlerUI special;

    [SerializeField] private DoTweenBasicConfig facilityUpgradeDoTweenConfig;

    [SerializeField] private Button visitTemple;

    private Facility facility;

    private ISignalManager signalManager;

    private Action<OpenMandirUpgradeUISignal> _mandirUIOpenSignal;
    private Action<OnGaneshaFacilityClickedSignal> _ganeshMandirUIOpenSignal;

    private Action<OnRathIntroductionSignal> _rathIntroductionSignalHandler;
    private Coroutine missionCardCoroutine;

    private void Awake()
    {
        closeButton.onClick.AddListener(() =>
        {
            CloseFacilityUI();
        });
        if (visitTemple)
        {
            visitTemple.onClick.AddListener(() =>
            {
                VisitGaneshTemple();
            });
        }
        _ganeshMandirUIOpenSignal = HandleCloseSignal;
        _mandirUIOpenSignal = HandleCloseSignal;
        _rathIntroductionSignalHandler = HandleCloseSignal;

        CustomDebug.Log(this.GetType().Name, "Awake called");

        signalManager ??= ServiceLocator.GetService<ISignalManager>();
        BackButtonDispatcher.Instance.AddReceiver(this);
        ServiceLocator.RegisterService(this);
    }

    private void HandleCloseSignal<T>(T signal)
    {
        CloseFacilityUI();
    }

    private void VisitGaneshTemple()
    {
        OpenAaratiMenu signal = new()
        {
            templeType = TempleType.Ganesh_Temple
        };

        signalManager?.SendSignal(signal);
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnServeTimeUpdatedSignal>(SetSliderValue);

        signalManager.AddListener(_mandirUIOpenSignal);
        signalManager.AddListener(_ganeshMandirUIOpenSignal);
        signalManager.AddListener(_rathIntroductionSignalHandler);
        signalManager?.AddListener<OpenSaadhuRudraPopupSignal>(CloseFacilityPopup);
        signalManager?.AddListener<OpenDonationBoxUISignal>(CloseFacilityPopup);

        signalManager.AddListener<OnOneServeCycleCompletedSignal>(SetIconAndHeading);
        FTUEManager.SignalBus += CloseFacility;

        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += UpdateText;
        var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();

        blackBg.SetActive(!ftueManager.IsSequenceCompleted("sequence3"));
        holdToContinueTooltip.SetActive(ftueManager.IsSequenceCompleted("sequence3") && !ftueManager.IsSequenceCompleted("sequence6"));
    }

    private void CloseFacilityPopup(OpenDonationBoxUISignal signal)
    {
        CloseFacilityUI();
    }

    private void CloseFacilityPopup(OpenSaadhuRudraPopupSignal signal)
    {
        CloseFacilityUI();
    }

    private void UpdateText()
    {
        SetIconAndHeading();
        SetLevelTextLocalisation();
    }

    private void CloseFacility(string obj)
    {
        if (obj == "CloseShoeLocker")
        {
            FTUEManager.SignalBus -= CloseFacility;
            CloseFacilityUI();
        }
    }

    public void InitializePanelBasedOnFacilityType(Facility facility, int numberOfUpgrades)
    {
        if (this.facility == facility)
        {
            return;
        }

        this.facility = facility;

        ResetPanel();

        SetIconAndHeading();

        this.gameObject.SetActive(true);

        bool isFacilityGaneshaTemple = facility is GaneshaTemple;
        if (visitTemple)
            visitTemple.gameObject.SetActive(isFacilityGaneshaTemple);
        if (facilityLevelSlider)
            facilityLevelSlider.transform.parent.gameObject.SetActive(!isFacilityGaneshaTemple);

        InitializeButtons();

        if (missionCardCoroutine != null)
            StaticCoroutineScheduler.Stop(missionCardCoroutine);

        missionCardCoroutine = StaticCoroutineScheduler.Schedule(() => { signalManager.SendSignal(new OnOpenFacilityPopup() { cardTransform = this.cardTransform }); }, gameObject.activeSelf ? 0.3f : 0.5f);
        signalManager.SendSignal<CloseDonationFacilityUI>(null);
        var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();

        if (facility.FacilityType == FacilityTypes.SHOELOCKER)
        {
            if (ftueManager != null && ftueManager.IsSequenceCompleted("sequence4") && !ftueManager.IsSequenceCompleted("sequence5"))
            {
                ftueManager.StartSequenceAsync("sequence5");
            }
        }

        if (facility.FacilityType == FacilityTypes.WASHAREA)
        {
            if (ftueManager != null && ftueManager.IsSequenceCompleted("sequence4") && !ftueManager.IsSequenceCompleted("sequence6"))
            {
                ftueManager.StartSequenceAsync("sequence6");
            }
        }

        MoveOutSideHUDSignal moveOutHUDSignal = new()
        {
            moveOutHUD = true
        };

        signalManager.SendSignal(moveOutHUDSignal);
    }

    private void InitializeButtons()
    {
        serveTime.Initialize(facility);
        capacity.Initialize(facility);
        volunteer.Initialize(facility);
        special.Initialize(facility);
    }

    private void SetIconAndHeading(OnOneServeCycleCompletedSignal signal = null)
    {
        if (facility is GaneshaTemple)
        {
            var ganeshBuildingName = $"{LocalizationManager.Instance.Service.Get(facility.FacilityUIConfigSO.FacilityName, headingText)}";
            headingText.text = $"{ganeshBuildingName}";
            facilityImage.sprite = facility.FacilityUIConfigSO.FacilityIcon;
            descriptionText.text = LocalizationManager.Instance.Service.Get(facility.FacilityUIConfigSO.DescriptionText, descriptionText);
            return;
        }

        var BuildingInstanceID = facility.FacilityInstanceCount switch
        {
            1 => "A",
            2 => "B",
            3 => "C",
            _ => "A"
        };

        //var buildingName = $@"{LocalizationManager.Instance.Service.Get(facility.FacilityUIConfigSO.FacilityName, headingText)} <font=""English"">{BuildingInstanceID}</font>";

        var buildingName = LocalizationManager.Instance.Service.Get(facility.FacilityUIConfigSO.FacilityName, headingText);

        headingText.text = $"{buildingName}";

        facilityImage.sprite = facility.FacilityUIConfigSO.FacilityIcon;

        descriptionText.text = LocalizationManager.Instance.Service.Get(facility.FacilityUIConfigSO.DescriptionText, descriptionText);
    }

    private void SetSliderValue(OnServeTimeUpdatedSignal onServeTimeUpdatedSignal)
    {
        if (facilityLevelSlider)
            facilityLevelSlider.DOValue(onServeTimeUpdatedSignal.sliderProgress, facilityUpgradeDoTweenConfig.Duration)
                             .SetEase(facilityUpgradeDoTweenConfig.EaseType);

        if (facilityPercentCompleteText)
            facilityPercentCompleteText.text = $"{onServeTimeUpdatedSignal.sliderProgress * 100}%";
        SetLevelTextLocalisation();
    }

    private void SetLevelTextLocalisation()
    {
        if (levelText)
        {
            var buildingText = LocalizationManager.Instance.Service.Get("Level_level", levelText);
            if (buildingText.Contains("{0}"))
            {
                buildingText = buildingText.Replace("{0}", facility.FacilityType == FacilityTypes.WASHAREA ? facility.MaxCapacityCount.ToString() : facility.ServeTimeLevel.ToString());
            }
            levelText.text = buildingText;
        }
    }

    public void CloseFacilityUI()
    {
        if (facility == null)
            return;

        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager.PlayUIButtonSound(isCloseButton: true);

        var camera = ServiceLocator.GetService<CameraMovement>();
        camera.HandleCameraLockState(shouldLockCamera: false);
        if (facility.FacilityType == FacilityTypes.SHOELOCKER)
        {
            FTUEManager.SignalBus?.Invoke("FTUE_TooltipActionDone");
        }
        this.gameObject.SetActive(false);
        signalManager?.SendSignal<HideHandTap>(null);

        MoveOutSideHUDSignal moveOutHUDSignal = new()
        {
            moveOutHUD = false
        };

        signalManager.SendSignal(moveOutHUDSignal);
    }

    private void OnDisable()
    {
        ResetPanel();

        this.facility = null;

        signalManager.RemoveListener<OnServeTimeUpdatedSignal>(SetSliderValue);

        signalManager.RemoveListener(_mandirUIOpenSignal);
        signalManager.RemoveListener(_ganeshMandirUIOpenSignal);
        signalManager.RemoveListener(_rathIntroductionSignalHandler);
        signalManager?.RemoveListener<OpenSaadhuRudraPopupSignal>(CloseFacilityPopup);
        signalManager?.RemoveListener<OpenDonationBoxUISignal>(CloseFacilityPopup);

        signalManager.RemoveListener<OnOneServeCycleCompletedSignal>(SetIconAndHeading);

        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= UpdateText;
        signalManager.SendSignal(new OnCloseFacilityPopup() { });
    }

    private void OnDestroy()
    {
        BackButtonDispatcher.Instance?.RemoveReceiver(this);
    }

    private void ResetPanel()
    {
        serveTime.Reset();
        capacity.Reset();
        volunteer.Reset();
        special.Reset();
    }

    public void OnBackKeyPressed()
    {
        CloseFacilityUI();
    }
}

public class OnServeTimeUpdatedSignal
{
    public float sliderProgress;
}

public class OnOneServeCycleCompletedSignal
{

}

