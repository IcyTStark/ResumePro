using System;
using DG.Tweening;

using Nukebox.Games.Analytics.Core;
using Nukebox.Games.CurrencyManager.Utilities;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Mission.Manager;
using Utils.ServiceLocator;
using Utils.Signals;

public class VolunteerHandlerUI : UpgradeItemHanderUI
{
    protected override string UpgradeTextTemplate => "Volunteers: {0} <color=#5cb865>-> {1}</color>";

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
        // Only update the text elements if component is active and facility is valid
        if (gameObject.activeInHierarchy && facility != null)
        {
            UpdateLocalizedTexts();
        }
    }

    private void UpdateLocalizedTexts()
    {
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

        gameObject.SetActive(facility is not WaterCleanse && facility is not Bhojanalaya);
    }

    protected override void SetSliderValue(bool isFromInitialize = false)
    {
        int currentVolunteerLevel = facility.VolunteerLevel;

        if (facility.FacilityUpgradeData is FacilityUpgradesSO facilityUpgrades)
        {
            int maxVolunteersCount = facilityUpgrades.GetVolunteersCount(facility.FacilityInstanceCount);

            if (maxVolunteersCount == 0)
            {
                return;
            }

            float currentProgressionValue = (float)currentVolunteerLevel / maxVolunteersCount;
            progressionSlider.DOValue(currentProgressionValue, facilityUpgradeDoTweenConfig.Duration).SetEase(facilityUpgradeDoTweenConfig.EaseType).OnComplete(() =>
            {
                if (progressionSlider.value >= 1)
                {
                    buyButton.interactable = false;
                }
            });
        }
    }

    protected override void SetButtonOnClick()
    {
        base.SetButtonOnClick();

        if (buyButton is HoldButton holdButton)
        {
            holdButton.AssignButtonFunction(() =>
            {
                TryUpgradeVolunteer(OnPurchaseSuccess, OnPurchaseFailed);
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

    private void TryUpgradeVolunteer(Action onSuccess, Action<CurrencyType> onFailure)
    {
        if (EconomyManager.Instance.SpendCurrency(CurrencyType.punya, facility.CurrentVolunteerUpgradeAmount))
        {
            //AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.GetFacilityName(facility.FacilityType, facility.FacilityInstanceCount),
            //    AnalyticsProviders.Firebase,
            //    new AnalyticsParameter(AnalyticsParameterNames.UpgradeType, "Volunteer"),
            //    new AnalyticsParameter(AnalyticsParameterNames.UpgradeLevel, facility.VolunteerLevel),
            //    new AnalyticsParameter(AnalyticsParameterNames.FacilityLevel, facility.FacilityLevel),
            //    new AnalyticsParameter(AnalyticsParameterNames.PunyaSpent, facility.CurrentVolunteerUpgradeAmount));

            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.Upgrade,
                AnalyticsProviders.Firebase,
                new AnalyticsParameter(AnalyticsParameterNames.Facility, AnalyticsEventNames.GetFacilityName(facility.FacilityType, facility.FacilityInstanceCount)),
                new AnalyticsParameter(AnalyticsParameterNames.UpgradeType, "Volunteer"),
                new AnalyticsParameter(AnalyticsParameterNames.UpgradeLevel, facility.VolunteerLevel),
                new AnalyticsParameter(AnalyticsParameterNames.FacilityLevel, facility.FacilityLevel),
                new AnalyticsParameter(AnalyticsParameterNames.PunyaSpent, facility.CurrentVolunteerUpgradeAmount));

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
            missionButtonType = Nukebox.Games.Mission.ScriptableObjects.MissionButtonType.BhaktsBuyButton
        });
        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager.PlayUIButtonSound();
        //feedbackManager.PlayHapticsFromPreset(HapticTypes.RigidImpact);

        facility?.UpgradeVolunteers();
        SetSliderValue();
        SetPunyaUpgradeCost();
        SetNextUpgradeText();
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
        var cost = new MantissaExponent(facility.CurrentVolunteerUpgradeAmount, 0);
        string amount = NumberFormatter.Format(cost, NumberFormatMode.Indian);

        var upgradeText = LocalizationManager.Instance.Service.Get("Upgrade_Cost", upgradeCostText);
        var upgradeMaxText = LocalizationManager.Instance.Service.Get("Upgrade_Max", upgradeCostText);

        // upgradeText = SafeFormatter.TryFormat(upgradeText, amount);

        //string upgradeCost = (facility.CurrentVolunteerUpgradeAmount != 0) ?
        //    $"<font =\"English\">{amount}</font>" :
        //    upgradeMaxText;


        var value = $"<font=\"English\">{amount}</font>";
        string upgradeCost = (facility.CurrentVolunteerUpgradeAmount != 0) ?
            value :
            upgradeMaxText;

        disabledGameObject.SetActive(facility.CurrentVolunteerUpgradeAmount == 0);

        //string upgradeCost = (facility.CurrentVolunteerUpgradeAmount != 0) ?
        //    $"Upgrade\n<size=130%>{amount}</size>" :
        //    "MAX";

        upgradeCostText.text = upgradeCost;
    }

    protected override void SetNextUpgradeText()
    {
        if (facility.FacilityUpgradeData is FacilityUpgradesSO facilityUpgradesSO)
        {
            int currentVolunteerCount = facilityUpgradesSO.GetVolunteerForLevel(facility.VolunteerLevel, facility.FacilityInstanceCount).volunteers;

            int maxVolunteersCount = facilityUpgradesSO.GetVolunteersCount(facility.FacilityInstanceCount);
            bool hasNextLevel = facility.VolunteerLevel + 1 <= maxVolunteersCount;

            if (hasNextLevel)
            {
                int nextVolunteerCount = facilityUpgradesSO.GetVolunteerForLevel(facility.VolunteerLevel + 1, facility.FacilityInstanceCount).volunteers;

                currentUpgradeInformationText.gameObject.SetActive(true);
                arrow.SetActive(true);
                nextUpgradeInformationText.gameObject.SetActive(true);
                maxLevelText.gameObject.SetActive(false);

                nextUpgradeInformationText.text = nextVolunteerCount.ToString();
                currentUpgradeInformationText.text = currentVolunteerCount.ToString();
            }
            else
            {
                var maxMessage = LocalizationManager.Instance.Service.Get("Max_Bhakt", nextUpgradeInformationText);

                maxLevelText.gameObject.SetActive(true);
                maxLevelText.text = (maxMessage != null) ? maxMessage : "Max Volunteers Reached";
                arrow.SetActive(false);
                nextUpgradeInformationText.gameObject.SetActive(false);
                currentUpgradeInformationText.gameObject.SetActive(false);
            }
        }
    }

    protected override void HandleButtonColor(OnEconomyUpdatedSignal onEconomyUpdatedSignal = null)
    {
        var collection = EconomyManager.Instance.GetCurrencyAmountRaw(CurrencyType.punya);
        var cost = new MantissaExponent(facility.CurrentVolunteerUpgradeAmount, 0);

        bool hasEnoughPunya = collection.IsGreaterThanOrEqual(cost);

        if (facility.FacilityUpgradeData is FacilityUpgradesSO facilityUpgradesSO)
        {
            // Use instance-specific volunteers count
            int maxVolunteersCount = facilityUpgradesSO.GetVolunteersCount(facility.FacilityInstanceCount);
            bool hasNextLevel = facility.VolunteerLevel + 1 <= maxVolunteersCount;

            if (hasNextLevel)
            {
                buyButton.interactable = hasEnoughPunya;
                disabledGameObject.SetActive(!hasEnoughPunya);
                //buttonColor.color = ColorUtils.HexToColor(hasEnoughPunya ? buttonEnabledHexCode : buttonDisabledHexCode);

                MissionFingerTapController.canShowFinger?.Invoke(hasEnoughPunya);
                if (!hasEnoughPunya)
                {
                    var signalManager = ServiceLocator.GetService<ISignalManager>();
                    signalManager.SendSignal<HideHandTap>(new HideHandTap
                    {
                        missionButtonType = Nukebox.Games.Mission.ScriptableObjects.MissionButtonType.BhaktsBuyButton
                    });
                }
            }
        }
    }
}