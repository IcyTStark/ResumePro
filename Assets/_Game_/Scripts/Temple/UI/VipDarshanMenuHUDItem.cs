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

public class VipDarshanMenuHUDItem : UpgradeMenuHUDItemBase
{
    [SerializeField] protected bool isActive => (bool)(templeBoosterManager?.IsVipDarshanActive());
    [SerializeField] protected bool isCoolDownActive => (bool)templeBoosterManager?.IsVipDarshanCoolDownActive();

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
        // Update booster description text if it's visible
        if (!isActive && !isCoolDownActive)
        {
            var vipDarshanConfig = templeBoosterManager.VipDarshanConfigSO;
            var boosterDescription = LocalizationManager.Instance.Service.Get("VIP_des", boosterAdWatchDescription);
            boosterDescription = SafeFormatter.TryFormat(boosterDescription, $@"<font=""English"">{vipDarshanConfig.PrayerTimeReductionPercentage}%</font>", TimeConverter.ConvertSecondsToMinutes(vipDarshanConfig.ActiveTimerInSeconds));
            boosterAdWatchDescription.text = boosterDescription;
        }

        // Update ad unavailable text if needed
        if (coolDownTimeText.gameObject.activeInHierarchy && !AdsManager.Instance.IsAdReady(AdsPlacement.VIP))
        {
            var localizedString = LocalizationManager.Instance.Service.Get("Ad_unavailable", coolDownTimeText);
            coolDownTimeText.text = localizedString;
        }

        // Update progress description if active
        if (isActive)
        {
            var vipDarshanConfig = templeBoosterManager.VipDarshanConfigSO;
            var progressText = LocalizationManager.Instance.Service.Get("Darshan_inprogress", progressDescriptionText);
            progressText = SafeFormatter.TryFormat(progressText, $@"<font=""English"">x{vipDarshanConfig.PrayerTimeReductionPercentage}</font>");
            progressDescriptionText.text = progressText;
        }
    }

    public override void Initialize(OnBoosterStateChanged signal = null)
    {
        base.Initialize();
        bool isInactive = !isActive && !isCoolDownActive;

        var vipDarshanConfig = templeBoosterManager.VipDarshanConfigSO;

        bool isBoosterUnlocked = playerDivinityLevel >= vipDarshanConfig.UnlockLevel;
        disableObject.SetActive(!isBoosterUnlocked);

        if (!isBoosterUnlocked)
            disableBoosterUnlockText.text = vipDarshanConfig.UnlockLevel.ToString();

        watchAdButton.gameObject.SetActive(isInactive);
        boosterAdWatchDescription.gameObject.SetActive(isInactive);

        if (isInactive)
        {
            var boosterDescription = LocalizationManager.Instance.Service.Get("VIP_des", boosterAdWatchDescription);
            boosterDescription = SafeFormatter.TryFormat(boosterDescription, $@"<font=""English"">{vipDarshanConfig.PrayerTimeReductionPercentage}%</font>", TimeConverter.ConvertSecondsToMinutes(vipDarshanConfig.ActiveTimerInSeconds));
            boosterAdWatchDescription.text = boosterDescription;
        }

        progressSlider.transform.parent.gameObject.SetActive(isActive);
        coolDownButton.SetActive(isCoolDownActive);

        UpdateAdUI();
    }

    private void UpdateAdUI()
    {
        if (!AdsManager.Instance.IsAdReady(AdsPlacement.VIP))
        {
            AdsManager.Instance.LoadAd(AdsPlacement.VIP);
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
        CustomDebug.Log(GetType().Name, "Vip Darshan Button Clicked");

        UpdateAdUI();
        signalManager.SendSignal<HideHandTap>(null);
        AdsManager.Instance.ShowAd(AdsPlacement.VIP, (success, result) =>
        {
            if (success)
            {
                AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.AdWatch, AnalyticsProviders.Firebase,
new AnalyticsParameter(AnalyticsParameterNames.Placement, AdsPlacement.VIP));
                templeBoosterManager.ActivateVIPDarshan();

                try
                {
                    SaveSystemHelper.Analytics.ModifyData(d => d.totalVIPDarshan++);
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
        remainingTime = templeBoosterManager.GetVIPDarshanRemainingTime();
        totalTime = templeBoosterManager.GetVIPDarshanTotalTime();

        var vipDarshanConfig = templeBoosterManager.VipDarshanConfigSO;
        var progressText = LocalizationManager.Instance.Service.Get("Darshan_inprogress", progressDescriptionText);
        progressText = SafeFormatter.TryFormat(progressText, $@"<font=""English"">x{vipDarshanConfig.PrayerTimeReductionPercentage}</font>");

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
        remainingTime = templeBoosterManager.GetVIPDarshanCooldownRemainingTime();
        totalTime = templeBoosterManager.GetVIPDarshanCooldownTotalTime();

        int minutes = Mathf.FloorToInt(remainingTime / 60);
        int seconds = Mathf.FloorToInt(remainingTime % 60);
        coolDownTimeText.text = $"{minutes:00}:{seconds:00}";
    }
}