using System;
using DG.Tweening;

using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Core;
using Nukebox.Games.CurrencyManager.Utilities;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Mission.Manager;
using Utils.ServiceLocator;
using Utils.Signals;

public class CapacityHandlerUI : UpgradeItemHanderUI
{
    protected override string UpgradeTextTemplate => "Capacity: {0} <color=#5cb865>-> {1}</color>";

    public override void Initialize(Facility facility)
    {
        if (facility is GaneshaTemple)
        {
            gameObject.SetActive(false);
            return;
        }

        base.Initialize(facility);

        gameObject.SetActive(true);
    }

    private void OnEnable()
    {
        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += OnLanguageChange;
    }

    private void OnDisable()
    {
        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= OnLanguageChange;
    }

    private void OnLanguageChange()
    {
        // Update the upgrade cost text
        SetPunyaUpgradeCost();

        // Update the next upgrade information text
        SetNextUpgradeText();
    }

    protected override void SetSliderValue(bool isFromInitialize = false)
    {
        int currentCapacityLevel = facility.CapacityLevel;

        // Use instance-specific capacity count
        int maxCapacityCount = facility.FacilityUpgradeData.GetCapacityCount(facility.FacilityInstanceCount);

        if (maxCapacityCount == 0)
        {
            return;
        }

        float currentProgressionValue = (float)currentCapacityLevel / maxCapacityCount;
        progressionSlider.DOValue(currentProgressionValue, facilityUpgradeDoTweenConfig.Duration).SetEase(facilityUpgradeDoTweenConfig.EaseType).OnComplete(() =>
        {
            if (progressionSlider.value >= 1)
            {
                buyButton.interactable = false;
            }
        });

        if (facility is WaterCleanse)
        {
            OnServeTimeUpdatedSignal onServeTimeUpdatedSignal = new()
            {
                sliderProgress = currentProgressionValue
            };

            signalManager.SendSignal(onServeTimeUpdatedSignal);
        }
    }

    protected override void SetButtonOnClick()
    {
        base.SetButtonOnClick();

        if (buyButton is HoldButton holdButton)
        {
            holdButton.AssignButtonFunction(() =>
            {
                TryUpgradeCapacity(OnPurchaseSuccess, OnPurchaseFailed);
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

    private void TryUpgradeCapacity(Action onSuccess, Action<CurrencyType> onFailure)
    {
        var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();

        // Restrict upgrades beyond level 5 if FTUE sequence2 is not completed
        if (!ftueManager.IsSequenceCompleted("sequence3") && facility.MaxCapacityCount >= 9)
        {
            return;
        }

        if (EconomyManager.Instance.SpendCurrency(CurrencyType.punya, facility.CurrentCapacityUpgradeAmount))
        {
            //AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.GetFacilityName(facility.FacilityType, facility.FacilityInstanceCount),
            //    AnalyticsProviders.Firebase,
            //    new AnalyticsParameter(AnalyticsParameterNames.UpgradeType, "Capacity"),
            //    new AnalyticsParameter(AnalyticsParameterNames.UpgradeLevel, facility.CapacityLevel),
            //    new AnalyticsParameter(AnalyticsParameterNames.FacilityLevel, facility.FacilityLevel),
            //    new AnalyticsParameter(AnalyticsParameterNames.PunyaSpent, facility.CurrentCapacityUpgradeAmount));

            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.Upgrade,
                AnalyticsProviders.Firebase,
                new AnalyticsParameter(AnalyticsParameterNames.Facility, AnalyticsEventNames.GetFacilityName(facility.FacilityType, facility.FacilityInstanceCount)),
                new AnalyticsParameter(AnalyticsParameterNames.UpgradeType, "Capacity"),
                new AnalyticsParameter(AnalyticsParameterNames.UpgradeLevel, facility.CapacityLevel),
                new AnalyticsParameter(AnalyticsParameterNames.FacilityLevel, facility.FacilityLevel),
                new AnalyticsParameter(AnalyticsParameterNames.PunyaSpent, facility.CurrentCapacityUpgradeAmount));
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
            missionButtonType = Nukebox.Games.Mission.ScriptableObjects.MissionButtonType.CapacityBuyButton
        });
        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager.PlayUIButtonSound();
        //feedbackManager.PlayHapticsFromPreset(HapticTypes.RigidImpact);

        facility?.UpgradeCapacity();
        SetSliderValue();
        SetPunyaUpgradeCost();
        SetNextUpgradeText();

        if (facility is WaterCleanse)
        {
            OnOneServeCycleCompletedSignal signal = new();
            signalManager.SendSignal(signal);
        }

        HandleButtonColor();

    }

    private void OnPurchaseFailed(CurrencyType currencyType)
    {
        signalManager.SendSignal<HideHandTap>(null);
        OnPurchaseFailedSignal signal = new()
        {
            currency = currencyType
        };

        feedbackManager.PlayUIButtonSound();

        signalManager.SendSignal(signal);
        HandleButtonColor();
    }

    protected override void SetPunyaUpgradeCost()
    {
        var cost = new MantissaExponent(facility.CurrentCapacityUpgradeAmount, 0);
        string amount = NumberFormatter.Format(cost, NumberFormatMode.Indian);

        var upgradeText = LocalizationManager.Instance.Service.Get("Upgrade_Cost", upgradeCostText);
        var upgradeMaxText = LocalizationManager.Instance.Service.Get("Upgrade_Max", upgradeCostText);

      //upgradeText = SafeFormatter.TryFormat(upgradeText, amount);
        var value = $"<font=\"English\">{amount}</font>";
        string upgradeCost = (facility.CurrentCapacityUpgradeAmount != 0) ?
            value :
            upgradeMaxText;
        disabledGameObject.SetActive(facility.CurrentCapacityUpgradeAmount == 0);

        //string upgradeCost = (facility.CurrentCapacityUpgradeAmount != 0) ?
        //    $"Upgrade\n<size=130%>{amount}</size>":
        //    "MAX";

        upgradeCostText.text = upgradeCost;
    }

    protected override void SetNextUpgradeText()
    {
        int currentCapacityCount = facility.FacilityUpgradeData.GetCapacityForLevel(facility.CapacityLevel, facility.FacilityInstanceCount).capacityValue;

        int maxCapacityCount = facility.FacilityUpgradeData.GetCapacityCount(facility.FacilityInstanceCount);
        bool hasNextLevel = facility.CapacityLevel + 1 <= maxCapacityCount;

        if (hasNextLevel)
        {
            int nextCapacityCount = facility.FacilityUpgradeData.GetCapacityForLevel(facility.CapacityLevel + 1, facility.FacilityInstanceCount).capacityValue;

            //var upgradeText = LocalizationManager.Instance.Service.Get("Capacity_up", nextUpgradeInformationText);
            //string formattedText = SafeFormatter.TryFormat(upgradeText, currentCapacityCount, nextCapacityCount);

            currentUpgradeInformationText.gameObject.SetActive(true);
            arrow.SetActive(true);
            nextUpgradeInformationText.gameObject.SetActive(true);
            maxLevelText.gameObject.SetActive(false);

            nextUpgradeInformationText.text = nextCapacityCount.ToString();
            currentUpgradeInformationText.text = currentCapacityCount.ToString();
        }
        else
        {
            var maxMessage = LocalizationManager.Instance.Service.Get("Max_Capacity", nextUpgradeInformationText);

                maxLevelText.gameObject.SetActive(true);
            maxLevelText.text = (maxMessage != null) ? maxMessage : "Max Capacity Reached";
            arrow.SetActive(false);
            nextUpgradeInformationText.gameObject.SetActive(false);
            currentUpgradeInformationText.gameObject.SetActive(false);
        }
    }

    protected override void HandleButtonColor(OnEconomyUpdatedSignal onEconomyUpdatedSignal = null)
    {
        var punyaCollection = EconomyManager.Instance.GetCurrencyAmountRaw(CurrencyType.punya);
        var cost = new MantissaExponent(facility.CurrentCapacityUpgradeAmount, 0);

        bool hasEnoughPunya = punyaCollection.IsGreaterThanOrEqual(cost);

        // Use instance-specific capacity count
        int maxCapacityCount = facility.FacilityUpgradeData.GetCapacityCount(facility.FacilityInstanceCount);
        bool hasNextLevel = facility.CapacityLevel + 1 <= maxCapacityCount;

        MissionFingerTapController.canShowFinger?.Invoke(hasEnoughPunya);
        if (!hasEnoughPunya)
        {
            var signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager.SendSignal<HideHandTap>(new HideHandTap
            {
                missionButtonType = Nukebox.Games.Mission.ScriptableObjects.MissionButtonType.CapacityBuyButton
            });
        }

        if (hasNextLevel)
        {
            buyButton.interactable = hasEnoughPunya;
            disabledGameObject.SetActive(!hasEnoughPunya);
          //  buttonColor.color = ColorUtils.HexToColor(hasEnoughPunya ? buttonEnabledHexCode : buttonDisabledHexCode);
        }
    }
}
