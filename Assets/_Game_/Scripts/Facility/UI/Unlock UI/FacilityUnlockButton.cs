using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

using TMPro;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;
using Nukebox.Games.FTUE.Controller;

using NaughtyAttributes;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.CurrencyManager.Utilities;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Core;

[RequireComponent(typeof(VFXPlayer))]
public class FacilityUnlockButton : MonoBehaviour
{
    private const string buttonDisabledHexCode = "#BBBBBB";
    private const string buttonEnabledHexCode = "#5CB865";

    private const string facilityUnlockAudioName = "Upgrade Facility";
    private const string satsangUnlockName = "Satsang_unlock";
    private const string schoolUnlockName = "School Unlock";
    private const string orphanageUnlockName = "Orphanage Unlock";
    private const string FTUEStepName = "ShoeLockerZoom";

    [SerializeField] private FacilityTypes facilityType;
    public FacilityTypes FacilityType => facilityType;

    [SerializeField] private FacilityDirections facilityDirection;
    public FacilityDirections FacilityDirection => facilityDirection;

    [SerializeField] private int unlockLevel;
    public int UnlockLevel => unlockLevel;

    [SerializeField] private bool isSpecialTemple;
    public bool IsSpecialTemple => isSpecialTemple;

    [SerializeField] private bool isUnlockedFacilitySpawned;
    public bool IsUnlockedBuildingSpawned
    {
        get => isUnlockedFacilitySpawned;
        set => isUnlockedFacilitySpawned = value;
    }
    
    [SerializeField] private int facilityInstanceCount;
    public int FacilityInstanceCount => facilityInstanceCount;

    [SerializeField] private Button unlockButton;

    [SerializeField] private Image buttonColor;

    [SerializeField] [ReadOnly] private FacilityManager facilityManager;
    [SerializeField] [ReadOnly] private FacilitySpawnSystem facilitySpawnSystem;

    [SerializeField] private GameObject disabledCallout;

    private ISignalManager signalManager;

    [SerializeField] private long unlockPrice;
    

    public long UnlockPrice
    {
        get => unlockPrice;
        set
        {
            unlockPrice = value;
            UpdatePriceText();
        }
    }

    [SerializeField] private TextMeshProUGUI unlockPriceText;

    [SerializeField] private TextMeshProUGUI DisabledUnlockPriceText;

    [SerializeField] private GameObject facilitySpawnVFX;

    [SerializeField] private VFXPlayer vfxPlayer;

    [SerializeField] private bool isUnlockedByDefault;
    public bool IsUnlockedByDefault => isUnlockedByDefault;

    [SerializeField] private TextMeshProUGUI unlockText;
    [SerializeField] private TextMeshProUGUI disabledCalloutText;

    [SerializeField] private string locaKey;

    [SerializeField] private GameObject[] disableImageComponents;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();

        if (isUnlockedByDefault)
        {
            unlockPrice = 0;
        }

        vfxPlayer ??= GetComponent<VFXPlayer>();
    }

    public void SetDataFromSO(FacilityUnlockDetails selectedConfig)
    {
        facilityType = selectedConfig.facilityType;

        if (facilityType == FacilityTypes.SHOELOCKER)
            this.gameObject.AddComponent<FTUEIdentifier>().ElementId = FTUEStepName;

        unlockLevel = selectedConfig.unlockLevel;
        isUnlockedByDefault = selectedConfig.isUnlockedByDefault;
        locaKey = selectedConfig.locaKey;
    }

    private void OnEnable()
    {
        facilityManager ??= ServiceLocator.GetService<FacilityManager>();
        facilitySpawnSystem ??= facilityManager.FacilitySpawnSystem;

        signalManager.AddListener<OnPlacementMapSaveDataFetchedSignal>(SpawnUnlockedBuildings);
        signalManager.AddListener<OnSpecialMandirSpawnTimerStarted>(HandleSpecialTempleButton);
        signalManager.AddListener<OnSpecialMandirTimerCompleted>(HandleSpawnTimerCompletionUnlock);
        signalManager.AddListener<OnEconomyUpdatedSignal>(HandleButtonColor);
        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += OnLanguageChange;
        SetUnlockText();
    }

    private void HandleSpawnTimerCompletionUnlock(OnSpecialMandirTimerCompleted signal)
    {
        if (signal.facility == facilityType && isSpecialTemple)
        {
            Unlock();
        }
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<OnPlacementMapSaveDataFetchedSignal>(SpawnUnlockedBuildings);
        signalManager.RemoveListener<OnSpecialMandirSpawnTimerStarted>(HandleSpecialTempleButton);
        signalManager.RemoveListener<OnSpecialMandirTimerCompleted>(HandleSpawnTimerCompletionUnlock);
        signalManager.RemoveListener<OnEconomyUpdatedSignal>(HandleButtonColor);
        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= OnLanguageChange;
    }

    private void OnLanguageChange()
    {
        UpdatePriceText();

        SetUnlockText();
    }

    public void SetUnlockText()
    {
        if (LocalizationManager.Instance == null ||
            LocalizationManager.Instance.Service == null)
            return;

        if (unlockText != null && !string.IsNullOrEmpty(locaKey))
            unlockText.text = LocalizationManager.Instance.Service.Get(locaKey, unlockText);

        if (disabledCalloutText != null && !string.IsNullOrEmpty(locaKey))
            disabledCalloutText.text = LocalizationManager.Instance.Service.Get(locaKey, disabledCalloutText);
    }


    private void HandleButtonColor(OnEconomyUpdatedSignal onEconomyUpdatedSignal = null)
    {
        //if (unlockPrice == 0)
        //    return;
        var collection = EconomyManager.Instance.GetCurrencyAmountRaw(CurrencyType.punya);
        var cost = new MantissaExponent(unlockPrice, 0);

        bool hasEnoughPunya = collection.IsGreaterThanOrEqual(cost);

        //buttonColor.color = ColorUtils.HexToColor(hasEnoughPunya ? buttonEnabledHexCode : buttonDisabledHexCode);

        if(disabledCallout)
            disabledCallout.SetActive(!hasEnoughPunya);
    }

    private void Start()
    {
        SetUnlockText();

        unlockButton.onClick.AddListener(() =>
        {
            TryBuildingUnlock(OnPurchaseSuccess, OnPurchaseFailed);
        });

        HandleButtonColor();
    }

    private void UpdatePriceText()
    {
        if (unlockPriceText != null)
        {
            if (unlockPrice == 0)
            {
                unlockPriceText.text = LocalizationManager.Instance.Service.Get("Free_Button", unlockPriceText);
                DisabledUnlockPriceText.text = LocalizationManager.Instance.Service.Get("Free_Button", unlockPriceText);

            }
            else
            {
                var cost = new MantissaExponent(unlockPrice, 0);
                string amount = NumberFormatter.Format(cost, NumberFormatMode.Indian);

                unlockPriceText.text = amount;
                DisabledUnlockPriceText.text = amount;
            }
        }
    }

    public void Unlock()
    {
        isUnlockedFacilitySpawned = true;

        //vfxPlayer.PlayVFX(facilitySpawnVFX, 2f);

        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();

        string unlockMusicToPlay = facilityType switch
        {
            FacilityTypes.SATSANGAREA => satsangUnlockName,
            FacilityTypes.ORPHANGE => orphanageUnlockName,
            FacilityTypes.PUBLICSCHOOL => schoolUnlockName,
            _ => facilityUnlockAudioName
        };
        feedbackManager.PlayAudioClip(unlockMusicToPlay);

        SpawnFacility();
    }

    private void TryBuildingUnlock(Action onSuccess, Action<CurrencyType> onFailure)
    {
        if (EconomyManager.Instance.SpendCurrency(CurrencyType.punya, unlockPrice))
        {
            signalManager?.SendSignal<FTUEActionListenerSignal>(null);
            onSuccess?.Invoke();

            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.Unlock,
                   AnalyticsProviders.Firebase,
                   new AnalyticsParameter(AnalyticsParameterNames.Building, facilityType.ToString()),
                   new AnalyticsParameter(AnalyticsParameterNames.DivinityLevel, SaveSystemHelper.GameData.Data.divinityLevel),
                   new AnalyticsParameter(AnalyticsParameterNames.PunyaSpent, unlockPrice));
        }
        else
        {
            onFailure?.Invoke(CurrencyType.punya);
        }
    }

    private void HandleSpecialTempleButton(OnSpecialMandirSpawnTimerStarted signal)
    {
        if (facilityType != signal.facility)
            return;

        foreach (var item in disableImageComponents)
        {
            item.SetActive(false);
        }
    }

    private void OnPurchaseSuccess()
    {
        //var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        // feedbackManager.PlayHapticsFromPreset(HapticTypes.RigidImpact);

        if (isSpecialTemple)
        {
            var specialTempleManager = ServiceLocator.GetService<SpecialMandirSpawnManager>();
            specialTempleManager.StartSpawnTimer(facilityType);

            foreach (var item in disableImageComponents)
            {
                item.SetActive(false);
            }
        }
        else
        {
            Unlock();
        }
    }

    private void OnPurchaseFailed(CurrencyType currencyType)
    {
        OnPurchaseFailedSignal signal = new()
        {
            currency = currencyType
        };

        signalManager.SendSignal(signal);
    }

    private void SpawnFacility()
    {
        if (isUnlockedFacilitySpawned)
        {
            // Check if facilityManager is ready
            if (facilityManager == null)
            {
                Debug.LogError("FacilityManager is null! Cannot spawn facility.");
                return;
            }

            if (facilityManager.EnumMappedDictionary.Count == 0)
            {
                Debug.LogError("FacilityManager dictionary is empty! Dictionary not initialized yet.");
                return;
            }

            Debug.Log($"Attempting to spawn facility type: {facilityType}");

            Facility facilityToUnlock = facilityManager.GetFacilityByEnumType(facilityType);

            facilitySpawnSystem.SpawnFacility(facilityToUnlock, this.transform.position, facilityDirection, facilityInstanceCount);

            SendFacilitySpawnedSignal();
        }
    }

    private void SpawnUnlockedBuildings(OnPlacementMapSaveDataFetchedSignal signal)
    {
        if (isUnlockedByDefault)
            isUnlockedFacilitySpawned = true;

        SpawnFacility();
    }

    private void SendFacilitySpawnedSignal()
    {
        UpdatePlacementIconSignal signal = new();

        signalManager.SendSignal(signal);
    }
}

public class OnPlacementMapSaveDataFetchedSignal
{

}