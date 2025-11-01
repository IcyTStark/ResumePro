using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using nukebox.games.RateUs;
using Nukebox.Input;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.UI;
using Nukebox.Games.Mission.Manager;
using Utils.Signals;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Localization.Core;

public class GameCompletionManager : MonoBehaviour, IAndroidBackButtonReceiver
{
    [Header("Cached References: ")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button discordButton;
    [SerializeField] private Button facebookButton;
    [SerializeField] private Button reviewButton;

    [Header("Links: ")]
    [SerializeField] private string discordJoinLink;
    [SerializeField] private string facebookJoinLink;
    [SerializeField] private string playstoreLink;

#if UNITY_ANDROID
    private InAppReviewManager reviewManager;
#endif

    [Header("ClipToPlay: ")]
    [SerializeField] private AudioClip narrationAudio;
    [SerializeField] private AudioClip narrationHindiAudio;

    private const string gameCompleteClipName = "Game Complete";

    public const string PopupName = "GameComplete";
    public const string RateUsPopupName = "RateUs";

    public void InitializeAndOpen()
    {
        gameObject.SetActive(true);
        FeedbackManager.Instance.PlayAudioClip(gameCompleteClipName);
        PlayGameCompleteVoiceOvers();
    }

    public void PlayGameCompleteVoiceOvers()
    {
        var currentLang = LocalizationManager.Instance.LanguageProvider.CurrentLanguage;
        AudioClip clipToPlay = currentLang == Language.English ?
            narrationAudio : narrationHindiAudio;

        FeedbackManager.Instance.PlayVoiceover(clipToPlay, this.gameObject);
    }

    private void Awake()
    {
        BackButtonDispatcher.Instance.AddReceiver(this);
        HandleButtonListeners();
    }

    private void OnEnable()
    {
#if UNITY_EDITOR
        PlayGameCompleteVoiceOvers();
#endif

#if UNITY_ANDROID
        reviewManager ??= ServiceLocator.GetService<InAppReviewManager>();
#endif
        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.UIPopup, AnalyticsProviders.Firebase,
                new AnalyticsParameter(AnalyticsParameterNames.Popup, PopupName));

        var signalManager = ServiceLocator.GetService<ISignalManager>();
        signalManager.SendSignal<HideHandTap>(null);
    }

    private void HandleButtonListeners()
    {
        continueButton?.onClick.AddListener(() =>
        {
            CloseUI();
        });

        discordButton?.onClick.AddListener(() =>
        {
            RedirectToDiscord();
        });
        
        facebookButton?.onClick.AddListener(() =>
        {
            RedirectToFacebook();
        });

        reviewButton?.onClick.AddListener(() =>
        {
            ShowInAppReview();
        });
    }

    private void RedirectToDiscord()
    {
        Application.OpenURL(discordJoinLink);
    }

    private void RedirectToFacebook()
    {
        Application.OpenURL(facebookJoinLink);
    }

    [NaughtyAttributes.Button]
    private void ShowInAppReview()
    {
        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.UIPopup, AnalyticsProviders.Firebase,
                new AnalyticsParameter(AnalyticsParameterNames.Popup, PopupName));
        RedirectToPlayStore();
        CloseUI();
    }

    private void RedirectToPlayStore()
    {
#if UNITY_IOS
        playstoreLink = "https://apps.apple.com/us/app/sanatan-mahadev-mandir-builder/id6751705924";
#else
        playstoreLink ??= "https://play.google.com/store/apps/details?id=com.nukebox.mandir";
#endif
        Application.OpenURL(playstoreLink);
    }

    private void OnDestroy()
    {
        if (BackButtonDispatcher.Instance)
        {
            BackButtonDispatcher.Instance.RemoveReceiver(this);
        }

        continueButton?.onClick.RemoveListener(() =>
        {
            CloseUI();
        });

        discordButton?.onClick.RemoveListener(() =>
        {
            RedirectToDiscord();
        });

        facebookButton?.onClick.RemoveListener(() =>
        {
            RedirectToFacebook();
        });

        reviewButton?.onClick.RemoveListener(() =>
        {
            ShowInAppReview();
        });
    }

    private void CloseUI()
    {
        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager.PlayUIButtonSound(isCloseButton: true);
        GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(block: false);
        gameObject.SetActive(false);
    }

    public void OnBackKeyPressed()
    {
        CloseUI();
    }
}