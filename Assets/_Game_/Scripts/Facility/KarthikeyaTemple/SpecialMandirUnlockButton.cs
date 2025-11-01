using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using TMPro;
using UnityEngine.UI;
using Utils.Signals;
using Utils.ServiceLocator;
using System;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.CurrencyManager.Utilities;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;

public class SpecialMandirUnlockButton : MonoBehaviour
{
    [SerializeField] private SpecialMandirConfigBase specialMandirConfigBase;

    [SerializeField] private GameObject callOutText;
    [SerializeField] private GameObject disabledCalloutText;

    [SerializeField] private TextMeshProUGUI calloutPriceText;
    [SerializeField] private TextMeshProUGUI disabledCalloutPriceText;

    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private TextMeshProUGUI disableDescriptionText;

    [SerializeField] private long currentUnlockPrice;
    [SerializeField] private string currentLocaKey;

    private ISignalManager signalManager;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    private void OnEnable()
    {
        signalManager?.AddListener<OnKarthikeyaBuildingUpdatedSignal>(UpdateDescriptionAndPrice);
        signalManager.AddListener<OnEconomyUpdatedSignal>(HandleButtonColor);

        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += OnLanguageChanged;
    }

    private void OnDisable()
    {
        signalManager?.RemoveListener<OnKarthikeyaBuildingUpdatedSignal>(UpdateDescriptionAndPrice);
        signalManager.RemoveListener<OnEconomyUpdatedSignal>(HandleButtonColor);
        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= OnLanguageChanged;
    }

    private void Start()
    {
        UpdateDescriptionAndPrice();

        HandleButtonColor();
    }

    private void HandleButtonColor(OnEconomyUpdatedSignal onEconomyUpdatedSignal = null)
    {
        var collection = EconomyManager.Instance.GetCurrencyAmountRaw(CurrencyType.punya);
        var cost = new MantissaExponent(currentUnlockPrice, 0);

        bool hasEnoughPunya = collection.IsGreaterThanOrEqual(cost);

        if (disabledCalloutText)
            disabledCalloutText.SetActive(!hasEnoughPunya);
    }

    private void OnLanguageChanged()
    {
        UpdateDescriptionAndPrice(null);
    }

    private void UpdateDescriptionAndPrice(OnKarthikeyaBuildingUpdatedSignal signal = null)
    {
        var saveData = SaveSystemHelper.KarthikeyaSaveData.Data;
        var facilityLevel = saveData.karthikeyaLevel;
        string[] keys = null;
        long[] upgradeValues = null;
        int maxLevel = 0; ;

        switch (specialMandirConfigBase)
        {
            case KarthikeyaConfigSO karthikeyaConfig:
                keys = karthikeyaConfig.LocaKeys;
                upgradeValues = karthikeyaConfig.UpgradeValues;
                maxLevel = karthikeyaConfig.MaxLevel;
                break;
        }

        if (facilityLevel == maxLevel)
            return;

        if (keys != null && keys.Length > 0 && facilityLevel > 0)
        {
            currentLocaKey = keys[facilityLevel - 1];
            currentUnlockPrice = upgradeValues[facilityLevel - 1];

            var cost = new MantissaExponent(currentUnlockPrice, 0);
            string amount = NumberFormatter.Format(cost, NumberFormatMode.Indian);

            descriptionText.text = LocalizationManager.Instance.Service.Get(currentLocaKey, descriptionText);
            disableDescriptionText.text = LocalizationManager.Instance.Service.Get(currentLocaKey, disableDescriptionText);

            calloutPriceText.text = amount;
            disabledCalloutPriceText.text = amount;
        }
    }
}