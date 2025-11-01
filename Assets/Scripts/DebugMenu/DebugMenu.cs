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
using System.IO;

using Utils.Signals;
using Nukebox.Games.StaticCoroutineScheduler;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.CustomYieldInstructions;
using nukebox.games.RateUs;
using Firebase;
using Nukebox.Games.GameSaveSystem.Data;
using PlayFab;

public class DebugMenu : MonoBehaviour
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

    [BoxGroup("Booster: ")][SerializeField] private TMP_InputField aarti;
    [BoxGroup("Booster: ")][SerializeField] private TMP_InputField aartiCooldown;
    [BoxGroup("Booster: ")][SerializeField] private TMP_InputField bhajan;
    [BoxGroup("Booster: ")][SerializeField] private TMP_InputField bhajanCooldown;
    [BoxGroup("Booster: ")][SerializeField] private TMP_InputField vip;
    [BoxGroup("Booster: ")][SerializeField] private TMP_InputField vipCooldown;
    [BoxGroup("Booster: ")][SerializeField] private Button updateBoosterValues;
    [SerializeField] private GameObject graphy;
    [BoxGroup("Copy ID")][SerializeField] private Button copyID;

    [SerializeField] private Button inAppReviewBtn;
#if UNITY_ANDROID
    private InAppReviewManager reviewManager;
#endif
    [SerializeField] private Button adsToggle;
    [SerializeField] private TextMeshProUGUI AdButtonText;

    [SerializeField] private Button skipMissionToggle;
    [SerializeField] private TextMeshProUGUI skipMissionText;

    [SerializeField] private TextMeshProUGUI punyaPerSecond;
    [SerializeField] private TextMeshProUGUI devoteesPerSecondText;
    [SerializeField] private TextMeshProUGUI totalTimeSpentInGame;
    [SerializeField] private TextMeshProUGUI totalDevoteesServedText;
    [SerializeField] private TextMeshProUGUI totalAdWatchCount;
    [SerializeField] private TextMeshProUGUI totalAratiCount;
    [SerializeField] private TextMeshProUGUI totalBhajanCount;
    [SerializeField] private TextMeshProUGUI totalVipCount;
    [SerializeField] private TextMeshProUGUI totalTempleVisitCount;
    [SerializeField] private TextMeshProUGUI totalDevoteesServedCount;

    // Firebase Environment Display
    [BoxGroup("Firebase Environment")][SerializeField] private TextMeshProUGUI firebaseEnvironmentText;
    [BoxGroup("Playfab Environment")][SerializeField] private TextMeshProUGUI playfabEnvironmentText;

    public static string fcmToken;

    private FacilityManager facilityManager;
    private DevoteeSpawnManager devoteeSpawnManager;

    public static bool skipMissionOnClick = false;

    // Add these fields to the DebugMenu class (around line 60, with other TextMeshProUGUI fields)
    [SerializeField] private TextMeshProUGUI activeDevoteesText;
    [SerializeField] private TextMeshProUGUI averageDevoteeLifetimeText;
    [SerializeField] private TextMeshProUGUI totalDevoteesProcessedText;

    [SerializeField] private TextMeshProUGUI spawnRateText;
    [SerializeField] private TextMeshProUGUI despawnRateText;
    [SerializeField] private TextMeshProUGUI ratioText;
    [SerializeField] private TextMeshProUGUI systemStatusText;

    // Add a button to reset devotee analytics (around line 50, with other buttons)
    [SerializeField] private Button resetDevoteeAnalyticsButton;

    // Firebase Configuration Classes (for runtime use)
    [System.Serializable]
    public class FirebaseConfig
    {
        public ProjectInfo project_info;

        [System.Serializable]
        public class ProjectInfo
        {
            public string project_number;
            public string project_id;
            public string storage_bucket;
        }
    }

    // Firebase config paths - these should match your actual project structure
    private const string TARGET_CONFIG_PATH = "google-services"; // StreamingAssets path without extension
    private const string SANDBOX_PROJECT_ID = "mahadevtemplesandbox";
    private const string PRODUCTION_PROJECT_ID = "temple-tycoon";

    private void Awake()
    {
        ServiceLocator.RegisterService(this);
    }

    private void OnEnable()
    {
        Initialize();
        StartCoroutine(UpdatePunyaPerSecondRoutine());
        adsToggle.onClick.AddListener(OnAdsToggleClicked);
        skipMissionToggle.onClick.AddListener(OnMissionSkipClicked);
        inAppReviewBtn.onClick.AddListener(OnInAppReviewBtnClicked);
        UpdateFirebaseEnvironmentDisplay();
        UpdatePlayFabEnvironmentDebug();
    }

    private void OnDisable()
    {
        ResetValues();
        StopCoroutine(UpdatePunyaPerSecondRoutine());
        adsToggle.onClick.RemoveListener(OnAdsToggleClicked);
        skipMissionToggle.onClick.RemoveListener(OnMissionSkipClicked);
        inAppReviewBtn.onClick.RemoveListener(OnInAppReviewBtnClicked);
    }

    public static bool testingAds = false;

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

    public bool isGraphyOn = false;

    public void ToggleGraphy()
    {
        isGraphyOn = !isGraphyOn;
        graphy.SetActive(isGraphyOn);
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
        InitializeDevoteeAnalytics();
        //  InitializeSpawnTimeConfig();
    }

    private void InitializeDevoteeAnalytics()
    {
        if (resetDevoteeAnalyticsButton != null)
        {
            resetDevoteeAnalyticsButton.onClick.AddListener(ResetDevoteeAnalytics);
        }
    }

    private void ResetDevoteeAnalytics()
    {
        DevoteeAnalytics.ResetAnalytics();
        Debug.Log("Devotee analytics reset");
    }

    private void ResetDevoteeAnalyticsValues()
    {
        if (resetDevoteeAnalyticsButton != null)
        {
            resetDevoteeAnalyticsButton.onClick.RemoveAllListeners();
        }
    }

    private void ResetValues()
    {
        ResetCurrency();
        ResetDivinityValues();
        ResetBoosterValues();
        ResetDevoteeAnalyticsValues();
        //ResetSpawnTimeConfig();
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

    #region Firebase Environment
    private void UpdateFirebaseEnvironmentDisplay()
    {
        if (firebaseEnvironmentText != null)
        {
            string environment = GetCurrentFirebaseEnvironment();

            // Set color based on environment
            switch (environment)
            {
                case "Sandbox":
                    firebaseEnvironmentText.color = Color.cyan;
                    firebaseEnvironmentText.text = $"Firebase Environment: {environment}";
                    break;
                case "Production":
                    firebaseEnvironmentText.color = Color.red;
                    firebaseEnvironmentText.text = $"Firebase Environment: {environment}";
                    break;
                case "Unknown":
                    firebaseEnvironmentText.color = Color.yellow;
                    firebaseEnvironmentText.text = $"Firebase Environment: {environment}";
                    break;
                case "No Config":
                case "Error":
                    firebaseEnvironmentText.color = Color.gray;
                    firebaseEnvironmentText.text = $"Firebase Environment: {environment}";
                    break;
                default:
                    firebaseEnvironmentText.color = Color.white;
                    firebaseEnvironmentText.text = $"Firebase Environment: {environment}";
                    break;
            }
        }
    }

    private void UpdatePlayFabEnvironmentDebug()
    {
        string environment = PlayFabSettings.TitleId;
        playfabEnvironmentText.text = $"<color=cyan>[PlayFab Environment: {environment}]</color>";
    }

    private string GetCurrentFirebaseEnvironment()
    {
        try
        {
            // Check if Firebase is initialized using standard Firebase API
            if (Firebase.FirebaseApp.DefaultInstance != null)
            {
                // Get project ID directly from Firebase
                string projectId = Firebase.FirebaseApp.DefaultInstance.Options.ProjectId;

                if (string.IsNullOrEmpty(projectId))
                {
                    Debug.LogWarning("Firebase is initialized but project ID is null or empty");
                    return "Error";
                }

                Debug.Log($"Firebase project ID detected: {projectId}");

                // Check against known project IDs
                if (projectId == SANDBOX_PROJECT_ID)
                {
                    return "Sandbox";
                }
                else if (projectId == PRODUCTION_PROJECT_ID)
                {
                    return "Production";
                }
                else
                {
                    Debug.LogWarning($"Unknown Firebase project ID: {projectId}");
                    return "Unknown";
                }
            }
            else
            {
                Debug.Log("Firebase is not yet initialized");
                return "Not Initialized";
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error getting Firebase environment: {ex.Message}");
            return "Error";
        }
    }
    #endregion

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

        if (currentDivintyLevel >= 8) //Restrict Clicking Above 8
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

    private float totalDevoteesServed = 0f;

    private IEnumerator UpdatePunyaPerSecondRoutine()
    {

        while (true)
        {
            try
            {
                var data = SaveSystemHelper.GameData.Data;
                facilityManager ??= FindFirstObjectByType<FacilityManager>();
                devoteeSpawnManager ??= FindFirstObjectByType<DevoteeSpawnManager>();

                if (facilityManager != null && devoteeSpawnManager != null)
                {
                    if (activeDevoteesText != null)
                        activeDevoteesText.text = $"Active Devotees: {DevoteeAnalytics.GetActiveDevoteeCount()}";

                    if (averageDevoteeLifetimeText != null)
                    {
                        float avgLifetime = DevoteeAnalytics.GetAverageLifetime();
                        averageDevoteeLifetimeText.text = $"Avg Devotee Lifetime: {avgLifetime:F1}s ({(avgLifetime / 60f):F1}m)";
                    }

                    if (totalDevoteesProcessedText != null)
                        totalDevoteesProcessedText.text = $"Total Devotees Processed: {DevoteeAnalytics.GetTotalDevoteesProcessed()}";

                    if (spawnRateText != null)
                    {
                        float spawnRate = DevoteeAnalytics.GetSpawnRate();
                        spawnRateText.text = $"Spawn Rate: {spawnRate:F2}/s ({(spawnRate * 60f):F1}/min)";
                    }

                    if (despawnRateText != null)
                    {
                        float despawnRate = DevoteeAnalytics.GetDespawnRate();
                        despawnRateText.text = $"Despawn Rate: {despawnRate:F2}/s ({(despawnRate * 60f):F1}/min)";
                    }

                    if (ratioText != null)
                    {
                        float ratio = DevoteeAnalytics.GetSpawnDespawnRatio();
                        string ratioStr = float.IsPositiveInfinity(ratio) ? "∞" : ratio.ToString("F2");
                        ratioText.text = $"Ratio (Out/In): {ratioStr}";
                    }

                    if (systemStatusText != null)
                    {
                        string status = DevoteeAnalytics.GetRateStatus();
                        Color statusColor = status switch
                        {
                            "EFFICIENT" => Color.green,
                            "BALANCED" => Color.yellow,
                            "SLOW" => new Color(1f, 0.5f, 0f), // Orange
                            "CONGESTED" => Color.red,
                            "DRAINING" => Color.cyan,
                            _ => Color.white
                        };

                        systemStatusText.text = $"System Status: {status}";
                        systemStatusText.color = statusColor;
                    }


                    float spawnTime = (devoteeSpawnManager.DevoteeSpawnTime.MinSpawnTime +
                                       devoteeSpawnManager.DevoteeSpawnTime.MaxSpawnTime) / 2f;

                    float totalServeTime = 0f;
                    float totalPunya = 0f;
                    float totalDevoteesPerSecond = 0f;

                    foreach (var facility in facilityManager.AvailableFacilities)
                    {
                        totalServeTime += facility.ServeTime;
                        totalPunya += facility.punyaPerDevoteeServed;

                        if (facility.ServeTime > 0)
                        {
                            totalDevoteesPerSecond += 1f / facility.ServeTime;
                        }
                    }

                    totalDevoteesServed += totalDevoteesPerSecond * Time.deltaTime;

                    float totalTime = spawnTime + totalServeTime;
                    float punyaPerSecond = totalPunya / totalTime;

                    if (this.punyaPerSecond != null)
                        this.punyaPerSecond.text = $"Punya/sec: {punyaPerSecond:F3}";

                    if (devoteesPerSecondText != null)
                        devoteesPerSecondText.text = $"Devotees Served/sec: {totalDevoteesPerSecond:F2}";

                    if (totalDevoteesServedText != null)
                        totalDevoteesServedText.text = $"Total Devotees Served: {totalDevoteesServed}";

                    if (totalTimeSpentInGame != null)
                    {
                        double seconds = data.timeSpentInGame;
                        TimeSpan time = TimeSpan.FromSeconds(seconds);
                        totalTimeSpentInGame.text = $"Time Spent: {time:hh\\:mm\\:ss}";
                    }

                }
                var analyticsData = SaveSystemHelper.Analytics.Data;
                totalAdWatchCount.text = $"Total Reward Ads Watched: {analyticsData.totalAdsPlayed.ToString() ?? ""}";
                totalAratiCount.text = $"Total Arati Performed: {analyticsData.totalAartiPerformed.ToString() ?? ""}";
                totalBhajanCount.text = $"Total Bhajan Performed: {analyticsData.totalBhajanPerformed.ToString() ?? ""}";
                totalVipCount.text = $"Total Vip Ads Watched: {analyticsData?.totalVIPDarshan.ToString() ?? ""}";
                totalTempleVisitCount.text = $"Total Temple Visits: {analyticsData?.totalTempleVisits.ToString() ?? ""}";
                totalDevoteesServedCount.text = $"Total Devotees Served: {analyticsData?.totalDevoteesServed.ToString() ?? ""}";

                // Update Firebase environment display (optional - only if you want it to update periodically)
                // UpdateFirebaseEnvironmentDisplay();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
            yield return YieldInstructionPool.WaitForSecondsPooled(2);
        }

    }

    public void OpenTestSuit()
    {
        AdsManager.Instance.OpenTestSuit();
    }

    #endregion

    public void CopyIds()
    {
        GUIUtility.systemCopyBuffer = fcmToken;
    }
}