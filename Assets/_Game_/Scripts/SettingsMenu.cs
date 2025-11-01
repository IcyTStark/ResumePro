using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Utils.Signals;
using Utils.ServiceLocator;

using TMPro;

using UnityEngine.UI;
using System;
using Nukebox.Games.Localization.Core;
using Nukebox.Games.Localization.Mono;
using DG.Tweening.Core.Easing;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.UI;
using Nukebox.Games.Mission.Manager;
using Nukebox.Games.GameSaveSystem.Data;

public class SettingsMenu : MonoBehaviour, IAndroidBackButtonReceiver
{
    [Header("Music Dependencies: ")]
    [SerializeField] private Button musicButtonOn;
    [SerializeField] private Button musicButtonOff;

    [Header("SFX Dependencies: ")]
    [SerializeField] private Button sfxButtonOn;
    [SerializeField] private Button sfxButtonOff;

    [Header("Vibration Dependencies: ")]
    [SerializeField] private Button hapticsButtonOn;
    [SerializeField] private Button hapticsButtonOff;

    [Header("Localization Dependecies: ")]
    [SerializeField] private TMP_Dropdown locaDropDown;

    [Header("Close Button: ")]
    [SerializeField] private Button closeButton;

    FeedbackManager feedbackManager;

    public const string PopupName = "settings";

    private void Awake()
    {
        BackButtonDispatcher.Instance.AddReceiver(this);
    }

    public void InitializeAndOpen()
    {
        feedbackManager = ServiceLocator.GetService<FeedbackManager>();

        InitializeButtons();

        SetupUI();

        gameObject.SetActive(true);
    }

    private void OnEnable()
    {
        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.UIPopup, AnalyticsProviders.Firebase,
                new AnalyticsParameter(AnalyticsParameterNames.Popup, PopupName));
        var signalManager = ServiceLocator.GetService<ISignalManager>();
        signalManager.SendSignal<HideHandTap>(null);
    }

    private void SetupUI()
    {
        HandleMusic(feedbackManager.IsMusicOn());
        HandleSFX(feedbackManager.IsSFXOn());
        HandleHaptics(feedbackManager.IsHapticsOn());
        ReadAndUpdatePrefernceState();
    }

    private void ReadAndUpdatePrefernceState()
    {
        SetLocalizationValue();
    }

    private void SetLocalizationValue()
    {
        var savedLoca = SaveSystemHelper.Preferences.Data.savedLanguage;
        locaDropDown.value = (int)savedLoca - 1;
    }

    private void InitializeButtons()
    {
        //SFX
        sfxButtonOn.onClick.AddListener(ToggleSFX);
        sfxButtonOff.onClick.AddListener(ToggleSFX);

        //Music
        musicButtonOn.onClick.AddListener(ToggleMusic);
        musicButtonOff.onClick.AddListener(ToggleMusic);

        //Haptics
        hapticsButtonOn.onClick.AddListener(ToggleHaptics);
        hapticsButtonOff.onClick.AddListener(ToggleHaptics);

        //Localization
        locaDropDown.onValueChanged.AddListener(ChangeLocalization);

        closeButton.onClick.AddListener(CloseUI);
    }

    private void ChangeLocalization(int locaValue)
    {
        var language = (Language)(locaValue + 1);
        Debug.Log($"[LocaSettings] Setting Language to : {language}");
        LocalizationManager.Instance.LanguageProvider.SetLanguage(language);
    }

    private void HandleMusic(bool activeState)
    {
        musicButtonOn.gameObject.SetActive(activeState);
        musicButtonOff.gameObject.SetActive(!activeState);
    }

    private void HandleSFX(bool activeState)
    {
        sfxButtonOn.gameObject.SetActive(activeState);
        sfxButtonOff.gameObject.SetActive(!activeState);
    }

    private void HandleHaptics(bool activeState)
    {
        hapticsButtonOn.gameObject.SetActive(activeState);
        hapticsButtonOff.gameObject.SetActive(!activeState);
    }

    private void ToggleMusic()
    {
        feedbackManager.ToggleMusic(); 
        feedbackManager.ToggleAarthi();
        HandleMusic(feedbackManager.IsMusicOn());

    }

    private void ToggleSFX()
    {
        feedbackManager.ToggleSFX();

        HandleSFX(feedbackManager.IsSFXOn());
    }

    private void ToggleHaptics()
    {
        feedbackManager.ToggleHaptics();

        HandleHaptics(feedbackManager.IsHapticsOn());
    }

    private void OnDisable()
    {
        //SFX
        sfxButtonOn.onClick.RemoveListener(ToggleSFX);
        sfxButtonOff.onClick.RemoveListener(ToggleSFX);

        //Music
        musicButtonOn.onClick.RemoveListener(ToggleMusic);
        musicButtonOff.onClick.RemoveListener(ToggleMusic);

        //Haptics
        hapticsButtonOn.onClick.RemoveListener(ToggleHaptics);
        hapticsButtonOff.onClick.RemoveListener(ToggleHaptics);

        //Localization
        locaDropDown.onValueChanged.RemoveListener(ChangeLocalization);

        closeButton.onClick.RemoveListener(CloseUI);
    }

    private void CloseUI()
    {
        this.gameObject.SetActive(false);
    }

    public void OnBackKeyPressed()
    {
        CloseUI();
    }

    private void OnDestroy()
    {
        BackButtonDispatcher.Instance?.RemoveReceiver(this);
    }
}