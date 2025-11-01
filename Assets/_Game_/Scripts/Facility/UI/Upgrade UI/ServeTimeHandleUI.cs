using DG.Tweening;
using Utils.ServiceLocator;

using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;
using System;

using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.CurrencyManager.Utilities;
using Nukebox.Games.Analytics.Core;
using UnityEngine;
using TMPro;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Mission.Manager;
using Utils.Signals;
using System.Collections.Generic;
using Nukebox.Games.MissionSystem.Core;
using Nukebox.Games.Core;
using Nukebox.Games.MissionSystem;
using Nukebox.Games.RemoteConfig;

public class ServeTimeHandlerUI : UpgradeItemHanderUI
{
    protected override string UpgradeTextTemplate => "Serve Time: {0} <color=#5cb865>-> {1}</color>";

    [SerializeField] private TextMeshProUGUI headingText;

    // Simplified mission mappings using arrays
    [SerializeField] private ServeTimeMissionConfigSO missionConfig;

    private void OnEnable()
    {
        // Subscribe to language change event
        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += OnLanguageChange;
    }

    private void OnDisable()
    {
        // Unsubscribe from language change event
        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= OnLanguageChange;
    }

    private void OnLanguageChange()
    {
        UpdateLocalizedTexts();
    }

    private void UpdateLocalizedTexts()
    {
        // Update heading text
        if (headingText != null)
        {
            var upgradeText = LocalizationManager.Instance.Service.Get("LEVEL_TEXT", headingText);
            headingText.text = $"{upgradeText}";
        }

        // Update upgrade cost text
        SetPunyaUpgradeCost();

        // Update next upgrade information text
        SetNextUpgradeText();
    }

    public override void Initialize(Facility facility)
    {
        if (facility is GaneshaTemple)
        {
            gameObject.SetActive(false);
            return;
        }

        base.Initialize(facility);

        var upgradeText = LocalizationManager.Instance.Service.Get("LEVEL_TEXT", headingText);

        headingText.text = $"{upgradeText}";

        gameObject.SetActive(facility is not WaterCleanse);
    }

    protected override void SetSliderValue(bool isFromInitialize = false)
    {
        int currentServeTimeLevel = facility.ServeTimeLevel;

        if (facility.FacilityUpgradeData is FacilityUpgradesSO facilityUpgrades && facility is not WaterCleanse)
        {
            int totalUpgrades = facilityUpgrades.GetServeTimeCount(facility.FacilityInstanceCount);

            if (totalUpgrades == 0)
            {
                return;
            }

            int upgradesPerCycle = totalUpgrades / facilityUpgrades.GetServeTimeCycles(facility.FacilityInstanceCount);
            float cycleProgress = (currentServeTimeLevel % upgradesPerCycle) / (float)upgradesPerCycle;

            // Handle cycle completion without early return
            if (currentServeTimeLevel > 0 && currentServeTimeLevel % upgradesPerCycle == 0 && buyButton.interactable)
            {
                if (!isFromInitialize)
                {
                    OnOneCycleComplete();
                }
            }

            // Always set the progress correctly for max level
            if (currentServeTimeLevel >= totalUpgrades)
            {
                cycleProgress = 1f;
            }

            progressionSlider.DOValue(cycleProgress, facilityUpgradeDoTweenConfig.Duration)
                             .SetEase(facilityUpgradeDoTweenConfig.EaseType);

            OnServeTimeUpdatedSignal onServeTimeUpdatedSignal = new()
            {
                sliderProgress = cycleProgress
            };

            signalManager.SendSignal(onServeTimeUpdatedSignal);

            // Always set button interactable state correctly
            buyButton.interactable = currentServeTimeLevel < totalUpgrades;
        }
    }

    private void OnOneCycleComplete()
    {
        var facilityManager = ServiceLocator.GetService<FacilityManager>();
        facilityManager.FacilityUpgradeSystem.UpgradeFacility(facility);

        //var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        //feedbackManager.PlayHapticsFromPreset(HapticTypes.Success);

        OnOneServeCycleCompletedSignal signal = new();
        signalManager.SendSignal(signal);
    }

    protected override void SetButtonOnClick()
    {
        base.SetButtonOnClick();

        if (buyButton is HoldButton holdButton)
        {
            holdButton.AssignButtonFunction(() =>
            {
                TryUpgradeServeTime(OnPurchaseSuccess, OnPurchaseFailed);
            });

            holdButton.AssignButtonActions(
            onClickAction: () =>
            {

                facility.FacilityAnimatorRef.PlayButtonClickEffect(true);

            },
            onReleaseAction: () =>
            {
                facility.FacilityAnimatorRef.PlayButtonClickEffect(false);
            });
        }
    }

    private void TryUpgradeServeTime(Action onSuccess, Action<CurrencyType> onFailure)
    {
        var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();

        // Restrict upgrades beyond level 5 if FTUE sequence2 is not completed
        if (!ftueManager.IsSequenceCompleted("sequence2") && facility.ServeTimeLevel >= 5)
        {
            return;
        }

        if (EconomyManager.Instance.SpendCurrency(CurrencyType.punya, facility.CurrentServeTimeUpgradeAmount))
        {

            //AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.GetFacilityName(facility.FacilityType, facility.FacilityInstanceCount),
            //    AnalyticsProviders.Firebase,
            //    new AnalyticsParameter(AnalyticsParameterNames.UpgradeType, "ServeTime"),
            //    new AnalyticsParameter(AnalyticsParameterNames.UpgradeLevel, facility.ServeTime),
            //    new AnalyticsParameter(AnalyticsParameterNames.FacilityLevel, facility.FacilityLevel),
            //    new AnalyticsParameter(AnalyticsParameterNames.PunyaSpent, facility.CurrentServeTimeUpgradeAmount));



            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.Upgrade,
                AnalyticsProviders.Firebase,
                new AnalyticsParameter(AnalyticsParameterNames.Facility, AnalyticsEventNames.GetFacilityName(facility.FacilityType, facility.FacilityInstanceCount)),
                new AnalyticsParameter(AnalyticsParameterNames.UpgradeType, "ServeTime"),
                new AnalyticsParameter(AnalyticsParameterNames.UpgradeLevel, facility.ServeTime),
                new AnalyticsParameter(AnalyticsParameterNames.FacilityLevel, facility.FacilityLevel),
                new AnalyticsParameter(AnalyticsParameterNames.PunyaSpent, facility.CurrentServeTimeUpgradeAmount));

            onSuccess?.Invoke();
        }
        else
        {
            onFailure?.Invoke(CurrencyType.punya);
        }
    }

    private void OnPurchaseSuccess()
    {
        signalManager.SendSignal<HideHandTap>(new HideHandTap
        {
            missionButtonType = Nukebox.Games.Mission.ScriptableObjects.MissionButtonType.ServeTimeUpgradeButton
        });

        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager.PlayUIButtonSound();
        //feedbackManager.PlayHapticsFromPreset(HapticTypes.RigidImpact);

        facility?.UpgradeServeTime();
        SetSliderValue();
        SetPunyaUpgradeCost();
        SetNextUpgradeText();
        HandleButtonColor();

        // Simplified mission triggering
        TriggerFacilityMission(facility.FacilityType);

        FTUEManager.SignalBus?.Invoke("FacilityUpgradeCompleted");
    }

    // Single method to handle all facility mission triggering
    private void TriggerFacilityMission(FacilityTypes facilityType)
    {
        if (missionConfig == null)
        {
            Debug.LogWarning("ServeTimeMissionConfig not assigned!");
            return;
        }

        string[] missions = missionConfig.GetMissionsForFacility(facilityType);

        if (missions == null || missions.Length == 0) return;

        foreach (string missionId in missions)
        {
            bool isExist = GameMissionListener.Instance.MissionManagerLong.IsMissionExist(missionId);
            if (isExist)
                MissionEvents.OnMissionProgress?.Invoke(missionId, 1);
        }
    }

    private void OnPurchaseFailed(CurrencyType currencyType)
    {
        OnPurchaseFailedSignal signal = new()
        {
            currency = currencyType
        };

        feedbackManager.PlayUIButtonSound();

        signalManager.SendSignal(signal);
        HandleButtonColor();
        facility.FacilityAnimatorRef.PlayButtonClickEffect(false);
        signalManager.SendSignal<HideHandTap>(null);
    }

    protected override void SetPunyaUpgradeCost()
    {
        var cost = new MantissaExponent(facility.CurrentServeTimeUpgradeAmount, 0);
        string amount = NumberFormatter.Format(cost, NumberFormatMode.Indian);

        var upgradeText = LocalizationManager.Instance.Service.Get("Upgrade_Cost", upgradeCostText);
        var upgradeMaxText = LocalizationManager.Instance.Service.Get("Upgrade_Max", upgradeCostText);

        // upgradeText = SafeFormatter.TryFormat(upgradeText, amount);

        //string upgradeCost = (facility.CurrentServeTimeUpgradeAmount != 0) ?
        //    $"<font =\"English\">{amount}</font>" :
        //    upgradeMaxText;

        var value = $"<font=\"English\">{amount}</font>";
        string upgradeCost = (facility.CurrentServeTimeUpgradeAmount != 0) ?
            value :
            upgradeMaxText;
        disabledGameObject.SetActive(facility.CurrentServeTimeUpgradeAmount == 0);

        //string upgradeCost = (facility.CurrentServeTimeUpgradeAmount != 0) ?
        //    $"Upgrade\n<size=130%>{amount}</size>" :
        //    "MAX";

        upgradeCostText.text = upgradeCost;
    }

    protected override void SetNextUpgradeText()
    {
        if (facility.FacilityUpgradeData is FacilityUpgradesSO facilityUpgradesSO)
        {
            float currentServeTime = facilityUpgradesSO.GetServeTimeForLevel(facility.ServeTimeLevel, facility.FacilityInstanceCount).serveTimeValue;

            int maxServeTimeCount = facilityUpgradesSO.GetServeTimeCount(facility.FacilityInstanceCount);
            bool hasNextLevel = facility.ServeTimeLevel + 1 <= maxServeTimeCount;

            if (hasNextLevel)
            {
                float nextServeTime = facilityUpgradesSO.GetServeTimeForLevel(facility.ServeTimeLevel + 1, facility.FacilityInstanceCount).serveTimeValue;

                // var upgradeText = LocalizationManager.Instance.Service.Get("Serve_up", nextUpgradeInformationText);
                //  var formattedText = SafeFormatter.TryFormat(upgradeText, currentServeTime, nextServeTime);


                currentUpgradeInformationText.gameObject.SetActive(true);
                arrow.SetActive(true);
                nextUpgradeInformationText.gameObject.SetActive(true);
                maxLevelText.gameObject.SetActive(false);

                nextUpgradeInformationText.text = (facility.ServeTimeLevel + 1).ToString();
                currentUpgradeInformationText.text = (facility.ServeTimeLevel).ToString();

                //if (currentUpgradeInformationText)
                //currentUpgradeInformationText.gameObject.SetActive(false);

                //if (nextUpgradeInformationText)
                //{
                //    var buildingText = LocalizationManager.Instance.Service.Get("Level_level", nextUpgradeInformationText);
                //    if (buildingText.Contains("{0}"))
                //    {
                //        buildingText = buildingText.Replace("{0}", facility.ServeTimeLevel.ToString());
                //    }
                //    nextUpgradeInformationText.text = buildingText;
                //}

                //nextUpgradeInformationText.text = formattedText;
                // currentUpgradeInformationText.text = currentServeTime.ToString();
            }
            else
            {
                var maxMessage = LocalizationManager.Instance.Service.Get("Max_Serve", nextUpgradeInformationText);

                maxLevelText.gameObject.SetActive(true);
                maxLevelText.text = (maxMessage != null) ? maxMessage : "Max Serve Time Reached";
                arrow.SetActive(false);
                nextUpgradeInformationText.gameObject.SetActive(false);
                currentUpgradeInformationText.gameObject.SetActive(false);
            }
        }
    }

    protected override void HandleButtonColor(OnEconomyUpdatedSignal onEconomyUpdatedSignal = null)
    {
        var collection = EconomyManager.Instance.GetCurrencyAmountRaw(CurrencyType.punya);
        var cost = new MantissaExponent(facility.CurrentServeTimeUpgradeAmount, 0);

        bool hasEnoughPunya = collection.IsGreaterThanOrEqual(cost);

        if (facility.FacilityUpgradeData is FacilityUpgradesSO facilityUpgradesSO)
        {
            // Use instance-specific serve time count
            int maxServeTimeCount = facilityUpgradesSO.GetServeTimeCount(facility.FacilityInstanceCount);
            bool hasNextLevel = facility.ServeTimeLevel + 1 <= maxServeTimeCount;

            if (hasNextLevel)
            {
                buyButton.interactable = hasEnoughPunya;
                disabledGameObject.SetActive(!hasEnoughPunya);

                //  buttonColor.color = ColorUtils.HexToColor(hasEnoughPunya ? buttonEnabledHexCode : buttonDisabledHexCode);

                MissionFingerTapController.canShowFinger?.Invoke(hasEnoughPunya);
                if (!hasEnoughPunya)
                {
                    var signalManager = ServiceLocator.GetService<ISignalManager>();
                    signalManager.SendSignal<HideHandTap>(new HideHandTap
                    {
                        missionButtonType = Nukebox.Games.Mission.ScriptableObjects.MissionButtonType.ServeTimeUpgradeButton
                    });
                }
            }
        }
    }
}

public class OnPurchaseFailedSignal
{
    public CurrencyType currency;
}