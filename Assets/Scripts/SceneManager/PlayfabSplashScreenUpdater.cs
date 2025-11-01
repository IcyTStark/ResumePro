using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Collections;
using Nukebox.Games.Playfab.Controller;
using Nukebox.Games.Playfab.Model;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using UnityEngine.SceneManagement;
using Utils.ServiceLocator;
using Utils.Signals;
using Nukebox.Games.Playfab.Interface;
using Nukebox.Games.Core;
using AddressableManagement; // Add this for AddressableManager
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Facility.DonationBox;

namespace Nukebox.Games.SceneManagers
{
    public class PlayfabSplashScreenUpdater : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private string _nextSceneName = "MainMenu";
        [SerializeField] private float _minimumSplashTime = 2f;
        [SerializeField] private float _maxWaitTime = 60f;
        [SerializeField] private bool _allowOfflineMode = true;
        [SerializeField] private float _stepTimeout = 15f;

        [Header("Addressable Settings")]
        [SerializeField] private bool _enableCriticalBundleLoading = true;
        [SerializeField] private float _criticalBundleTimeout = 20f;

        [Header("Loading Steps")]
        [SerializeField]
        private List<LoadStepData> _loadSteps = new List<LoadStepData>
        {
            new LoadStepData { loadStepKey = "managers_init", isComplete = false },
            new LoadStepData { loadStepKey = "playfab_auth", isComplete = false },
            new LoadStepData { loadStepKey = "data_loading", isComplete = false },
            new LoadStepData { loadStepKey = "critical_bundles", isComplete = false }, // NEW STEP
            new LoadStepData { loadStepKey = "final_sync", isComplete = false },
            new LoadStepData { loadStepKey = "game_ready", isComplete = false }
        };

        private ISignalManager _signalManager;
        private AuthIntegration _authIntegration;
        private PlayerDataSyncManager _syncManager;
        private PlayFabAuthManager _authManager;
        private DataMigrationManager _migrationManager;
        private AddressableManager _addressableManager; // NEW: Reference to AddressableManager

        private bool _isInitialized = false;
        private bool _authenticationComplete = false;
        private bool _dataLoadComplete = false;
        private bool _migrationComplete = false;
        private bool _criticalBundlesComplete = false; // NEW: Track critical bundle loading
        private bool _hasError = false;
        private string _errorMessage = "";
        private DateTime _startTime;
        private bool _isLoadingSequenceStarted = false;
        private bool _isOfflineMode = false;

        private HashSet<string> _loadedChunks = new HashSet<string>();
        private bool _chunksInitialized = false;
        private int _expectedChunkCount = 0;

        public event Action OnLoadingComplete;
        public event Action<string> OnLoadingFailed;

        #region Unity Lifecycle

        private void Awake()
        {
            _signalManager = ServiceLocator.GetService<ISignalManager>();
        }

        private void Start()
        {
            _startTime = DateTime.UtcNow;
            FireLoadStepSignal("splash_started");
            try
            {
                StartCoroutine(StartLoadingSequenceCoroutine());
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SplashScreenController] Loading sequence failed: {ex.Message}");
                HandleLoadingError($"Loading failed: {ex.Message}");
            }
        }

        private void OnDestroy()
        {
            CleanupEventSubscriptions();
        }

        #endregion

        #region Loading Sequence

        private IEnumerator StartLoadingSequenceCoroutine()
        {
            if (_isLoadingSequenceStarted)
                yield break;

            _isLoadingSequenceStarted = true;

            // Check if we're offline first
            CheckOfflineStatus();

            // Step 1: Initialize managers and services
            yield return StartCoroutine(InitializeManagersCoroutine());
            if (_hasError) yield break;
            CompleteLoadStep("managers_init");

            // Step 2: Wait for authentication
            yield return StartCoroutine(WaitForAuthenticationCoroutine());
            if (_hasError && !_allowOfflineMode) yield break;
            CompleteLoadStep("playfab_auth");

            // Step 3: Handle data migration if needed
            yield return StartCoroutine(WaitForDataMigrationCoroutine());
            if (_hasError) yield break;

            // Step 4: Wait for data loading
            yield return StartCoroutine(WaitForDataLoadingCoroutine());
            if (_hasError) yield break;
            CompleteLoadStep("data_loading");

            // Step 5: Load critical bundles (NEW STEP)
            if (_enableCriticalBundleLoading)
            {
                yield return StartCoroutine(WaitForCriticalBundleLoadingCoroutine());
                if (_hasError) yield break;
            }
            else
            {
                Debug.Log("[SplashScreenController] Critical bundle loading disabled - skipping");
                _criticalBundlesComplete = true;
            }
            CompleteLoadStep("critical_bundles");

            // Step 6: Final sync
            yield return StartCoroutine(WaitForFinalSyncCoroutine());
            CompleteLoadStep("final_sync");

            // Step 7: Complete loading
            yield return StartCoroutine(CompleteLoadingCoroutine());
            CompleteLoadStep("game_ready");
        }

        private void CheckOfflineStatus()
        {
            _isOfflineMode = Application.internetReachability == NetworkReachability.NotReachable;

            if (_isOfflineMode)
            {
                Debug.Log("[SplashScreenController] Offline mode detected - will skip PlayFab and use local data");
                FireLoadStepSignal("offline_detected");
            }
            else
            {
                Debug.Log("[SplashScreenController] Online mode detected - will attempt PlayFab connection");
                FireLoadStepSignal("online_detected");
            }
        }

        private IEnumerator InitializeManagersCoroutine()
        {
            Debug.Log("[SplashScreenController] Initializing managers...");
            FireLoadStepSignal("initializing_managers");

            // Find required components
            _authIntegration = FindFirstObjectByType<AuthIntegration>();
            _migrationManager = FindFirstObjectByType<DataMigrationManager>();
            _addressableManager = AddressableManager.Instance;

            if (_authIntegration == null)
            {
                HandleLoadingError("AuthIntegration component not found");
                yield break;
            }

            // AddressableManager is optional for backward compatibility
            if (_addressableManager == null)
            {
                Debug.LogWarning("[SplashScreenController] AddressableManager not found - critical bundle loading will be skipped");
                _enableCriticalBundleLoading = false;
            }

            // Get singleton instances
            _authManager = PlayFabAuthManager.Instance;
            _syncManager = PlayerDataSyncManager.Instance;

            if (_authManager == null)
            {
                HandleLoadingError("PlayFabAuthManager not found");
                yield break;
            }

            if (_syncManager == null)
            {
                HandleLoadingError("PlayerDataSyncManager not found");
                yield break;
            }

            // Initialize LocalStorage first
            FireLoadStepSignal("initializing_storage");
            LocalStorageService.Initialize();
            yield return null;

            // Register data chunks before any other operations
            yield return StartCoroutine(RegisterDataChunksCoroutine());

            // Setup event subscriptions
            SetupEventSubscriptions();

            // Initialize AuthIntegration with timeout
            if (!_authIntegration.IsInitialized)
            {
                FireLoadStepSignal("initializing_auth_integration");

                bool authIntegrationReady = false;
                var authInitTask = _authIntegration.InitializeAuthenticationAsync();

                float startTime = Time.time;
                while (!authInitTask.IsCompleted && (Time.time - startTime) < _stepTimeout)
                {
                    yield return new WaitForSeconds(0.1f);
                }

                if (authInitTask.IsCompleted)
                {
                    authIntegrationReady = authInitTask.Result;
                }

                if (!authIntegrationReady)
                {
                    if (_allowOfflineMode)
                    {
                        Debug.LogWarning("[SplashScreenController] AuthIntegration failed to initialize - proceeding offline");
                        _isOfflineMode = true;
                        FireLoadStepSignal("auth_integration_failed_offline");
                    }
                    else
                    {
                        HandleLoadingError("Failed to initialize authentication system");
                        yield break;
                    }
                }
                else
                {
                    FireLoadStepSignal("auth_integration_ready");
                }
            }

            var id = PlayerPrefs.GetString("CurrentPlayFabId", string.Empty);
            if (!string.IsNullOrEmpty(id))
                AnalyticsManager.Instance.SetUserId(id);

            _isInitialized = true;
            Debug.Log("[SplashScreenController] Managers initialized successfully");
        }

        private IEnumerator RegisterDataChunksCoroutine()
        {
            if (_syncManager == null)
                yield break;

            var status = _syncManager.GetSyncStatus();
            if (status.Count > 0)
            {
                Debug.Log($"[SplashScreenController] {status.Count} chunks already registered");
                _expectedChunkCount = status.Count;
                yield break;
            }

            Debug.Log("[SplashScreenController] Registering data chunks...");
            FireLoadStepSignal("registering_data_chunks");

            // Register all data chunks
            var chunks = new ISyncableDataChunk[]
            {
                new FacilitiesMasterSaveDataHandler(),
                new MissionProgressSaveHandler(),
                new CurrencySaveDataHandler(),
                new GameDataHandler(),
                new AnalyticsDataSaveHandler(),
                new BoosterSaveDataHandler(),
                new FeedbackSaveDataHandler(),
                new PendingRewardsSaveDataHandler(),
                new PreferenceSaveDataHandler(),
                new RathyatraSaveDataHandler(),
                new WallPaperViewSaveDataHandler(),
                new DoubleMultiplierSaveDataHandler(),
                new FTUEProgressDataHandler(),
                new DonationBoxProgressDataHandler(),
                new KarthikeyaSaveDataHandler()
            };

            foreach (var chunk in chunks)
            {
                _syncManager.RegisterDataChunk(chunk);
                yield return null; // Spread across frames
            }

            _expectedChunkCount = chunks.Length;
            _chunksInitialized = true;

            Debug.Log($"[SplashScreenController] Registered {chunks.Length} data chunks successfully");
            FireLoadStepSignal($"registered_{chunks.Length}_chunks");
        }

        private IEnumerator WaitForAuthenticationCoroutine()
        {
            Debug.Log("[SplashScreenController] Waiting for authentication...");
            FireLoadStepSignal("starting_authentication");

            // If offline, skip authentication immediately
            if (_isOfflineMode)
            {
                Debug.Log("[SplashScreenController] Offline mode - skipping authentication");
                FireLoadStepSignal("offline_mode");
                _authenticationComplete = true;
                yield break;
            }

            // Online mode - wait for authentication with proper timeout
            FireLoadStepSignal("connecting_playfab");

            float startTime = Time.time;
            bool connectionFailed = false;

            while ((Time.time - startTime) < _stepTimeout && !_authenticationComplete && !_hasError && !connectionFailed)
            {
                // Check if AuthIntegration has completed its authentication
                if (_authIntegration != null && _authIntegration.IsAuthCompleted)
                {
                    _authenticationComplete = true;

                    if (_authIntegration.IsAuthenticated)
                    {
                        FireLoadStepSignal("authentication_success");
                        Debug.Log("[SplashScreenController] Authentication successful");
                    }
                    else
                    {
                        FireLoadStepSignal("authentication_failed");
                        Debug.Log("[SplashScreenController] Authentication failed - will proceed offline");
                        _isOfflineMode = true;
                    }
                    break;
                }

                // Check connection state
                if (_syncManager != null)
                {
                    if (_syncManager.IsConnected)
                    {
                        FireLoadStepSignal("playfab_connected");
                    }
                    else if (!_syncManager.IsReady && Time.time - startTime > 5f)
                    {
                        // Connection taking too long
                        Debug.LogWarning("[SplashScreenController] PlayFab connection timeout - switching to offline mode");
                        _isOfflineMode = true;
                        connectionFailed = true;
                        FireLoadStepSignal("connection_timeout_offline");
                    }
                }

                yield return new WaitForSeconds(0.1f);
            }

            if (_hasError)
            {
                yield break;
            }

            if (!_authenticationComplete)
            {
                // Authentication timeout - proceed offline if allowed
                if (_allowOfflineMode)
                {
                    Debug.Log("[SplashScreenController] Authentication timeout - proceeding offline");
                    _isOfflineMode = true;
                    FireLoadStepSignal("auth_timeout_offline");
                    _authenticationComplete = true;
                }
                else
                {
                    HandleLoadingError("Authentication timeout");
                    yield break;
                }
            }

            Debug.Log($"[SplashScreenController] Authentication phase completed - Mode: {(_isOfflineMode ? "Offline" : "Online")}");
        }

        private IEnumerator WaitForDataMigrationCoroutine()
        {
            if (_migrationManager == null)
            {
                _migrationComplete = true;
                yield break;
            }

            Debug.Log("[SplashScreenController] Waiting for data migration...");
            FireLoadStepSignal("checking_migration");

            // Check if migration is already completed
            if (_migrationManager.IsMigrationCompleted())
            {
                Debug.Log("[SplashScreenController] Migration already completed");
                _migrationComplete = true;
                FireLoadStepSignal("migration_already_complete");
                yield break;
            }

            // Wait for migration to complete
            bool migrationFinished = false;
            _migrationManager.OnMigrationComplete += (success) =>
            {
                migrationFinished = true;
                _migrationComplete = true;
                FireLoadStepSignal(success ? "migration_success" : "migration_failed");
            };

            float startTime = Time.time;
            while (!migrationFinished && (Time.time - startTime) < _stepTimeout)
            {
                yield return new WaitForSeconds(0.1f);
            }

            if (!migrationFinished)
            {
                Debug.LogWarning("[SplashScreenController] Migration timeout - proceeding anyway");
                _migrationComplete = true;
                FireLoadStepSignal("migration_timeout");
            }

            Debug.Log("[SplashScreenController] Migration phase completed");
        }

        private IEnumerator WaitForDataLoadingCoroutine()
        {
            Debug.Log("[SplashScreenController] Starting data loading...");
            FireLoadStepSignal("loading_player_data");

            _loadedChunks.Clear();

            // If offline, load local data immediately
            if (_isOfflineMode)
            {
                Debug.Log("[SplashScreenController] Offline mode - loading local data only");
                FireLoadStepSignal("loading_local_data");
                yield return StartCoroutine(LoadLocalDataOnlyCoroutine());
                _dataLoadComplete = true;
                Debug.Log("[SplashScreenController] Local data loading completed");
                yield break;
            }

            // Online mode - try cloud data first
            Debug.Log("[SplashScreenController] Online mode - attempting cloud data loading");
            FireLoadStepSignal("loading_cloud_data");

            if (_syncManager != null && _chunksInitialized)
            {
                // Start loading all chunks
                yield return StartCoroutine(_syncManager.LoadAllChunksCoroutine());

                // Wait for loading to complete with progress tracking
                float timeout = _stepTimeout;
                float startTime = Time.time;
                int lastLoadedCount = 0;

                while ((Time.time - startTime) < timeout && !_dataLoadComplete && !_hasError)
                {
                    // Check if connection was lost
                    if (!_syncManager.IsConnected && !_isOfflineMode)
                    {
                        Debug.Log("[SplashScreenController] Connection lost during loading - switching to local data");
                        _isOfflineMode = true;
                        yield return StartCoroutine(LoadLocalDataOnlyCoroutine());
                        _dataLoadComplete = true;
                        yield break;
                    }

                    // Progress feedback
                    if (_loadedChunks.Count != lastLoadedCount)
                    {
                        lastLoadedCount = _loadedChunks.Count;
                        FireLoadStepSignal($"loaded_{lastLoadedCount}_of_{_expectedChunkCount}");

                        // Check if we've loaded enough chunks to proceed
                        if (_expectedChunkCount > 0 && _loadedChunks.Count >= _expectedChunkCount * 0.8f)
                        {
                            Debug.Log($"[SplashScreenController] Loaded {_loadedChunks.Count}/{_expectedChunkCount} chunks - proceeding");
                            _dataLoadComplete = true;
                            break;
                        }
                    }

                    // If we have some data and enough time has passed, proceed
                    if (_loadedChunks.Count > 0 && (Time.time - startTime) > 8f)
                    {
                        Debug.Log($"[SplashScreenController] Proceeding with {_loadedChunks.Count} chunks loaded after timeout");
                        _dataLoadComplete = true;
                        break;
                    }

                    yield return new WaitForSeconds(0.1f);
                }
            }

            if (!_dataLoadComplete)
            {
                Debug.LogWarning("[SplashScreenController] Data loading timeout - proceeding anyway");
                _dataLoadComplete = true;
                FireLoadStepSignal("data_loading_timeout");
            }

            Debug.Log($"[SplashScreenController] Data loading phase completed - Loaded {_loadedChunks.Count} chunks");
        }

        // NEW METHOD: Critical Bundle Loading
        private IEnumerator WaitForCriticalBundleLoadingCoroutine()
        {
            Debug.Log("[SplashScreenController] Starting critical bundle loading...");
            FireLoadStepSignal("loading_critical_bundles");

            if (_addressableManager == null)
            {
                Debug.LogWarning("[SplashScreenController] AddressableManager not available - skipping critical bundles");
                _criticalBundlesComplete = true;
                FireLoadStepSignal("critical_bundles_skipped_no_manager");
                yield break;
            }
            _addressableManager.Init();
            // Wait for AddressableManager to initialize first
            float initStartTime = Time.time;
            while (!_addressableManager.IsInitialized && (Time.time - initStartTime) < _criticalBundleTimeout)
            {
                yield return new WaitForSeconds(0.1f);

                // Fire progress signals
                float initProgress = (Time.time - initStartTime) / _criticalBundleTimeout;
                if (initProgress > 0.2f && initProgress < 0.9f)
                {
                    //FireLoadStepSignal("addressable_initializing");
                }
            }

            if (!_addressableManager.IsInitialized)
            {
                Debug.LogWarning("[SplashScreenController] AddressableManager initialization timeout - proceeding anyway");
                _criticalBundlesComplete = true;
                FireLoadStepSignal("critical_bundles_init_timeout");
                yield break;
            }


            // Check if critical assets are already ready (from cache)
            if (_addressableManager.AreCriticalAssetsReady)
            {
                Debug.Log("[SplashScreenController] Critical assets already ready from cache");
                _criticalBundlesComplete = true;
                FireLoadStepSignal("critical_bundles_ready");
                yield break;
            }

            // Wait for critical assets to be ready
            Debug.Log("[SplashScreenController] Waiting for critical assets to be ready...");

            // Subscribe to critical assets ready event
            bool criticalAssetsReady = false;
            System.Action onCriticalAssetsReady = () =>
            {
                criticalAssetsReady = true;
                Debug.Log("[SplashScreenController] Critical assets ready event received");
            };

            _addressableManager.OnCriticalAssetsReady += onCriticalAssetsReady;

            // Also track progress
            var progressTracker = new Dictionary<string, float>();
            System.Action<string, float> onProgress = (label, progress) =>
            {
                progressTracker[label] = progress;

                // Calculate overall progress
                if (progressTracker.Count > 0)
                {
                    float totalProgress = 0f;
                    foreach (var kvp in progressTracker)
                    {
                        totalProgress += kvp.Value;
                    }
                    float avgProgress = totalProgress / progressTracker.Count;

                    if (avgProgress > 0.1f && avgProgress < 0.95f)
                    {
                        //FireLoadStepSignal($"critical_bundles_overall_{Mathf.RoundToInt(avgProgress * 100)}");
                    }
                }
            };

            _addressableManager.OnCriticalAssetProgress += onProgress;

            try
            {
                float bundleStartTime = Time.time;

                // Wait for critical assets to be ready or timeout
                while (!criticalAssetsReady &&
                       !_addressableManager.AreCriticalAssetsReady &&
                       (Time.time - bundleStartTime) < _criticalBundleTimeout)
                {
                    yield return new WaitForSeconds(0.1f);
                }

                // Check final state
                if (_addressableManager.AreCriticalAssetsReady || criticalAssetsReady)
                {
                    Debug.Log("[SplashScreenController] Critical bundles loaded successfully");
                    _criticalBundlesComplete = true;
                    FireLoadStepSignal("critical_bundles_ready");
                }
                else
                {
                    Debug.LogWarning("[SplashScreenController] Critical bundle loading timeout - proceeding anyway");
                    _criticalBundlesComplete = true;
                    FireLoadStepSignal("critical_bundles_timeout");
                }
            }
            finally
            {
                // Cleanup event subscriptions
                _addressableManager.OnCriticalAssetsReady -= onCriticalAssetsReady;
                _addressableManager.OnCriticalAssetProgress -= onProgress;
            }

            Debug.Log("[SplashScreenController] Critical bundle loading phase completed");
        }

        private IEnumerator LoadLocalDataOnlyCoroutine()
        {
            Debug.Log("[SplashScreenController] Loading local data only...");
            FireLoadStepSignal("loading_local_data");

            if (_syncManager == null)
            {
                Debug.LogWarning("[SplashScreenController] No sync manager available for local loading");
                yield break;
            }

            var localKeys = LocalStorageService.GetAllDataKeys();
            Debug.Log($"[SplashScreenController] Found {localKeys.Count} local data keys");

            if (localKeys.Count > 0)
            {
                int loadedCount = 0;
                foreach (var key in localKeys)
                {
                    bool loadCompleted = false;
                    string loadedData = null;

                    // Load data from local storage
                    yield return StartCoroutine(LocalStorageService.LoadDataCoroutine(key, data =>
                    {
                        loadedData = data;
                        loadCompleted = true;
                    }));

                    // Wait for load to complete with timeout
                    float timeout = 2f;
                    float startTime = Time.time;
                    while (!loadCompleted && (Time.time - startTime) < timeout)
                    {
                        yield return null;
                    }

                    if (loadCompleted && !string.IsNullOrEmpty(loadedData))
                    {
                        _loadedChunks.Add(key);
                        loadedCount++;

                        // Progress feedback
                        if (loadedCount % 3 == 0)
                        {
                            FireLoadStepSignal($"loaded_{loadedCount}_local_chunks");
                            yield return null; // Give UI a frame to update
                        }
                    }
                }

                Debug.Log($"[SplashScreenController] Successfully loaded {loadedCount} chunks from local storage");
                FireLoadStepSignal($"local_loading_complete_{loadedCount}");
            }
            else
            {
                Debug.Log("[SplashScreenController] No local data found - will use defaults");
                FireLoadStepSignal("no_local_data");
            }
        }

        private IEnumerator WaitForFinalSyncCoroutine()
        {
            Debug.Log("[SplashScreenController] Final sync phase...");
            FireLoadStepSignal("syncing_progress");

            // Only sync if we're online and connected
            if (!_isOfflineMode && _syncManager?.IsConnected == true)
            {
                Debug.Log("[SplashScreenController] Initiating final sync");

                bool syncCompleted = false;
                SyncResult? finalSyncResult = null;

                // Subscribe to sync completion
                System.Action<SyncResult> onSyncCompleted = (result) =>
                {
                    finalSyncResult = result;
                    syncCompleted = true;
                };

                _syncManager.OnSyncCompleted += onSyncCompleted;

                try
                {
                    // Start sync
                    _syncManager.SyncDirtyChunks();

                    // Wait for sync completion
                    float timeout = 10f;
                    float startTime = Time.time;

                    while (!syncCompleted && (Time.time - startTime) < timeout)
                    {
                        yield return new WaitForSeconds(0.1f);
                    }

                    if (syncCompleted)
                    {
                        string resultMessage = finalSyncResult switch
                        {
                            SyncResult.Success => "sync_success",
                            SyncResult.PartialSuccess => "sync_partial",
                            SyncResult.Failed => "sync_failed",
                            SyncResult.NoConnection => "sync_no_connection",
                            _ => "sync_unknown"
                        };
                        FireLoadStepSignal(resultMessage);
                        Debug.Log($"[SplashScreenController] Final sync completed: {finalSyncResult}");
                    }
                    else
                    {
                        Debug.LogWarning("[SplashScreenController] Final sync timeout");
                        FireLoadStepSignal("sync_timeout");
                    }
                }
                finally
                {
                    _syncManager.OnSyncCompleted -= onSyncCompleted;
                }
            }
            else
            {
                Debug.Log("[SplashScreenController] Skipping final sync (offline mode or not connected)");
                FireLoadStepSignal("sync_skipped_offline");
            }

            FireLoadStepSignal("finalizing");
            yield return new WaitForEndOfFrame();
        }

        private IEnumerator CompleteLoadingCoroutine()
        {
            var elapsedTime = DateTime.UtcNow - _startTime;
            var minimumTime = TimeSpan.FromSeconds(_minimumSplashTime);

            if (elapsedTime < minimumTime)
            {
                var remainingTime = minimumTime - elapsedTime;
                FireLoadStepSignal("ready");
                Debug.Log($"[SplashScreenController] Waiting {remainingTime.TotalSeconds:F1}s to meet minimum splash time");
                yield return new WaitForSeconds((float)remainingTime.TotalSeconds);
            }

            FireLoadStepSignal("complete");
            yield return new WaitForSeconds(0.5f);

            // Final validation
            var finalStatus = GetLoadingStatus();
            Debug.Log($"[SplashScreenController] Loading completed - {finalStatus}");

            OnLoadingComplete?.Invoke();

            if (_signalManager != null)
            {
                _signalManager.SendSignal(new OnDataLoadedSignal());
                Debug.Log("[SplashScreenController] OnDataLoadedSignal sent");
            }

            Debug.Log($"[SplashScreenController] Loading complete in {(_isOfflineMode ? "offline" : "online")} mode - transitioning to {_nextSceneName}");
            //SceneManager.LoadScene(_nextSceneName);
        }

        #endregion

        #region Signal Integration

        private void FireLoadStepSignal(string stepKey)
        {
            try
            {
                if (_signalManager != null)
                {
                    _signalManager.SendSignal(new LoadStepCompleteSignal(stepKey));
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SplashScreenController] Failed to fire signal '{stepKey}': {ex.Message}");
            }
        }

        private void CompleteLoadStep(string stepKey)
        {
            var step = _loadSteps.Find(x => x.loadStepKey == stepKey);
            if (step != null)
            {
                step.isComplete = true;
                FireLoadStepSignal($"{stepKey}");
                Debug.Log($"[SplashScreenController] Completed step: {stepKey}");
            }
        }

        #endregion

        #region Event Handlers

        private void SetupEventSubscriptions()
        {
            if (_authIntegration != null)
            {
                _authIntegration.OnAuthenticationComplete += OnAuthenticationComplete;
                _authIntegration.OnAuthenticationResult += OnAuthenticationResult;
                _authIntegration.OnStatusUpdate += OnStatusUpdate;
            }

            if (_syncManager != null)
            {
                _syncManager.OnSyncCompleted += OnSyncCompleted;
                _syncManager.OnSyncProgress += OnSyncProgress;
                _syncManager.OnConnectionStateChanged += OnConnectionStateChanged;
                _syncManager.OnChunkLoaded += OnChunkLoaded;
            }

            if (_migrationManager != null)
            {
                _migrationManager.OnMigrationComplete += OnMigrationComplete;
            }

            // NEW: Setup AddressableManager event subscriptions
            if (_addressableManager != null)
            {
                _addressableManager.OnInitializationError += OnAddressableInitializationError;
                _addressableManager.OnVersionChanged += OnAddressableVersionChanged;
            }
        }

        private void CleanupEventSubscriptions()
        {
            if (_authIntegration != null)
            {
                _authIntegration.OnAuthenticationComplete -= OnAuthenticationComplete;
                _authIntegration.OnAuthenticationResult -= OnAuthenticationResult;
                _authIntegration.OnStatusUpdate -= OnStatusUpdate;
            }

            if (_syncManager != null)
            {
                _syncManager.OnSyncCompleted -= OnSyncCompleted;
                _syncManager.OnSyncProgress -= OnSyncProgress;
                _syncManager.OnConnectionStateChanged -= OnConnectionStateChanged;
                _syncManager.OnChunkLoaded -= OnChunkLoaded;
            }

            if (_migrationManager != null)
            {
                _migrationManager.OnMigrationComplete -= OnMigrationComplete;
            }

            // NEW: Cleanup AddressableManager event subscriptions
            if (_addressableManager != null)
            {
                _addressableManager.OnInitializationError -= OnAddressableInitializationError;
                _addressableManager.OnVersionChanged -= OnAddressableVersionChanged;
            }
        }

        private void OnAuthenticationComplete(bool success)
        {
            Debug.Log($"[SplashScreenController] Authentication completed: {success}");

            if (!success && !_allowOfflineMode)
            {
                HandleLoadingError("Authentication failed");
                return;
            }

            if (success)
            {
                FireLoadStepSignal("authentication_success");
            }
            else
            {
                // Failed but offline mode allowed
                _isOfflineMode = true;
                FireLoadStepSignal("authentication_failed_offline");
                Debug.Log("[SplashScreenController] Authentication failed - proceeding offline");
            }

            _authenticationComplete = true;
        }

        private void OnAuthenticationResult(AuthResult result)
        {
            Debug.Log($"[SplashScreenController] Auth result: Success={result.IsSuccess}, Provider={result.Provider}");

            if (!result.IsSuccess)
            {
                if (!_allowOfflineMode)
                {
                    HandleLoadingError($"Authentication failed: {result.ErrorMessage}");
                }
                else
                {
                    _isOfflineMode = true;
                    FireLoadStepSignal("authentication_failed_offline");
                    Debug.Log("[SplashScreenController] Authentication failed - switching to offline mode");
                }
            }
            else
            {
                FireLoadStepSignal($"auth_provider_{result.Provider.ToString().ToLower()}");
            }
        }

        private void OnStatusUpdate(string status)
        {
            FireLoadStepSignal($"status_{status.ToLower().Replace(" ", "_").Replace(".", "").Replace("!", "")}");
        }

        private void OnSyncCompleted(SyncResult result)
        {
            Debug.Log($"[SplashScreenController] Sync completed: {result}");

            if (result == SyncResult.Success || result == SyncResult.NoConnection || result == SyncResult.PartialSuccess)
            {
                if (!_dataLoadComplete)
                {
                    _dataLoadComplete = true;
                    FireLoadStepSignal("data_loading_completed_via_sync");
                }
            }

            FireLoadStepSignal($"sync_result_{result.ToString().ToLower()}");
        }

        private void OnSyncProgress(string progress)
        {
            FireLoadStepSignal($"sync_progress_{progress.ToLower().Replace(" ", "_").Replace(".", "")}");
        }

        private void OnConnectionStateChanged(PlayerDataSyncManager.ConnectionState state)
        {
            Debug.Log($"[SplashScreenController] Connection state changed: {state}");
            FireLoadStepSignal($"connection_{state.ToString().ToLower()}");

            if (state == PlayerDataSyncManager.ConnectionState.Failed && !_allowOfflineMode)
            {
                HandleLoadingError("Failed to connect to PlayFab");
            }
            else if (state == PlayerDataSyncManager.ConnectionState.Failed)
            {
                _isOfflineMode = true;
                Debug.Log("[SplashScreenController] Connection failed - switching to offline mode");
            }
        }

        private void OnChunkLoaded(string chunkKey, bool success)
        {
            if (success)
            {
                _loadedChunks.Add(chunkKey);
                FireLoadStepSignal($"chunk_loaded_{chunkKey}");
                Debug.Log($"[SplashScreenController] Chunk loaded: {chunkKey} ({_loadedChunks.Count}/{_expectedChunkCount})");
            }
            else
            {
                FireLoadStepSignal($"chunk_failed_{chunkKey}");
                Debug.LogWarning($"[SplashScreenController] Failed to load chunk: {chunkKey}");
            }
        }

        private void OnMigrationComplete(bool success)
        {
            _migrationComplete = true;
            FireLoadStepSignal(success ? "migration_success" : "migration_failed");
            Debug.Log($"[SplashScreenController] Migration completed: {success}");
        }

        // NEW: AddressableManager event handlers
        private void OnAddressableInitializationError(string error)
        {
            Debug.LogWarning($"[SplashScreenController] Addressable initialization error: {error}");
            FireLoadStepSignal("addressable_init_error");

            // Don't fail the entire loading process for addressable errors
            // Just mark critical bundles as complete and continue
            if (!_criticalBundlesComplete)
            {
                _criticalBundlesComplete = true;
                FireLoadStepSignal("critical_bundles_skipped_error");
            }
        }

        private void OnAddressableVersionChanged(string newVersion)
        {
            Debug.Log($"[SplashScreenController] Addressable version changed: {newVersion}");
            FireLoadStepSignal($"addressable_version_changed_{newVersion}");
        }

        #endregion

        #region Error Handling

        private void HandleLoadingError(string error)
        {
            _hasError = true;
            _errorMessage = error;

            Debug.LogError($"[SplashScreenController] Loading error: {error}");
            FireLoadStepSignal("loading_error");
            OnLoadingFailed?.Invoke(error);
        }

        public void RetryLoading()
        {
            Debug.Log("[SplashScreenController] Retrying loading...");
            FireLoadStepSignal("retry_loading");

            // Reset all state
            _hasError = false;
            _errorMessage = "";
            _authenticationComplete = false;
            _dataLoadComplete = false;
            _migrationComplete = false;
            _criticalBundlesComplete = false; // NEW: Reset critical bundles state
            _isLoadingSequenceStarted = false;
            _isOfflineMode = false;
            _startTime = DateTime.UtcNow;

            _loadedChunks.Clear();

            foreach (var step in _loadSteps)
            {
                step.isComplete = false;
            }
            try
            {
                StartCoroutine(StartLoadingSequenceCoroutine());
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SplashScreenController] Loading sequence failed: {ex.Message}");
                HandleLoadingError($"Loading failed: {ex.Message}");
            }
        }

        public void ProceedOffline()
        {
            Debug.Log("[SplashScreenController] Forcing offline mode...");
            FireLoadStepSignal("proceed_offline");

            _isOfflineMode = true;
            _hasError = false;

            // Complete all steps
            foreach (var step in _loadSteps)
            {
                CompleteLoadStep(step.loadStepKey);
            }

            OnLoadingComplete?.Invoke();

            if (_signalManager != null)
            {
                _signalManager.SendSignal(new OnDataLoadedSignal());
            }

            SceneManager.LoadScene(_nextSceneName);
        }

        #endregion

        #region Public Methods

        public LoadingStatus GetLoadingStatus()
        {
            var completedSteps = 0;
            foreach (var step in _loadSteps)
            {
                if (step.isComplete) completedSteps++;
            }

            var totalChunks = _expectedChunkCount;

            return new LoadingStatus
            {
                Progress = _loadSteps.Count > 0 ? (float)completedSteps / _loadSteps.Count : 0f,
                CurrentStep = completedSteps,
                IsAuthenticated = _authenticationComplete,
                IsDataLoaded = _dataLoadComplete,
                IsCriticalBundlesLoaded = _criticalBundlesComplete, // NEW: Add critical bundles status
                HasError = _hasError,
                ErrorMessage = _errorMessage,
                ElapsedTime = DateTime.UtcNow - _startTime,
                LoadedChunks = _loadedChunks.Count,
                TotalChunks = totalChunks,
                IsOfflineMode = _isOfflineMode
            };
        }

        public void ForceCompleteDataLoading()
        {
            _dataLoadComplete = true;
            FireLoadStepSignal("force_complete_data_loading");
            Debug.Log("[SplashScreenController] Data loading force completed");
        }

        // NEW: Force complete critical bundle loading
        public void ForceCompleteCriticalBundles()
        {
            _criticalBundlesComplete = true;
            FireLoadStepSignal("force_complete_critical_bundles");
            Debug.Log("[SplashScreenController] Critical bundle loading force completed");
        }

        public string GetDetailedStatus()
        {
            var status = GetLoadingStatus();
            return $"Progress: {status.Progress:P1}, Step: {status.CurrentStep}/{_loadSteps.Count}, " +
                   $"Auth: {status.IsAuthenticated}, Data: {status.IsDataLoaded}, " +
                   $"Bundles: {status.IsCriticalBundlesLoaded}, " + // NEW: Include bundle status
                   $"Chunks: {status.LoadedChunks}/{status.TotalChunks}, " +
                   $"Mode: {(status.IsOfflineMode ? "Offline" : "Online")}, " +
                   $"Error: {status.HasError}";
        }

        // NEW: Get AddressableManager status
        public string GetAddressableStatus()
        {
            if (_addressableManager == null)
                return "AddressableManager: Not Available";

            return $"AddressableManager: Initialized={_addressableManager.IsInitialized}, " +
                   $"CriticalReady={_addressableManager.AreCriticalAssetsReady}, " +
                   $"Version={_addressableManager.GetCurrentVersion()}";
        }

        #endregion
    }

    #region Supporting Classes

    [System.Serializable]
    public class LoadStepCompleteSignal
    {
        public string stepKey;

        public LoadStepCompleteSignal(string stepKey)
        {
            this.stepKey = stepKey;
        }
    }

    [System.Serializable]
    public class OnDataLoadedSignal
    {
        // Empty signal class - just used for notification
    }

    [System.Serializable]
    public class LoadStepData
    {
        public string loadStepKey;
        public bool isComplete;
    }

    public class LoadingStatus
    {
        public float Progress { get; set; }
        public int CurrentStep { get; set; }
        public bool IsAuthenticated { get; set; }
        public bool IsDataLoaded { get; set; }
        public bool IsCriticalBundlesLoaded { get; set; } // NEW: Critical bundles status
        public bool HasError { get; set; }
        public string ErrorMessage { get; set; }
        public TimeSpan ElapsedTime { get; set; }
        public int LoadedChunks { get; set; }
        public int TotalChunks { get; set; }
        public float ChunkProgress => TotalChunks > 0 ? (float)LoadedChunks / TotalChunks : 0f;
        public bool IsOfflineMode { get; set; }

        public override string ToString()
        {
            return $"Progress: {Progress:P1}, Auth: {IsAuthenticated}, Data: {IsDataLoaded}, " +
                   $"Bundles: {IsCriticalBundlesLoaded}, Chunks: {LoadedChunks}/{TotalChunks}, " +
                   $"Mode: {(IsOfflineMode ? "Offline" : "Online")}";
        }
    }

    #endregion
}