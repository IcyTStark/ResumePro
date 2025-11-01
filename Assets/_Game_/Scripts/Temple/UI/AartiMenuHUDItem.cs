using System;
using UnityEngine;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.Ads;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Mission.Manager;
using Utils.ServiceLocator;
using Utils.Signals;
using Nukebox.Games.GameSaveSystem.Data;

public class AartiMenuHUDItem : UpgradeMenuHUDItemBase
{
    [SerializeField] protected bool isActive => (bool)(templeBoosterManager?.IsAartiActive());
    [SerializeField] protected bool isCoolDownActive => (bool)templeBoosterManager?.IsAartiCoolDownActive();

    private void OnEnable()
    {
        signalManager.AddListener<OnBoosterStateChanged>(Initialize);
        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += OnLanguageChange;
    }

    private void OnDisable()
    {
        coolDownButton.SetActive(true);
        coolDownDescription.SetActive(true);

        signalManager.RemoveListener<OnBoosterStateChanged>(Initialize);
        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= OnLanguageChange;
    }

    private void OnLanguageChange()
    {
        if (!isActive && !isCoolDownActive)
        {
            var aartiConfig = templeBoosterManager.AartiConfigSO;
            var boosterDescription = LocalizationManager.Instance.Service.Get("Aarti_desc", boosterAdWatchDescription);
            boosterDescription = SafeFormatter.TryFormat(boosterDescription, $@"<font=""English"">x{aartiConfig.PunyaMultiplier}</font>", TimeConverter.ConvertSecondsToMinutes(aartiConfig.ActiveTimerInSeconds));
            boosterAdWatchDescription.text = boosterDescription;
        }

        // Update ad unavailable text if needed
        if (coolDownTimeText.gameObject.activeInHierarchy && !AdsManager.Instance.IsAdReady(AdsPlacement.Aarati))
        {
            var localizedString = LocalizationManager.Instance.Service.Get("Ad_unavailable", coolDownTimeText);
            coolDownTimeText.text = localizedString;
        }

        // Update progress description if active
        if (isActive)
        {
            var progressText = LocalizationManager.Instance.Service.Get("Aarti_inprogress", progressDescriptionText);
            progressText = SafeFormatter.TryFormat(progressText, $@"<font=""English"">x{templeBoosterManager.AartiConfigSO.PunyaMultiplier}</font>");
            progressDescriptionText.text = progressText;
        }
    }

    public override void Initialize(OnBoosterStateChanged signal = null)
    {
        base.Initialize();

        var aartiConfig = templeBoosterManager.AartiConfigSO;

        bool isBoosterUnlocked = playerDivinityLevel >= aartiConfig.UnlockLevel;
        disableObject.SetActive(!isBoosterUnlocked);

        if (!isBoosterUnlocked)
            disableBoosterUnlockText.text = aartiConfig.UnlockLevel.ToString();

        bool isInactive = !isActive && !isCoolDownActive;

        watchAdButton.gameObject.SetActive(isInactive);
        boosterAdWatchDescription.gameObject.SetActive(isInactive);

        if (isInactive)
        {
            var boosterDescription = LocalizationManager.Instance.Service.Get("Aarti_desc", boosterAdWatchDescription);
            boosterDescription = SafeFormatter.TryFormat(boosterDescription, $@"<font=""English"">x{aartiConfig.PunyaMultiplier}</font>", TimeConverter.ConvertSecondsToMinutes(aartiConfig.ActiveTimerInSeconds));
            boosterAdWatchDescription.text = boosterDescription;
        }

        progressSlider.transform.parent.gameObject.SetActive(isActive);
        coolDownButton.SetActive(isCoolDownActive);

        UpdateAdUI();
    }

    private void UpdateAdUI()
    {
        if (!AdsManager.Instance.IsAdReady(AdsPlacement.Aarati))
        {
            AdsManager.Instance.LoadAd(AdsPlacement.Aarati);
            coolDownButton.SetActive(true);
            coolDownDescription.SetActive(false);
            var localizedString = LocalizationManager.Instance.Service.Get("Ad_unavailable", coolDownTimeText);
            coolDownTimeText.text = localizedString;

            var signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager.SendSignal<HideHandTap>(null);

            return;
        }
    }

    protected override void SetActionOnButtonClick()
    {
        CustomDebug.Log(GetType().Name, "Aarti Button Clicked");

        UpdateAdUI();
        signalManager.SendSignal<HideHandTap>(null);
        AdsManager.Instance.ShowAd(AdsPlacement.Aarati, (success, result) =>
        {
            if (success)
            {
                AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.AdWatch, AnalyticsProviders.Firebase,
                    new AnalyticsParameter(AnalyticsParameterNames.Placement, AdsPlacement.Aarati));
                templeBoosterManager.ActivateAarti();
                try
                {
                    //SaveManager.Instance.SaveData.analyticsData.totalAartiPerformed++;
                    //SaveManager.Instance.SaveAsync();

                    SaveSystemHelper.Analytics.ModifyData(d => d.totalAartiPerformed++);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        });
    }

    protected override void UpdateUIBasedOnState()
    {
        if (isActive)
        {
            UpdateProgressTimerAndSlider();
        }
        else if (isCoolDownActive)
        {
            UpdateCoolDownTimer();
        }
    }

    protected override void UpdateProgressTimerAndSlider()
    {
        remainingTime = templeBoosterManager.GetAartiRemainingTime();
        totalTime = templeBoosterManager.GetAartiTotalTime();

        var progressText = LocalizationManager.Instance.Service.Get("Aarti_inprogress", progressDescriptionText);
        progressText = SafeFormatter.TryFormat(progressText, $@"<font=""English"">x{templeBoosterManager.AartiConfigSO.PunyaMultiplier}</font>");

        progressDescriptionText.text = progressText;

        int minutes = Mathf.FloorToInt(remainingTime / 60);
        int seconds = Mathf.FloorToInt(remainingTime % 60);
        progressTimeText.text = $"{minutes:00}:{seconds:00}";

        float percentage = remainingTime / totalTime;
        progressSlider.value = percentage;

        if (remainingTime <= 0)
        {
            progressSlider.value = 0;
        }
    }

    protected override void UpdateCoolDownTimer()
    {
        remainingTime = templeBoosterManager.GetAartiCooldownRemainingTime();
        totalTime = templeBoosterManager.GetAartiCooldownTotalTime();

        int minutes = Mathf.FloorToInt(remainingTime / 60);
        int seconds = Mathf.FloorToInt(remainingTime % 60);
        coolDownTimeText.text = $"{minutes:00}:{seconds:00}";
    }
}