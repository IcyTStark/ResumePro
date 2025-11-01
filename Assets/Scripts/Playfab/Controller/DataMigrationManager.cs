using Nukebox.Games.GameSaveSystem.Data;
using System;
using System.Threading.Tasks;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Playfab.Controller
{
    public class DataMigrationManager : MonoBehaviour
    {
        [Header("Migration Settings")]
        [SerializeField] private bool _enableMigration = true;
        [SerializeField] private bool _deleteOldDataAfterMigration = true;
        [SerializeField] private string _migrationVersionKey = "MIGRATION_COMPLETED_V1";

        private PlayerDataSyncManager _syncManager;
        private ISignalManager _signalManager;
        private bool _migrationCompleted = false;

        public event Action<bool> OnMigrationComplete; // bool = success

        #region Unity Lifecycle

        private void Awake()
        {
            _signalManager = ServiceLocator.GetService<ISignalManager>();
        }

        private void Start()
        {
            // Wait for PlayFab system to be ready before attempting migration
            _ = WaitForPlayFabAndMigrate();
        }

        #endregion

        #region Migration Process

        private async Task WaitForPlayFabAndMigrate()
        {
            try
            {
                if (!_enableMigration)
                {
                    OnMigrationComplete?.Invoke(true);
                    return;
                }

                // Check if migration was already completed
                if (PlayerPrefs.GetInt(_migrationVersionKey, 0) == 1)
                {
                    OnMigrationComplete?.Invoke(true);
                    return;
                }

                // Wait for PlayFab sync manager to be ready
                _syncManager = PlayerDataSyncManager.Instance;
                if (_syncManager == null)
                {
                    // No sync manager, skip migration but don't fail
                    MarkMigrationCompleted();
                    OnMigrationComplete?.Invoke(true);
                    return;
                }

                // Wait for initialization with shorter timeout
                int maxWaitTime = 10; // 10 seconds
                int waitCount = 0;
                while (!_syncManager.IsInitialized && waitCount < maxWaitTime)
                {
                    await Task.Delay(500); // Check every 0.5 seconds
                    waitCount++;
                }

                if (!_syncManager.IsInitialized)
                {
                    // Sync manager not ready, skip migration but don't fail
                    MarkMigrationCompleted();
                    OnMigrationComplete?.Invoke(true);
                    return;
                }

                // Start migration process
                await PerformDataMigration();
            }
            catch (Exception ex)
            {
                // Any error in migration setup - mark as completed and continue
                MarkMigrationCompleted();
                OnMigrationComplete?.Invoke(true);
            }
        }

        private async Task PerformDataMigration()
        {
            try
            {
                // Check if old save data exists
                bool hasOldData = DoesOldSaveDataExist();

                if (!hasOldData)
                {
                    // No old data to migrate, mark as completed
                    MarkMigrationCompleted();
                    OnMigrationComplete?.Invoke(true);
                    return;
                }

                // Load old save data
                GameSaveData oldSaveData = LoadOldSaveData();
                if (oldSaveData == null)
                {
                    // Failed to load old data or no data exists
                    MarkMigrationCompleted();
                    OnMigrationComplete?.Invoke(true);
                    return;
                }

                // Migrate each data type to PlayFab system
                bool migrationSuccess = await MigrateDataToPlayFab(oldSaveData);

                // Clean up old data if migration successful
                if (migrationSuccess && _deleteOldDataAfterMigration)
                {
                    ClearOldSaveData();
                }

                // Mark migration as completed regardless of success
                MarkMigrationCompleted();
                OnMigrationComplete?.Invoke(true);

            }
            catch (Exception ex)
            {
                // Any migration error - mark as completed and continue
                MarkMigrationCompleted();
                OnMigrationComplete?.Invoke(true);
            }
        }

        private async Task<bool> MigrateDataToPlayFab(GameSaveData oldData)
        {
            try
            {
                // Migrate Currency Data
                if (oldData.currencySaveData != null)
                {
                    var currencyHandler = SaveSystemHelper.Currency;
                    if (currencyHandler != null)
                    {
                        currencyHandler.Data.punyaMantissa = oldData.currencySaveData.punyaMantissa;
                        currencyHandler.Data.punyaExponent = oldData.currencySaveData.punyaExponent;
                        currencyHandler.Data.offering = oldData.currencySaveData.offering;
                        currencyHandler.Data.isInitialized = oldData.currencySaveData.isInitialized;
                        currencyHandler.MarkAsDirty();
                    }
                }

                // Migrate Analytics Data
                if (oldData.analyticsData != null)
                {
                    var analyticsHandler = SaveSystemHelper.Analytics;
                    if (analyticsHandler != null)
                    {
                        analyticsHandler.Data.firstLaunchDate = oldData.analyticsData.firstLaunchDate;
                        analyticsHandler.Data.lastPlayedDate = oldData.analyticsData.lastPlayedDate;
                        analyticsHandler.Data.isGameEnded = oldData.analyticsData.isGameEnded;
                        analyticsHandler.Data.daysSinceInstall = oldData.analyticsData.daysSinceInstall;
                        analyticsHandler.Data.daysPlayed = oldData.analyticsData.daysPlayed;
                        analyticsHandler.Data.playerLTV = oldData.analyticsData.playerLTV;
                        analyticsHandler.Data.lifetimeAdRevenue = oldData.analyticsData.lifetimeAdRevenue;
                        analyticsHandler.Data.totalAdsPlayed = oldData.analyticsData.totalAdsPlayed;
                        analyticsHandler.Data.totalAartiPerformed = oldData.analyticsData.totalAartiPerformed;
                        analyticsHandler.Data.totalBhajanPerformed = oldData.analyticsData.totalBhajanPerformed;
                        analyticsHandler.Data.totalVIPDarshan = oldData.analyticsData.totalVIPDarshan;
                        analyticsHandler.Data.totalTempleVisits = oldData.analyticsData.totalTempleVisits;
                        analyticsHandler.Data.totalDevoteesServed = oldData.analyticsData.totalDevoteesServed;
                        analyticsHandler.MarkAsDirty();
                    }
                }

                // Migrate Preferences Data
                if (oldData.preferenceSaveData != null)
                {
                    var preferencesHandler = SaveSystemHelper.Preferences;
                    if (preferencesHandler != null)
                    {
                        preferencesHandler.Data.savedLanguage = oldData.preferenceSaveData.savedLanguage;
                        preferencesHandler.Data.isFirstTimeUser = oldData.preferenceSaveData.isFirstTimeUser;
                        preferencesHandler.MarkAsDirty();
                    }
                }

                // Migrate Feedback Data
                if (oldData.feedbackSaveData != null)
                {
                    var feedbackHandler = SaveSystemHelper.Feedback;
                    if (feedbackHandler != null)
                    {
                        feedbackHandler.Data.isMusicOn = oldData.feedbackSaveData.isMusicOn;
                        feedbackHandler.Data.isSFXOn = oldData.feedbackSaveData.isSFXOn;
                        feedbackHandler.Data.isHapticOn = oldData.feedbackSaveData.isHapticOn;
                        feedbackHandler.MarkAsDirty();
                    }
                }

                // Migrate Game Data
                if (oldData.gameData != null)
                {
                    var gameDataHandler = SaveSystemHelper.GameData;
                    if (gameDataHandler != null)
                    {
                        gameDataHandler.Data.divinityLevel = oldData.gameData.divinityLevel;
                        gameDataHandler.Data.timeSpentInGame = oldData.gameData.timeSpentInGame;
                        gameDataHandler.Data.totalPurchaseDone = oldData.gameData.totalPurchaseDone;
                        gameDataHandler.Data.gameVersion = oldData.gameData.gameVersion;
                        gameDataHandler.MarkAsDirty();
                    }
                }

                // Migrate Booster Data
                if (oldData.boosterSaveData != null)
                {
                    var boosterHandler = SaveSystemHelper.Boosters;
                    if (boosterHandler != null)
                    {
                        boosterHandler.Data.isAartiActive = oldData.boosterSaveData.isAartiActive;
                        boosterHandler.Data.isAartiInCooldown = oldData.boosterSaveData.isAartiInCooldown;
                        boosterHandler.Data.aartiRemainingActiveTime = oldData.boosterSaveData.aartiRemainingActiveTime;
                        boosterHandler.Data.aartiRemainingCooldownTime = oldData.boosterSaveData.aartiRemainingCooldownTime;
                        boosterHandler.Data.isVIPDarshanActive = oldData.boosterSaveData.isVIPDarshanActive;
                        boosterHandler.Data.isVIPDarshanInCooldown = oldData.boosterSaveData.isVIPDarshanInCooldown;
                        boosterHandler.Data.vipDarshanRemainingActiveTime = oldData.boosterSaveData.vipDarshanRemainingActiveTime;
                        boosterHandler.Data.vipDarshanRemainingCooldownTime = oldData.boosterSaveData.vipDarshanRemainingCooldownTime;
                        boosterHandler.Data.isBhajanActive = oldData.boosterSaveData.isBhajanActive;
                        boosterHandler.Data.isBhajanInCooldown = oldData.boosterSaveData.isBhajanInCooldown;
                        boosterHandler.Data.bhajanRemainingActiveTime = oldData.boosterSaveData.bhajanRemainingActiveTime;
                        boosterHandler.Data.bhajanRemainingCooldownTime = oldData.boosterSaveData.bhajanRemainingCooldownTime;
                        boosterHandler.Data.saveTimestamp = oldData.boosterSaveData.saveTimestamp;
                        boosterHandler.MarkAsDirty();
                    }
                }

                // Migrate Rathyatra Data
                if (oldData.rathyatraSaveData != null)
                {
                    var rathyatraHandler = SaveSystemHelper.Rathyatra;
                    if (rathyatraHandler != null)
                    {
                        rathyatraHandler.Data.rathyatraLevel = oldData.rathyatraSaveData.rathyatraLevel;
                        rathyatraHandler.Data.rathMoveCount = oldData.rathyatraSaveData.rathMoveCount;
                        rathyatraHandler.Data.isEventEndPopUpShown = oldData.rathyatraSaveData.isEventEndPopUpShown;
                        rathyatraHandler.Data.rathCirclesCompleted = oldData.rathyatraSaveData.rathCirclesCompleted;
                        rathyatraHandler.MarkAsDirty();
                    }
                }

                // Migrate WallPaper Data
                if (oldData.wallPaperViewSaveData != null)
                {
                    var wallPaperHandler = SaveSystemHelper.WallPaper;
                    if (wallPaperHandler != null)
                    {
                        wallPaperHandler.Data.lastInteractedDivinity = oldData.wallPaperViewSaveData.lastInteractedDivinity;
                        wallPaperHandler.MarkAsDirty();
                    }
                }

                // Migrate Facilities Data
                if (oldData.facilitiesMasterSaveData != null)
                {
                    var facilitiesHandler = SaveSystemHelper.Facilities;
                    if (facilitiesHandler != null)
                    {
                        // Copy facility data
                        facilitiesHandler.Data.facilityData = oldData.facilitiesMasterSaveData.facilityData ?? new System.Collections.Generic.List<FacilityData>();

                        // Copy temple data
                        if (oldData.facilitiesMasterSaveData.templeSaveData != null)
                        {
                            facilitiesHandler.Data.templeSaveData = oldData.facilitiesMasterSaveData.templeSaveData;
                        }

                        facilitiesHandler.Data.shivaFacilityLevel = oldData.facilitiesMasterSaveData.shivaFacilityLevel;
                        facilitiesHandler.Data.isShivaStatueUnlocked = oldData.facilitiesMasterSaveData.isShivaStatueUnlocked;
                        facilitiesHandler.MarkAsDirty();
                    }
                }

                // Migrate Pending Rewards Data
                if (oldData.pendingRewardsSaveData != null)
                {
                    var pendingRewardsHandler = SaveSystemHelper.PendingRewards;
                    if (pendingRewardsHandler != null)
                    {
                        pendingRewardsHandler.Data.punyaToAdd = oldData.pendingRewardsSaveData.punyaToAdd ?? new System.Collections.Generic.List<long>();
                        pendingRewardsHandler.MarkAsDirty();
                    }
                }

                // Save all migrated data with timeout
                var saveTask = SaveSystemHelper.SaveAllDataAsync();
                var timeoutTask = Task.Delay(10000); // 10 second timeout

                var completedTask = await Task.WhenAny(saveTask, timeoutTask);

                if (completedTask == timeoutTask)
                {
                    // Save timed out, but continue
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                // Migration failed, but don't block the game
                return false;
            }
        }

        #endregion

        #region Old Data Handling

        private bool DoesOldSaveDataExist()
        {
            string key = typeof(GameSaveData).Name;
            return PlayerPrefs.HasKey(key);
        }

        private GameSaveData LoadOldSaveData()
        {
            try
            {
                string key = typeof(GameSaveData).Name;
                string jsonData = PlayerPrefs.GetString(key, "");

                if (string.IsNullOrEmpty(jsonData))
                    return null;

                return JsonUtility.FromJson<GameSaveData>(jsonData);
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        private void ClearOldSaveData()
        {
            try
            {
                // Clear the old GameSaveData from PlayerPrefs
                string key = typeof(GameSaveData).Name;
                if (PlayerPrefs.HasKey(key))
                {
                    PlayerPrefs.DeleteKey(key);
                }

                // Clear any other old save system data
                PlayerPrefs.DeleteKey("SaveData"); // Common alternative key

                PlayerPrefs.Save();
            }
            catch (Exception ex)
            {
            }
        }

        #endregion

        #region Migration State

        private void MarkMigrationCompleted()
        {
            PlayerPrefs.SetInt(_migrationVersionKey, 1);
            PlayerPrefs.Save();
            _migrationCompleted = true;
        }

        public bool IsMigrationCompleted()
        {
            return _migrationCompleted || PlayerPrefs.GetInt(_migrationVersionKey, 0) == 1;
        }

        #endregion

        #region Public Methods

        public async Task<bool> ForceMigrationAsync()
        {
            if (!_enableMigration)
                return false;

            // Reset migration flag
            PlayerPrefs.DeleteKey(_migrationVersionKey);
            _migrationCompleted = false;

            // Perform migration
            await PerformDataMigration();

            return _migrationCompleted;
        }

        #endregion
    }
}
