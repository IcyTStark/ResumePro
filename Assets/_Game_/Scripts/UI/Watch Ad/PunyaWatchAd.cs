using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using UnityEngine.UI;
using TMPro;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;
using Utils.Signals;
using Utils.ServiceLocator;
using Nukebox.Games.CurrencyManager.Utilities;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.Ads.Core.Model.ScriptableObjects;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Ads;
using System;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games;
using Nukebox.Games.Ads.Core.Tracking;
using Nukebox.Games.Mission.Manager;

public enum OpenType
{
    SAADHU = 0,
    PUBLIC_BOARD = 1
}

public class PunyaWatchAd : MonoBehaviour
{
    [Header("Text References: ")]
    [SerializeField] private TextMeshProUGUI headingText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private TextMeshProUGUI punyaRewardText;

    [Header("Image References: ")]
    [SerializeField] private Image popUpImage;

    [Header("Button References: ")]
    [SerializeField] private Button watchAdButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private WatchAdPopUpContent currentWatchAdContent;

    [SerializeField] private Button disabledAdWatchButton;
    [SerializeField] private GameObject toolTip;
    [SerializeField] private EconomyConfig economyConfig;

    private bool isFromPublicBoard = false;

    private int reward;
    private Coroutine tooltipCoroutine;

    public void Start()
    {
        AssignButtonClick();
    }

    private void OnEnable()
    {
        // Subscribe to language change event
        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += OnLanguageChange;
       // AdAvailabilityTracker.OnAdAvailabilityChangedStatic += DoOnAdAvailabilityChanged;
    }

    //private void DoOnAdAvailabilityChanged(AdAvailabilityChangedSignal signal)
    //{
    //    if (signal.placementId != AdsPlacement.HomeScreen)
    //        return;
    //    UpdateCta(signal.isAvailable);
    //}

    public void OpenAndInitialize(OpenType type, WatchAdPopUpContent watchAdPopUpContent)
    {
        currentWatchAdContent = watchAdPopUpContent;

        isFromPublicBoard = IsFromPublicBoard(type);

        SetupUI();

        SetRewardText(type);

        gameObject.SetActive(true);

        UpdateAdUI();
        var signalManager = ServiceLocator.GetService<ISignalManager>();
        signalManager.SendSignal<HideHandTap>(null);
    }

    private void UpdateAdUI()
    {
        bool isAdReady = AdsManager.Instance.IsAdReady(AdsPlacement.HomeScreen);
        UpdateCta(isAdReady);
        if (!isAdReady)
        {
            AdsManager.Instance.LoadAd(AdsPlacement.HomeScreen);
        }
    }

    private void UpdateCta(bool isAdReady)
    {
        disabledAdWatchButton.gameObject.SetActive(!isAdReady);
    }

    private void SetupUI()
    {
        //Heading
        var heading = LocalizationManager.Instance.Service.Get(currentWatchAdContent.HeadingLoca, headingText);

        if (string.IsNullOrEmpty(heading))
        {
            heading = currentWatchAdContent.Heading;
        }

        headingText.text = heading;

        //Description
        var description = LocalizationManager.Instance.Service.Get(currentWatchAdContent.DescriptionLoca, descriptionText);

        if (string.IsNullOrEmpty(description))
        {
            description = currentWatchAdContent.Description;
        }

        descriptionText.text = description;

        popUpImage.gameObject.SetActive(true);

        popUpImage.sprite = currentWatchAdContent.Image;

        timerText.transform.parent.gameObject.SetActive(false);

        if (timerText.gameObject.activeInHierarchy)
        {
            timerText.text = FormatTime(currentWatchAdContent.TimeInSeconds);
        }
    }

    private void SetRewardText(OpenType type)
    {
        reward = isFromPublicBoard ? economyConfig.ReturnPublicBoardAdReward() : economyConfig.ReturnSaadhuAdReward();
        var currencyCollection = new MantissaExponent(reward, 0);
        punyaRewardText.text = NumberFormatter.Format(currencyCollection, NumberFormatMode.Indian);
    }

    private string FormatTime(float totalSeconds)
    {
        int minutes = Mathf.FloorToInt(totalSeconds / 60);
        int seconds = Mathf.FloorToInt(totalSeconds % 60);

        if (minutes > 0 && seconds > 0)
        {
            return $"{minutes} min {seconds} sec";
        }
        else if (minutes > 0)
        {
            return $"{minutes} min";
        }
        else
        {
            return $"{seconds} sec";
        }
    }

    private bool IsFromPublicBoard(OpenType type) => type == OpenType.PUBLIC_BOARD;

    private void AssignButtonClick()
    {
        watchAdButton.onClick.AddListener(OnButtonClick);
        disabledAdWatchButton.onClick.AddListener(OnClickDisabledAdButton);
        closeButton.onClick.AddListener(CloseUI);
    }

    private void CloseUI()
    {
        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager.PlayUIButtonSound(isCloseButton: true);

        this.gameObject.SetActive(false);
    }

    private void OnButtonClick()
    {
        AdsManager.Instance.ShowAd(AdsPlacement.HomeScreen, (success, result) =>
        {
            if (success)
            {
                OnSuccess();
            }
        });
    }

    private void OnClickDisabledAdButton()
    {
        if (tooltipCoroutine == null)
        {
            tooltipCoroutine = StartCoroutine(ToggleTooltipRoutine(1.25f));
        }
    }

    private IEnumerator ToggleTooltipRoutine(float interval)
    {
        toolTip.SetActive(true);
        yield return YieldInstructionPool.WaitForSecondsPooled(interval);
        toolTip.SetActive(false);
        tooltipCoroutine = null;
    }

    private void OnSuccess()
    {
        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager.PlayAudioClip(isFromPublicBoard ? "Punya" : "Sadhu Reward SFX");

        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.AdWatch, AnalyticsProviders.Firebase,
            new AnalyticsParameter(AnalyticsParameterNames.Placement, isFromPublicBoard? AdsPlacement.PublicBoard: AdsPlacement.Sadhu),
            new AnalyticsParameter(AnalyticsParameterNames.RewardGained, reward));

        var signalManager = ServiceLocator.GetService<ISignalManager>();

        signalManager.SendSignal(new ShowTrailEvent
        {
            callback = () =>
            {
                EconomyManager.Instance.AddCurrency(CurrencyType.punya, reward);
            }
        });


        if (!isFromPublicBoard)
        {
            signalManager.SendSignal(new SaadhuAdWatchClaimed());
        }
        else
        {
            signalManager.SendSignal(new OnPublicBoardAdClaimed());
        }

        CloseUI();
    }

    private void OnDisable()
    {
        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= OnLanguageChange;
        //AdAvailabilityTracker.OnAdAvailabilityChangedStatic -= DoOnAdAvailabilityChanged;

        popUpImage.gameObject.SetActive(false);
    }

    private void OnLanguageChange()
    {
        // Update heading text
        var heading = LocalizationManager.Instance.Service.Get(currentWatchAdContent.HeadingLoca, headingText);
        if (string.IsNullOrEmpty(heading))
        {
            heading = currentWatchAdContent.Heading;
        }
        headingText.text = heading;

        var description = LocalizationManager.Instance.Service.Get(currentWatchAdContent.DescriptionLoca, descriptionText);
        if (string.IsNullOrEmpty(description))
        {
            description = currentWatchAdContent.Description;
        }
        descriptionText.text = description;

        if (timerText.transform.parent.gameObject.activeInHierarchy)
        {
            timerText.text = FormatTime(currentWatchAdContent.TimeInSeconds);
        }
    }

    private void OnDestroy()
    {
        disabledAdWatchButton.onClick.RemoveListener(OnClickDisabledAdButton);
    }

    private void OnFailure()
    {

    }
}

