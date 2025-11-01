using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NaughtyAttributes;
using UnityEngine.UI;
using TMPro;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;
using Utils.ServiceLocator;
using Nukebox.Games.MissionSystem;
using System;
using Utils.Signals;
using Nukebox.Games.StaticCoroutineScheduler;
using Nukebox.Games.Ads.Core;
using nukebox.games.RateUs;
using Nukebox.Games.GameSaveSystem.Data;

public class DebugGameModifiers : MonoBehaviour
{
    [BoxGroup("Currency")][SerializeField] private TMP_InputField currencyInputField;
    [BoxGroup("Currency")][SerializeField] private Button addCurrencyButton;
    [BoxGroup("Currency")][SerializeField] private Button subtractCurrencyButton;

    [BoxGroup("DivinityLevel")][SerializeField] private TMP_InputField divinityIncreaseInputField;
    [BoxGroup("DivinityLevel")][SerializeField] private Button setDivinityLevel;

    [BoxGroup("Spawn Time Config")][SerializeField] private TMP_InputField spawnMinValueInputField;
    [BoxGroup("Spawn Time Config")][SerializeField] private TMP_InputField spawnMaxValueInputField;
    [BoxGroup("Spawn Time Config")][SerializeField] private DevoteeSpawnTime spawnTimeConfig;

    [BoxGroup("Booster Configs: ")][SerializeField] private AartiConfigSO aartiConfig;
    [BoxGroup("Booster Configs: ")][SerializeField] private VIPDarshanConfigSO vipConfigSO;
    [BoxGroup("Booster Configs: ")][SerializeField] private BhajanConfigSO bhajanConfigSO;

    [BoxGroup("Aarti Booster")][SerializeField] private TMP_InputField aarti;
    [BoxGroup("Aarti Booster")][SerializeField] private TMP_InputField aartiCooldown;

    [BoxGroup("Bhajan Booster")][SerializeField] private TMP_InputField bhajan;
    [BoxGroup("Bhajan Booster")][SerializeField] private TMP_InputField bhajanCooldown;

    [BoxGroup("VIP Booster")][SerializeField] private TMP_InputField vip;
    [BoxGroup("VIP Booster")][SerializeField] private TMP_InputField vipCooldown;

    [BoxGroup("Booster Controls")][SerializeField] private Button updateBoosterValues;

    [SerializeField] private Button inAppReviewBtn;
#if UNITY_ANDROID
    private InAppReviewManager reviewManager;
#endif
    [SerializeField] private Button adsToggle;
    [SerializeField] private TextMeshProUGUI AdButtonText;

    [SerializeField] private Button skipMissionToggle;
    [SerializeField] private TextMeshProUGUI skipMissionText;

    // Static variables for global access
    public static bool testingAds = false;
    public static bool skipMissionOnClick = false;

    private void OnEnable()
    {
        Initialize();
        adsToggle.onClick.AddListener(OnAdsToggleClicked);
        skipMissionToggle.onClick.AddListener(OnMissionSkipClicked);

        if(inAppReviewBtn)
            inAppReviewBtn.onClick.AddListener(OnInAppReviewBtnClicked);
    }

    private void OnDisable()
    {
        ResetValues();
        adsToggle.onClick.RemoveListener(OnAdsToggleClicked);
        skipMissionToggle.onClick.RemoveListener(OnMissionSkipClicked);

        if(inAppReviewBtn)
            inAppReviewBtn.onClick.RemoveListener(OnInAppReviewBtnClicked);
    }

    private void OnAdsToggleClicked()
    {
        testingAds = !testingAds;
        if (AdButtonText)
        {
            AdButtonText.text = $"Ads Testing: {testingAds}";
        }
    }

    private void Update()
    {
        // Check for keyboard shortcut: Ctrl + Shift + M
        if ((Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) &&
            (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) &&
            Input.GetKeyDown(KeyCode.M))
        {
            OnMissionSkipClicked();
            Debug.LogError($"[Debug] Mission Skip toggled via keyboard shortcut: {skipMissionOnClick}");
        }
    }

    [Button]
    private void OnMissionSkipClicked()
    {
        skipMissionOnClick = !skipMissionOnClick;
        if (skipMissionText)
        {
            skipMissionText.text = $"Skip Missions: {skipMissionOnClick}";
        }
    }

    private void OnInAppReviewBtnClicked()
    {
#if UNITY_ANDROID
        reviewManager ??= ServiceLocator.GetService<InAppReviewManager>();
        reviewManager.RequestInAppReview();
#endif
    }

    private void Initialize()
    {
        InitializeCurrency();
        InitializeDivinityValue();
        InitializeBoosters();

        if (spawnTimeConfig != null)
        {
            InitializeSpawnTimeConfig();
        }
    }

    private void ResetValues()
    {
        ResetCurrency();
        ResetDivinityValues();
        ResetBoosterValues();

        if (spawnTimeConfig != null)
        {
            ResetSpawnTimeConfig();
        }
    }

    private void InitializeBoosters()
    {
        updateBoosterValues.onClick.AddListener(UpdateBoosterValues);

        aarti.text = aartiConfig.ActiveTimerInSeconds.ToString();
        aartiCooldown.text = aartiConfig.CooldownTimeInSeconds.ToString();

        vip.text = vipConfigSO.ActiveTimerInSeconds.ToString();
        vipCooldown.text = vipConfigSO.CooldownTimeInSeconds.ToString();

        bhajan.text = bhajanConfigSO.ActiveTimerInSeconds.ToString();
        bhajanCooldown.text = bhajanConfigSO.CooldownTimeInSeconds.ToString();
    }

    private void UpdateBoosterValues()
    {
        UpdateTimerIfValid(aarti, value => aartiConfig.UpdateActiveTimer(value));
        UpdateTimerIfValid(aartiCooldown, value => aartiConfig.UpdateCooldownTimer(value));
        UpdateTimerIfValid(vip, value => vipConfigSO.UpdateActiveTimer(value));
        UpdateTimerIfValid(vipCooldown, value => vipConfigSO.UpdateCooldownTimer(value));
        UpdateTimerIfValid(bhajan, value => bhajanConfigSO.UpdateActiveTimer(value));
        UpdateTimerIfValid(bhajanCooldown, value => bhajanConfigSO.UpdateCooldownTimer(value));
    }

    private void UpdateTimerIfValid(TMP_InputField inputField, System.Action<int> updateAction)
    {
        if (TryParseValues(inputField, out int timerValue))
        {
            updateAction(timerValue);
        }
        else
        {
            Debug.LogWarning($"Invalid timer value in {inputField.name}: '{inputField.text}'");
        }
    }

    private void ResetBoosterValues()
    {
        updateBoosterValues.onClick.RemoveAllListeners();
    }

    private bool TryParseValues(TMP_InputField tMP_InputField, out int timerValue)
    {
        return int.TryParse(tMP_InputField.text, out timerValue);
    }

    #region Currency
    private void InitializeCurrency()
    {
        addCurrencyButton.onClick.AddListener(OnAddCurrencyClicked);
        subtractCurrencyButton.onClick.AddListener(OnSubtractCurrencyClicked);
    }

    private void OnAddCurrencyClicked()
    {
        if (TryParseCurrencyInput(out long amount))
        {
            EconomyManager.Instance.AddCurrency(CurrencyType.punya, amount);
        }
    }

    private void OnSubtractCurrencyClicked()
    {
        if (TryParseCurrencyInput(out long amount))
        {
            EconomyManager.Instance.SpendCurrency(CurrencyType.punya, amount);
        }
    }

    private bool TryParseCurrencyInput(out long amount)
    {
        return long.TryParse(currencyInputField.text, out amount);
    }

    private void ResetCurrency()
    {
        currencyInputField.text = "0";
        addCurrencyButton.onClick.RemoveAllListeners();
        subtractCurrencyButton.onClick.RemoveAllListeners();
    }
    #endregion

    #region Divinity Level
    private void InitializeDivinityValue()
    {
        GameData gameData = SaveSystemHelper.GameData.Data;

        int currentDivintyLevel = gameData.divinityLevel;

        divinityIncreaseInputField.text = currentDivintyLevel.ToString();

        setDivinityLevel.onClick.AddListener(OnDivinityUpgradeClicked);
    }

    private void OnDivinityUpgradeClicked()
    {
        GameData gameData = SaveSystemHelper.GameData.Data;

        int currentDivintyLevel = gameData.divinityLevel;

        if (currentDivintyLevel >= GameManager.MAX_DIVNITY_LEVEL) //Restrict Clicking Above 8
        {
            return;
        }

        //Force Complete and Clain
        GameMissionListener.Instance.MissionManagerLong.ForceCompleteAndClaimAllMissionsInCurrentPool();

        var signalManager = ServiceLocator.GetService<ISignalManager>();
        signalManager.SendSignal(new OnTempleRenovationStartedSignal());

        _ = StaticCoroutineScheduler.Schedule(() =>
        {
            signalManager.SendSignal(new OnTempleRenovationCompletedSignal());

            gameData = SaveSystemHelper.GameData.Data;

            currentDivintyLevel = gameData.divinityLevel;

            divinityIncreaseInputField.text = currentDivintyLevel.ToString();
        }, 1f);
    }

    private void ResetDivinityValues()
    {
        setDivinityLevel.onClick.RemoveAllListeners();
    }

    #endregion

    #region Spawn Time Config
    private void InitializeSpawnTimeConfig()
    {
        spawnMinValueInputField.text = spawnTimeConfig.MinSpawnTime.ToString();
        spawnMaxValueInputField.text = spawnTimeConfig.MaxSpawnTime.ToString();

        spawnMinValueInputField.onValueChanged.AddListener(OnSpawnMinValueChanged);
        spawnMaxValueInputField.onValueChanged.AddListener(OnSpawnMaxValueChanged);
    }

    private void OnSpawnMinValueChanged(string value)
    {
        if (float.TryParse(value, out float amount))
        {
            float newMinSpawnTime = amount;
            spawnTimeConfig.SetMinSpawnTime(newMinSpawnTime);
        }
    }

    private void OnSpawnMaxValueChanged(string value)
    {
        if (float.TryParse(value, out float amount))
        {
            float newMaxSpawnTime = amount;
            spawnTimeConfig.SetMaxSpawnTime(newMaxSpawnTime);
        }
    }

    private void ResetSpawnTimeConfig()
    {
        //spawnMinValueInputField.text
    }

    public void OpenTestSuit()
    {
        AdsManager.Instance.OpenTestSuit();
    }

    #endregion
}