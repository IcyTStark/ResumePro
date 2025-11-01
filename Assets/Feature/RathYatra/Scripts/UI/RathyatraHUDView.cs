using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using UnityEngine.UI;
using TMPro;

using NaughtyAttributes;

using Utils.ServiceLocator;
using Utils.Signals;
using System;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Localization.Core;
using Nukebox.Games.MissionSystem;
using Nukebox.Games.Core;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Input;
using Nukebox.Games.View.Time;
using Nukebox.Games.Utils;
using System.Threading.Tasks;

public class RathyatraHUDView : MonoBehaviour
{
    [Header("HUD References: ")]
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private Slider progressSlider;
    private GameObject sliderParent;

    [SerializeField] private GameObject softGlowObject;

    [SerializeField] private TextMeshProUGUI descriptionText;

    [SerializeField] private GameObject rathyatraHUDView;

    [SerializeField] private Button hudButton;

    [SerializeField] private GameObject upgradeRathyatraButton;

    private ISignalManager signalManager;
    private ILocalizationService localizationService;

    [Header("Read only Variables: ")]
    [ReadOnly][SerializeField] private RathyatraConfig rathyatraConfig;

    [SerializeField] private RathyatraManager rathyatraManager;

    [SerializeField] private RathyatraBottomHUD rathyatraBottomHUD;

    private void Awake()
    {
        rathyatraConfig ??= Resources.Load<RathyatraConfig>("RathyatraConfig");

        Initialize();

        hudButton.onClick.AddListener(() =>
        {
            OnHudClicked();
        });
    }

    private void Start()
    {
        rathyatraManager = ServiceLocator.GetService<RathyatraManager>();

        bool isEventActive = rathyatraConfig.IsEventActive && EventTimerManager.Instance.Timer.IsGlobalEventActive;

        bool isSpecifiedMissionClaimed = GameMissionListener.Instance.MissionManagerLong.IsMissionIDClaimed(rathyatraConfig.UnlockMissionID);

        var isRathUnlocked = isEventActive && isSpecifiedMissionClaimed && EventTimerManager.Instance.Timer.IsGlobalEventActive;

        var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
        var isFtueSequenceCompleted = !ftueManager.IsSequenceCompleted("sequence8");

        //if (!isFtueSequenceCompleted) //For Future
        //    return;

        var _ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();

        if (isRathUnlocked && _ftueManager.IsSequenceCompleted("sequence21"))
            ShowHUD();
        else if (EventTimerManager.Instance.HasUserStarted && EventTimerManager.Instance.Timer.UserTimeRemaining.TotalSeconds <= 0 && EventTimerManager.Instance.Timer.IsGlobalEventActive)
            ShowHUD();
    }

    private void OnEnable()
    {
        signalManager?.AddListener<OnOfferingCollectedSignal>(UpdateProgress);
        signalManager?.AddListener<ShowRathytraHUDSignal>(ShowHUD);
        signalManager?.AddListener<OpenRathyatraBottomHUDSignal>(ShowRathyatraBottomHUD);
        //signalManager.AddListener<OnMissionCompleteSignal>(OnMissionCompleted);

        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += OnLanguageChange;

        FTUEManager.SignalBus += ShowCollectableHUD;
        EventTimerManager.OnEventEnded += OnEventEnded;
    }

    private void ShowRathyatraBottomHUD(OpenRathyatraBottomHUDSignal signal)
    {
        rathyatraBottomHUD.SetupUI();
    }

    private void OnEventEnded(EventTimerManager manager)
    {
        rathyatraHUDView.SetActive(false);
    }

    private void ShowCollectableHUD(string value)
    {
        if (value == "ShowEventCollectableHUD")
        {
            FTUEManager.SignalBus -= ShowCollectableHUD;
            ShowHUD();
        }
    }

    private void OnLanguageChange()
    {
        //SetDescription();
    }

    private void OnDisable()
    {
        signalManager?.RemoveListener<OnOfferingCollectedSignal>(UpdateProgress);
        signalManager?.RemoveListener<ShowRathytraHUDSignal>(ShowHUD);
        //signalManager.AddListener<OnMissionCompleteSignal>(OnMissionCompleted);

        EventTimerManager.OnEventEnded -= OnEventEnded;

        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= OnLanguageChange;
    }

    private void Initialize()
    {
        signalManager ??= ServiceLocator.GetService<ISignalManager>();

        localizationService ??= LocalizationManager.Instance.Service;

        sliderParent ??= progressSlider.transform.parent.gameObject;
    }

    private void ShowHUD(ShowRathytraHUDSignal signal = null)
    {
        Initialize();

        //SetDescription();

        UpdateProgress();

        rathyatraHUDView.SetActive(true);
    }

    private void SetDescription()
    {
        var descriptionKey = GetLocaKeyBasedOnEventState();
        var description = localizationService.Get(descriptionKey, descriptionText);

        if (descriptionText != null)
            descriptionText.text = description;
    }

    private string GetLocaKeyBasedOnEventState()
    {
        var rathyatra = ServiceLocator.GetService<Rathyatra>();

        return rathyatraManager.CurrentRathyatraState switch
        {
            RathyatraState.Introduction => "RathyatraIndroductionDescription",
            RathyatraState.ActiveEvent => rathyatra.RathyatraLevel == 1 ? "RathyatraEventDescription" : "",
            _ => "RathyatraEventDescription"
        };
    }

    private void UpdateProgress(OnOfferingCollectedSignal signal = null)
    {
        var currentOffering = EconomyManager.Instance.GetOfferingAmount();
        var maxOffering = rathyatraConfig.EventTargetValue;

        if (EventTimerManager.Instance.HasUserStarted && EventTimerManager.Instance.Timer.UserTimeRemaining.TotalSeconds > 0 && (currentOffering < maxOffering))
        {
            //var offeringCollected = EconomyManager.Instance.GetOfferingAmount();
            //var maxOffering = rathyatraConfig.EventTargetValue;

            progressText.text = $"{currentOffering}/{maxOffering}";
            progressSlider.value = maxOffering > 0 ? Mathf.Clamp01((float)currentOffering / maxOffering) : 0f;
        }
        else
        {
            var rathyatra = ServiceLocator.GetService<Rathyatra>();
            if (rathyatra.RathyatraLevel == 1)
            {
                if (EventTimerManager.Instance.Timer.UserTimeRemaining.TotalSeconds <= 0)
                {
                    var offeringCollected = EconomyManager.Instance.GetOfferingAmount();
                    progressText.text = $"{offeringCollected}";

                    progressSlider.value = 1;
                }

                upgradeRathyatraButton.SetActive(false);
                softGlowObject.SetActive(false);
                progressText.transform.parent.gameObject.SetActive(true);
            }
            else
            { 
                if(EventTimerManager.Instance.Timer.UserTimeRemaining.TotalSeconds <= 0)
                {
                    var offeringCollected = EconomyManager.Instance.GetOfferingAmount();
                    progressText.text = $"{offeringCollected}";

                    progressSlider.value = 1;

                    return;
                }

                upgradeRathyatraButton.SetActive(true);
                softGlowObject.SetActive(true);
                progressText.transform.parent.gameObject.SetActive(false);
            }
        }
    }

    private void OnHudClicked()
    {
        var currentState = rathyatraManager.CurrentRathyatraState;

        switch (currentState)
        {
            case RathyatraState.Introduction:
                signalManager.SendSignal(new OpenRathYatraPopUpSignal());
                break;

            case RathyatraState.ActiveEvent:
                HandleActiveEvent();
                break;

            default:
                Debug.LogWarning($"Unhandled RathyatraState: {currentState}");
                break;
        }
    }

    private void HandleActiveEvent()
    {
        var rathyatra = ServiceLocator.GetService<Rathyatra>();
        if (rathyatra.RathyatraLevel == 1 || EventTimerManager.Instance.Timer.UserTimeRemaining.TotalSeconds <= 0)
        {
            signalManager.SendSignal(new OpenRathyatraConversionPopUpSignal());
        }
        else
        {
            EventTimerManager.Instance.Timer.EndUserParticipation();
            GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(true);
            rathyatra.FocusCamera(() =>
            {
                GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(false);
                rathyatra.UpgradeRathYatra();
            });
        }
    }
}

public class OpenRathyatraBottomHUDSignal
{

}