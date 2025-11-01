using UnityEngine;

using NaughtyAttributes;
using UnityEngine.UI;
using TMPro;

using Utils.ServiceLocator;
using Utils.Signals;
using Nukebox.Games.UI;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Localization.Core;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.EventSystem.Time;
using System;
using Nukebox.Games.Core;
using Nukebox.Games.Utils;
using System.Threading.Tasks;
using Nukebox.Games;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.View.Time;
using Nukebox.Games.Mission.Manager;
using Nukebox.Games.CurrencyManager.Utilities;
using Nukebox.Input;
using Nukebox.Games.GameSaveSystem.Data;

public enum RathyatraState
{
    Introduction,
    ActiveEvent,
    EventEnded
}

public class RathyatraPopUp : MonoBehaviour, IAndroidBackButtonReceiver
{
    [Header("PopUp Text References: ")]
    [SerializeField] private TextMeshProUGUI headingText;
    [SerializeField] private TextMeshProUGUI descriptionText;

    [Header("Button References: ")]
    [SerializeField] private Button continueButton;

    [Header("Time References: ")]
    [SerializeField] private TextMeshProUGUI remainingTimeText;
    [SerializeField] private Image timerFillImage;

    [Header("Timer Settings: ")]
    [SerializeField] private bool showDetailedTime = false;
    [SerializeField] private Color normalTimerColor = Color.white;
    [SerializeField] private Color warningTimerColor = Color.yellow;
    [SerializeField] private Color criticalTimerColor = Color.red;
    [SerializeField] private float warningThresholdHours = 24f;
    [SerializeField] private float criticalThresholdHours = 1f;

    [Header("Introduction PopUp Reference: ")]
    [SerializeField] private GameObject progressSliderObject;
    [SerializeField] private TextMeshProUGUI currentProgressText;
    [SerializeField] private Slider currentProgressSlider;

    [Header("EventEnd PopUp Reference: ")]
    [SerializeField] private GameObject rewardsParentObject;
    [SerializeField] private TextMeshProUGUI rewardText;

    private ISignalManager signalManager;
    private ILocalizationService localizationService;

    [Header("Read only Variables: ")]
    [NaughtyAttributes.ReadOnly][SerializeField] private RathyatraState currentPopUpState;
    [NaughtyAttributes.ReadOnly][SerializeField] private RathyatraConfig rathyatraConfig;
    private RathyatraManager rathyatraManager;

    // Timer system integration
    private EventTimer eventTimer;
    private bool isTimerInitialized = false;
    private FeedbackManager feedbackManager;

    private void Awake()
    {
        //For HUD View
        ServiceLocator.RegisterService(this);
        feedbackManager = ServiceLocator.GetService<FeedbackManager>();
    }


    #region Listeners And Management
    private void OnEnable()
    {
        BackButtonDispatcher.Instance?.AddReceiver(this);

        //Button Listeners
        continueButton.onClick.AddListener(CloseUI);

        //Signal Listeners
        signalManager?.AddListener<OnOfferingCollectedSignal>(UpdateProgress);

        //Language Listeners
        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += OnLanguageChange;

        //Timer Listeners
        SubscribeToTimerEvents();
        GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(false);
    }

    private void OnLanguageChange()
    {
        SetHeadingAndDescription();
    }

    private void OnDisable()
    {
        //Button Listeners
        continueButton.onClick.RemoveListener(CloseUI);

        //Signal Listeners
        signalManager?.RemoveListener<OnOfferingCollectedSignal>(UpdateProgress);

        //Language Listeners
        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= OnLanguageChange;

        //Timer Listeners
        UnsubscribeFromTimerEvents();

        if (BackButtonDispatcher.Instance)
        {
            BackButtonDispatcher.Instance.RemoveReceiver(this);
        }
    }
    #endregion

    #region Timer System Integration
    private void InitializeTimer()
    {
        if (isTimerInitialized) return;

        // Try to find EventTimer in the scene
        eventTimer = FindFirstObjectByType<EventTimer>();

        if (eventTimer == null)
        {
            Debug.LogWarning("EventTimer not found in scene for RathyatraPopUp");
            return;
        }

        isTimerInitialized = true;
        UpdateTimerDisplay();
    }

    private void SubscribeToTimerEvents()
    {
        if (eventTimer == null) return;

        eventTimer.OnTimeUpdated += OnTimerUpdated;
        eventTimer.OnGlobalEventStarted += OnGlobalEventStarted;
        eventTimer.OnGlobalEventEnded += OnGlobalEventEnded;
        eventTimer.OnUserTimerStarted += OnUserTimerStarted;
        eventTimer.OnUserTimerEnded += OnUserTimerEnded;
        eventTimer.OnEventExpired += OnEventExpired;
    }

    private void UnsubscribeFromTimerEvents()
    {
        if (eventTimer == null) return;

        eventTimer.OnTimeUpdated -= OnTimerUpdated;
        eventTimer.OnGlobalEventStarted -= OnGlobalEventStarted;
        eventTimer.OnGlobalEventEnded -= OnGlobalEventEnded;
        eventTimer.OnUserTimerStarted -= OnUserTimerStarted;
        eventTimer.OnUserTimerEnded -= OnUserTimerEnded;
        eventTimer.OnEventExpired -= OnEventExpired;
    }

    private void OnTimerUpdated(EventTimer timer, TimeSpan timeRemaining)
    {
        UpdateTimerDisplay();
    }

    private void OnGlobalEventStarted(EventTimer timer)
    {
        Debug.Log("Rathyatra global event started!");
        UpdateTimerDisplay();
    }

    private void OnGlobalEventEnded(EventTimer timer)
    {
        Debug.Log("Rathyatra global event ended!");
        UpdateTimerDisplay();

        // Update popup state if needed
        if (rathyatraManager != null)
        {
            currentPopUpState = rathyatraManager.CurrentRathyatraState;
            SetHeadingAndDescription();
            HandleEventEndedPopUp();
        }
    }

    private void OnUserTimerStarted(EventTimer timer)
    {
        Debug.Log("Rathyatra user participation started!");
        UpdateTimerDisplay();
    }

    private void OnUserTimerEnded(EventTimer timer)
    {
        Debug.Log("Rathyatra user participation ended!");
        UpdateTimerDisplay();

        if (gameObject.activeInHierarchy && currentPopUpState == RathyatraState.Introduction)
            CloseUI();
        //SetupUI();
    }

    private void OnEventExpired(EventTimer timer)
    {
        Debug.Log("Rathyatra event expired!");
        UpdateTimerDisplay();

        // Handle event expiration
        if (rathyatraManager != null)
        {
            currentPopUpState = RathyatraState.EventEnded;
            SetHeadingAndDescription();
            HandleEventEndedPopUp();
        }
    }

    private void UpdateTimerDisplay()
    {
        if (eventTimer == null || remainingTimeText == null) return;

        // Update timer text
        string timeText = showDetailedTime
            ? eventTimer.GetDetailedTimeRemaining()
            : eventTimer.GetFormattedTimeRemaining();

        LocalizationManager.Instance.Service.SetFont(remainingTimeText);

        remainingTimeText.text = eventTimer.IsEventExpired ? timeText : $"<font=English>{timeText}</font>";

        // Update timer color based on time remaining
        UpdateTimerColor();

        // Update timer fill image
        UpdateTimerFill();
    }

    private void UpdateTimerColor()
    {
        if (eventTimer == null || remainingTimeText == null) return;

        Color targetColor = normalTimerColor;

        if (eventTimer.IsEventExpired)
        {
            targetColor = criticalTimerColor;
        }
        else if (eventTimer.EffectiveTimeRemaining.TotalHours <= criticalThresholdHours)
        {
            targetColor = criticalTimerColor;
        }
        else if (eventTimer.EffectiveTimeRemaining.TotalHours <= warningThresholdHours)
        {
            targetColor = warningTimerColor;
        }

        remainingTimeText.color = targetColor;
    }

    private void UpdateTimerFill()
    {
        if (eventTimer == null || timerFillImage == null) return;

        float fillAmount = 0f;

        if (eventTimer.HasUserStarted && eventTimer.IsUserTimerActive)
        {
            // Show user timer progress (countdown)
            var userDuration = eventTimer.TimerConfig.UserParticipationDuration;
            if (userDuration.TotalSeconds > 0)
            {
                fillAmount = (float)(eventTimer.UserTimeRemaining.TotalSeconds / userDuration.TotalSeconds);
            }
        }
        else if (eventTimer.IsGlobalEventActive)
        {
            // Show global timer progress (countdown)
            var timerInfo = eventTimer.GetTimerInfo();
            var totalDuration = timerInfo.GlobalEndTime - timerInfo.GlobalStartTime;
            if (totalDuration.TotalSeconds > 0)
            {
                fillAmount = (float)(eventTimer.GlobalTimeRemaining.TotalSeconds / totalDuration.TotalSeconds);
            }
        }

        timerFillImage.fillAmount = Mathf.Clamp01(fillAmount);
    }

    // Method to manually start user participation from UI
    public void StartUserParticipation()
    {
        if (eventTimer != null && eventTimer.IsGlobalEventActive && !eventTimer.HasUserStarted)
        {
            eventTimer.StartUserParticipation();
            feedbackManager.PlayAudioClipOneShot("Rath Announcement");
        }
        else
        {
            Debug.LogWarning("Cannot start user participation - conditions not met");
        }
    }

    // Method to check if user can start participation
    public bool CanStartParticipation()
    {
        return eventTimer != null &&
               eventTimer.IsGlobalEventActive &&
               !eventTimer.HasUserStarted &&
               !eventTimer.IsEventExpired;
    }
    #endregion

    private void Initialize()
    {
        signalManager ??= ServiceLocator.GetService<ISignalManager>();
        localizationService ??= LocalizationManager.Instance.Service;

        rathyatraConfig ??= Resources.Load<RathyatraConfig>("RathyatraConfig");
        rathyatraManager ??= ServiceLocator.GetService<RathyatraManager>();

        // Initialize timer system
        InitializeTimer();
    }

    public void SetupUI()
    {
        ResetUI();

        Initialize();

        currentPopUpState = rathyatraManager.CurrentRathyatraState;

        SetHeadingAndDescription();

        HandleIntroductionPopUp();

        HandleEventEndedPopUp();

        UpdateProgress();

        var signalManager = ServiceLocator.GetService<ISignalManager>();
        signalManager.SendSignal<HideHandTap>(null);

        gameObject.SetActive(true);
    }

    private void HandleIntroductionPopUp()
    {
        bool isAnIntroductionPopUp = (currentPopUpState == RathyatraState.Introduction);

        if (!isAnIntroductionPopUp)
            return;

        progressSliderObject.SetActive(isAnIntroductionPopUp);
    }

    private void HandleEventEndedPopUp()
    {
        bool isAnEventEndPopUp = (currentPopUpState == RathyatraState.EventEnded);

        if (!isAnEventEndPopUp)
            return;

        rewardsParentObject.SetActive(isAnEventEndPopUp);

        var offeringCollected = SaveSystemHelper.Currency.Data.GetOffering();
        int reward = rathyatraConfig.ReturnRewardValue((int)offeringCollected);

        string amount = NumberFormatter.Format(reward, NumberFormatMode.Indian);
        rewardText.text = $"{amount}";

        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.RathEndFTUEPopup, AnalyticsProviders.Firebase);
    }

    private void UpdateProgress(OnOfferingCollectedSignal signal = null)
    {
        if (rathyatraManager.CurrentRathyatraState == RathyatraState.Introduction)
        {
            var offeringCollected = EconomyManager.Instance.GetOfferingAmount();
            var maxOffering = rathyatraConfig.EventTargetValue;

            currentProgressText.text = $"{offeringCollected}/{maxOffering}";
            currentProgressSlider.value = maxOffering > 0 ? Mathf.Clamp01((float)offeringCollected / maxOffering) : 0f;
        }
    }

    private void SetHeadingAndDescription()
    {
        //Set Heading
        //var heading = localizationService.Get("RathyatraTitle", headingText);

        //if(headingText != null)
        //    headingText.text = heading;

        //Set Description
        var descriptionKey = GetLocaKeyBasedOnEventState();
        var description = localizationService.Get(descriptionKey, descriptionText);

        if (descriptionText != null)
            descriptionText.text = description;
    }

    private string GetLocaKeyBasedOnEventState()
    {
        return currentPopUpState switch
        {
            RathyatraState.Introduction => "Rath_Announcement_Desc",
            RathyatraState.ActiveEvent => "Rath_CongratulationsText",
            RathyatraState.EventEnded => "Rath_EventEndedText",
            _ => "RathyatraEventDescription"
        };
    }

    #region UI Closure
    /// <summary>
    /// Close the UI.
    /// </summary>
    private void CloseUI()
    {
        gameObject.SetActive(false);
        FTUEManager.SignalBus?.Invoke("CloseRathYatraPopup");

        if (currentPopUpState == RathyatraState.ActiveEvent)
            PlayFtueAsync();

        if(currentPopUpState == RathyatraState.EventEnded)
        {
            var rathyatraSaveData = SaveSystemHelper.Rathyatra.Data;
            rathyatraSaveData.isEventEndPopUpShown = true;

            var signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager.SendSignal(new ShowTrailEvent
            {
                callback = () =>
                {
                    rathyatraManager.RewardPlayer();
                }
            });
        }
    }

    private async Task PlayFtueAsync()
    {
        var _ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
        await _ftueManager.StartSequenceAsync("sequence24");
        await _ftueManager.StartSequenceAsync("sequence25");
    }

    public void OnBackKeyPressed()
    {
        CloseUI();
    }
    #endregion

    private void ResetUI()
    {
        progressSliderObject.SetActive(false);
        rewardsParentObject.SetActive(false);
    }
}