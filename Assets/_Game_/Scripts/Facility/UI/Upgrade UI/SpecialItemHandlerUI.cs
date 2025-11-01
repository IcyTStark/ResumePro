using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;
using System;
using Utils.ServiceLocator;

using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.CurrencyManager.Utilities;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Mission.Manager;
using Utils.Signals;
using System.Collections;
using System.Collections.Generic;

public class SpecialItemHandlerUI : UpgradeItemHanderUI
{
    private readonly struct SpecialItemMessageConfig
    {
        public readonly string HeadingKey;
        public readonly string DescriptionKey;

        public SpecialItemMessageConfig(string headingKey, string descriptionKey)
        {
            HeadingKey = headingKey;
            DescriptionKey = descriptionKey;
        }
    }

    protected override string UpgradeTextTemplate => "{0}: {1} <color=#5cb865>-> {2}</color>";

    [Header("Header Dependencies: ")]
    [SerializeField] private Image iconHolder;

    [SerializeField] private TextMeshProUGUI headingText;
    [SerializeField] private TextMeshProUGUI descriptionText;

    [Header("Icon Holders: ")]
    [SerializeField] private Sprite prasadIcon;
    [SerializeField] private Sprite flowerShopIcon;
    [SerializeField] private Sprite bhojanalayaIcon;
    [SerializeField] private Sprite booksShopIcon;
    [SerializeField] private Sprite clothShopIcon;
    [SerializeField] private Sprite diyaShopIcon;

    [Header("Supported Facility Type")]
    [SerializeField] private List<FacilityTypes> facilityTypes;

    private readonly Dictionary<FacilityTypes, SpecialItemMessageConfig> messageConfig = new()
    {
        { FacilityTypes.PRASADCOUNTER, new SpecialItemMessageConfig("Prasad_Prasad", "Prasad_desc") },
        { FacilityTypes.FLOWERSHOP, new SpecialItemMessageConfig("Flowers_flowers", "Flowers_desc") },
        { FacilityTypes.BHOJANALAYA, new SpecialItemMessageConfig("Food_item", "Food_desc") },
        { FacilityTypes.BOOKSTORE, new SpecialItemMessageConfig("Books_UI_Heading", "Books_UI_Desc") },
        { FacilityTypes.CLOTHSHOP, new SpecialItemMessageConfig("Clothes_UI_Heading", "Cloth_UI_Desc") },
        { FacilityTypes.DIYASHOP, new SpecialItemMessageConfig("Diya_UI_Heading", "Diya_UI_Desc") }
    };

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
        if (gameObject.activeInHierarchy && facility != null)
        {
            UpdateLocalizedTexts();
        }
    }

    private void UpdateLocalizedTexts()
    {
        // Update heading and description texts
        InitializeBasedOnSpecialityType();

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

        gameObject.SetActive(facilityTypes.Contains(facility.FacilityType));

        InitializeBasedOnSpecialityType();
    }

    private void InitializeBasedOnSpecialityType()
    {
        iconHolder.sprite = facility switch
        {
            Bhojanalaya => bhojanalayaIcon,
            FlowerShop => flowerShopIcon,
            PrasadCounter => prasadIcon,
            BookStore => booksShopIcon,
            DiyaShop => diyaShopIcon,
            ClothShop => clothShopIcon,
            _ => iconHolder.sprite
        };

        if (messageConfig.TryGetValue(facility.FacilityType, out var config))
        {
            headingText.text = LocalizationManager.Instance.Service.Get(config.HeadingKey, headingText);
            descriptionText.text = LocalizationManager.Instance.Service.Get(config.DescriptionKey, descriptionText);
        }

        //headingText.text = facility switch
        //{
        //    PrasadCounter => LocalizationManager.Instance.Service.Get("Prasad_Prasad", headingText),
        //    FlowerShop => LocalizationManager.Instance.Service.Get("Flowers_flowers", headingText),
        //    Bhojanalaya => LocalizationManager.Instance.Service.Get("Food_item", headingText),
        //    _ => headingText.text
        //};

        //descriptionText.text = facility switch
        //{
        //    PrasadCounter => LocalizationManager.Instance.Service.Get("Prasad_desc", descriptionText),
        //    FlowerShop => LocalizationManager.Instance.Service.Get("Flowers_desc", descriptionText),
        //    Bhojanalaya => LocalizationManager.Instance.Service.Get("Food_desc", descriptionText),
        //    _ => descriptionText.text
        //};
    }

    protected override void SetSliderValue(bool isFromInitialize = false)
    {
        int currentSpecialItemLevel = facility.SpecialItemLevel;

        if (facility.FacilityUpgradeData is FacilityUpgradesSO facilityUpgrades)
        {
            int maxSpecialItemCount = facilityUpgrades.GetSpecialItemCount(facility.FacilityInstanceCount);

            if (maxSpecialItemCount == 0)
            {
                return;
            }

            float currentProgressionValue = (float)currentSpecialItemLevel / maxSpecialItemCount;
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
                TryUpgradeSpecialItem(OnPurchaseSuccess, OnPurchaseFailed);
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

    private void TryUpgradeSpecialItem(Action onSuccess, Action<CurrencyType> onFailure)
    {
        if (EconomyManager.Instance.SpendCurrency(CurrencyType.punya, facility.CurrentSpecialItemUpgradeAmount))
        {
            //AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.GetFacilityName(facility.FacilityType, facility.FacilityInstanceCount),
            //    AnalyticsProviders.Firebase,
            //    new AnalyticsParameter(AnalyticsParameterNames.UpgradeType, "SpecialItem"),
            //    new AnalyticsParameter(AnalyticsParameterNames.UpgradeLevel, facility.SpecialItemLevel),
            //    new AnalyticsParameter(AnalyticsParameterNames.FacilityLevel, facility.FacilityLevel),
            //    new AnalyticsParameter(AnalyticsParameterNames.PunyaSpent, facility.CurrentSpecialItemUpgradeAmount));

            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.Upgrade,
                AnalyticsProviders.Firebase,
                new AnalyticsParameter(AnalyticsParameterNames.Facility, AnalyticsEventNames.GetFacilityName(facility.FacilityType, facility.FacilityInstanceCount)),
                new AnalyticsParameter(AnalyticsParameterNames.UpgradeType, "SpecialItem"),
                new AnalyticsParameter(AnalyticsParameterNames.UpgradeLevel, facility.SpecialItemLevel),
                new AnalyticsParameter(AnalyticsParameterNames.FacilityLevel, facility.FacilityLevel),
                new AnalyticsParameter(AnalyticsParameterNames.PunyaSpent, facility.CurrentSpecialItemUpgradeAmount));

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
            missionButtonType = Nukebox.Games.Mission.ScriptableObjects.MissionButtonType.SpecialItemUpgradeButton
        });

        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager.PlayUIButtonSound();
        //feedbackManager.PlayHapticsFromPreset(HapticTypes.RigidImpact);

        facility?.UpgradeSpecialItem();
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
        var cost = new MantissaExponent(facility.CurrentSpecialItemUpgradeAmount, 0);
        string amount = NumberFormatter.Format(cost, NumberFormatMode.Indian);

        var upgradeText = LocalizationManager.Instance.Service.Get("Upgrade_Cost", upgradeCostText);
        var upgradeMaxText = LocalizationManager.Instance.Service.Get("Upgrade_Max", upgradeCostText);

        //upgradeText = SafeFormatter.TryFormat(upgradeText, amount);

        //string upgradeCost = (facility.CurrentSpecialItemUpgradeAmount != 0) ? upgradeText
        //    $"Upgrade\n<size=130%>{amount}</size>" :
        //    upgradeMaxText;

        //string upgradeCost = (facility.CurrentSpecialItemUpgradeAmount != 0) ?
        //    $"<font =\"English\">{amount}</font>" :
        //    upgradeMaxText;

        var value = $"<font=\"English\">{amount}</font>";
        string upgradeCost = (facility.CurrentSpecialItemUpgradeAmount != 0) ?
            value :
            upgradeMaxText;

        disabledGameObject.SetActive(facility.CurrentSpecialItemUpgradeAmount == 0);

        upgradeCostText.text = upgradeCost;
    }

    protected override void SetNextUpgradeText()
    {
        if (facility.FacilityUpgradeData is FacilityUpgradesSO facilityUpgradesSO)
        {
            int currentSpecialItemCount = facilityUpgradesSO.GetSpecialItemForLevel(facility.SpecialItemLevel, facility.FacilityInstanceCount).specialItemValue;

            int maxSpecialItemCount = facilityUpgradesSO.GetSpecialItemCount(facility.FacilityInstanceCount);
            bool hasNextLevel = facility.SpecialItemLevel + 1 <= maxSpecialItemCount;

            if (hasNextLevel)
            {
                int nextSpecialItemCount = facilityUpgradesSO.GetSpecialItemForLevel(facility.SpecialItemLevel + 1, facility.FacilityInstanceCount).specialItemValue;

                currentUpgradeInformationText.gameObject.SetActive(true);
                arrow.SetActive(true);
                nextUpgradeInformationText.gameObject.SetActive(true);
                maxLevelText.gameObject.SetActive(false);

                nextUpgradeInformationText.text = nextSpecialItemCount.ToString();
                currentUpgradeInformationText.text = currentSpecialItemCount.ToString();
            }
            else
            {
                var maxMessage = LocalizationManager.Instance.Service.Get("Max_Punya", nextUpgradeInformationText);
              //  nextUpgradeInformationText.text = (maxMessage != null) ? maxMessage : "Max Punya Reached";

                maxLevelText.gameObject.SetActive(true);
                maxLevelText.text = (maxMessage != null) ? maxMessage : "Max Punya Reached";
                arrow.SetActive(false);
                nextUpgradeInformationText.gameObject.SetActive(false);
                currentUpgradeInformationText.gameObject.SetActive(false);
            }
        }
    }

    protected override void HandleButtonColor(OnEconomyUpdatedSignal onEconomyUpdatedSignal = null)
    {
        var collection = EconomyManager.Instance.GetCurrencyAmountRaw(CurrencyType.punya);
        var cost = new MantissaExponent(facility.CurrentSpecialItemUpgradeAmount, 0);

        bool hasEnoughPunya = collection.IsGreaterThanOrEqual(cost);

        MissionFingerTapController.canShowFinger?.Invoke(hasEnoughPunya);

        if (facility.FacilityUpgradeData is FacilityUpgradesSO facilityUpgradesSO)
        {
            // Use instance-specific special item count
            int maxSpecialItemCount = facilityUpgradesSO.GetSpecialItemCount(facility.FacilityInstanceCount);
            bool hasNextLevel = facility.SpecialItemLevel + 1 <= maxSpecialItemCount;

            if (hasNextLevel)
            {
                buyButton.interactable = hasEnoughPunya;
                disabledGameObject.SetActive(!hasEnoughPunya);
                //buttonColor.color = ColorUtils.HexToColor(hasEnoughPunya ? buttonEnabledHexCode : buttonDisabledHexCode);

                if (!hasEnoughPunya)
                {
                    var signalManager = ServiceLocator.GetService<ISignalManager>();
                    signalManager.SendSignal<HideHandTap>(new HideHandTap
                    {
                        missionButtonType = Nukebox.Games.Mission.ScriptableObjects.MissionButtonType.SpecialItemUpgradeButton
                    });
                }
            }
        }
    }
}