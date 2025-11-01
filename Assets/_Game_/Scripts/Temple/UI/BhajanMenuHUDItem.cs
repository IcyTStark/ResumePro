using System;
using Nukebox.Games.Ads;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Mission.Manager;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

public class BhajanMenuHUDItem : UpgradeMenuHUDItemBase
{
    [SerializeField] protected bool isActive => (bool)(templeBoosterManager?.IsBhajanActive());
    [SerializeField] protected bool isCoolDownActive => (bool)templeBoosterManager?.IsBhajanCoolDownActive();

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
            var bhajanConfig = templeBoosterManager.BhajanConfigSO;
            var boosterDescription = LocalizationManager.Instance.Service.Get("Bhajan_desc", boosterAdWatchDescription);
            boosterDescription = SafeFormatter.TryFormat(boosterDescription, $@"<font=""English"">{bhajanConfig.DevoteeSpawnIntervalReductionPercentage}%</font>", TimeConverter.ConvertSecondsToMinutes(bhajanConfig.ActiveTimerInSeconds));
            boosterAdWatchDescription.text = boosterDescription;
        }

        // Update ad unavailable text if needed
        if (coolDownTimeText.gameObject.activeInHierarchy && !AdsManager.Instance.IsAdReady(AdsPlacement.Bhajan))
        {
            var localizedString = LocalizationManager.Instance.Service.Get("Ad_unavailable", coolDownTimeText);
            coolDownTimeText.text = localizedString;
        }

        // Update progress description if active
        if (isActive)
        {
            var bhajanConfig = templeBoosterManager.BhajanConfigSO;
            var progressText = LocalizationManager.Instance.Service.Get("Bhajan_inprogress", progressDescriptionText);
            progressText = SafeFormatter.TryFormat(progressText, $@"<font=""English"">x{bhajanConfig.DevoteeSpawnIntervalReductionPercentage}</font>");
            progressDescriptionText.text = progressText;
        }
    }

    public override void Initialize(OnBoosterStateChanged signal = null)
    {
        base.Initialize();
        bool isInactive = !isActive && !isCoolDownActive;

        var bhajanConfig = templeBoosterManager.BhajanConfigSO;

        bool isBoosterUnlocked = playerDivinityLevel >= bhajanConfig.UnlockLevel;
        disableObject.SetActive(!isBoosterUnlocked);

        if (!isBoosterUnlocked)
            disableBoosterUnlockText.text = bhajanConfig.UnlockLevel.ToString();

        watchAdButton.gameObject.SetActive(isInactive);
        boosterAdWatchDescription.gameObject.SetActive(isInactive);

        if (isInactive)
        {
            var boosterDescription = LocalizationManager.Instance.Service.Get("Bhajan_desc", boosterAdWatchDescription);
            boosterDescription = SafeFormatter.TryFormat(boosterDescription, $@"<font=""English"">{bhajanConfig.DevoteeSpawnIntervalReductionPercentage}%</font>", TimeConverter.ConvertSecondsToMinutes(bhajanConfig.ActiveTimerInSeconds));
            boosterAdWatchDescription.text = boosterDescription;
        }

        progressSlider.transform.parent.gameObject.SetActive(isActive);
        coolDownButton.SetActive(isCoolDownActive);
        UpdateAdUI();
    }

    private void UpdateAdUI()
    {
        if (!AdsManager.Instance.IsAdReady(AdsPlacement.Bhajan))
        {
            AdsManager.Instance.LoadAd(AdsPlacement.Bhajan);

            coolDownButton.SetActive(true);
            coolDownDescription.SetActive(false);

            var localizedString = LocalizationManager.Instance.Service.Get("Ad_unavailable",coolDownTimeText);
            coolDownTimeText.text = localizedString;

            var signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager.SendSignal<HideHandTap>(null);
            return;
        }
    }

    protected override void SetActionOnButtonClick()
    {
        CustomDebug.Log(GetType().Name, "Bhajan Button Clicked");

        UpdateAdUI();

        signalManager.SendSignal<HideHandTap>(null);
        AdsManager.Instance.ShowAd(AdsPlacement.Bhajan, (success, result) =>
        {
            if (success)
            {
                AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.AdWatch, AnalyticsProviders.Firebase,
    new AnalyticsParameter(AnalyticsParameterNames.Placement, AdsPlacement.Bhajan));
                templeBoosterManager.ActivateBhajan();

                try
                {
                    SaveSystemHelper.Analytics.ModifyData(d => d.totalBhajanPerformed++);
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
        remainingTime = templeBoosterManager.GetBhajanRemainingTime();
        totalTime = templeBoosterManager.GetBhajanTotalTime();

        var bhajanConfig = templeBoosterManager.BhajanConfigSO;
        var progressText = LocalizationManager.Instance.Service.Get("Bhajan_inprogress", progressDescriptionText);
        progressText = SafeFormatter.TryFormat(progressText, $@"<font=""English"">x{bhajanConfig.DevoteeSpawnIntervalReductionPercentage}</font>");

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
        remainingTime = templeBoosterManager.GetBhajanCooldownRemainingTime();
        totalTime = templeBoosterManager.GetBhajanCooldownTotalTime();

        int minutes = Mathf.FloorToInt(remainingTime / 60);
        int seconds = Mathf.FloorToInt(remainingTime % 60);
        coolDownTimeText.text = $"{minutes:00}:{seconds:00}";
    }
}