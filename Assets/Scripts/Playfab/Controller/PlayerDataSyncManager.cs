using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games.Playfab.Interface;
using Nukebox.Games.Playfab.Model;
using Nukebox.Games.Playfab.ScriptableObjects;
using UnityEngine;

namespace Nukebox.Games.Playfab.Controller
{
    public enum SyncResult
    {
        Success,
        PartialSuccess,
        Failed,
        NoConnection
    }

    public class PlayerDataSyncManager : MonoBehaviour, IPlayerDataSyncManager, IDisposable
    {
        [Header("Configuration")]
        [SerializeField] private PlayFabConfig _config;
        [SerializeField] private float _connectionWaitTimeout = 30f;
        [SerializeField] private float _initializationTimeout = 15f;
        [SerializeField] private float _authWaitTimeout = 20f;

        [Header("Debug")]
        [SerializeField] private bool _verboseLogging = false;

        private IPlayFabSyncService _syncService;
        private readonly ConcurrentDictionary<string, ISyncableDataChunk> _dataChunks = new ConcurrentDictionary<string, ISyncableDataChunk>();

        private bool _isInitialized = false;
        private bool _isDisposed = false;
        private bool _isSyncing = false;
        private bool _hasLoadedInitialData = false;
        private bool _serviceReady = false;
        private bool _waitingForAuth = false;

        private ConnectionState _connectionState = ConnectionState.Disconnected;
        private CancellationTokenSource _cancellationTokenSource;
        private readonly object _stateLock = new object();

        public event Action<SyncResult> OnSyncCompleted;
        public event Action<string, bool> OnChunkLoaded;
        public event Action<string, bool> OnChunkSaved;
        public event Action<string> OnSyncProgress;
        public event Action<ConnectionState> OnConnectionStateChanged;

        public static PlayerDataSyncManager Instance { get; private set; }

        public enum ConnectionState
        {
            Disconnected,
            Connecting,
            Connected,
            Failed,
            WaitingForAuth
        }

        #region Unity Lifecycle

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);

                // Initialize LocalStorageService early
                try
                {
                    LocalStorageService.Initialize();
                    Debug.Log("[PlayerDataSyncManager] LocalStorageService initialized");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[PlayerDataSyncManager] Failed to initialize LocalStorageService: {ex.Message}");
                }
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            if (_config == null)
            {
                _config = Resources.Load<PlayFabConfig>("PlayFabConfig");
            }

            _cancellationTokenSource = new CancellationTokenSource();
        }

        private void Start()
        {
            _ = StartCoroutine(InitializeCoroutine());
        }

        private void OnDestroy()
        {
            Dispose();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            //if (pauseStatus)
            //{
            //    StartCoroutine(SaveAllChunksLocallyCoroutine());
            //}
        }

        private float _lastLocalSaveTime = 0f;
        private float _lastCloudSyncTime = 0f;

        private void Update()
        {
            if (!_isInitialized || _isDisposed || _config == null) return;

            // Check local save frequency
            if (_config.localSaveFrequency > 0 &&
                Time.time - _lastLocalSaveTime >= _config.localSaveFrequency)
            {
                CheckAndPerformLocalSave();
            }

            // Check cloud sync frequency
            if (_config.cloudSyncFrequency > 0 &&
                Time.time - _lastCloudSyncTime >= _config.cloudSyncFrequency)
            {
                CheckAndPerformCloudSync();
            }
        }

        private void CheckAndPerformLocalSave()
        {
            var dirtyChunks = _dataChunks.Where(kvp => kvp.Value.IsDirty).ToList();
            if (dirtyChunks.Count > 0)
            {
                // Debug.Log($"[PlayerDataSyncManager] Auto local save triggered - {dirtyChunks.Count} dirty chunks");
                _ = StartCoroutine(SaveDirtyChunksLocallyCoroutine(dirtyChunks));
                _lastLocalSaveTime = Time.time;
            }
        }

        private void CheckAndPerformCloudSync()
        {
            if (!IsConnected) return;

            var dirtyChunks = _dataChunks.Where(kvp => kvp.Value.IsDirty).ToList();
            if (dirtyChunks.Count > 0)
            {
                // Debug.Log($"[PlayerDataSyncManager] Auto cloud sync triggered - {dirtyChunks.Count} dirty chunks");
                _ = StartCoroutine(SyncDirtyChunksCoroutine());
                _lastCloudSyncTime = Time.time;
            }
        }
        #endregion

        #region Properties

        public bool IsReady => _serviceReady && (_syncService?.IsReady ?? false);
        public bool IsInitialized => _isInitialized && !_isDisposed;
        public bool IsConnected => _connectionState == ConnectionState.Connected && IsReady;

        #endregion

        #region Initialization

        private IEnumerator InitializeCoroutine()
        {
            if (_isDisposed || _isInitialized) yield break;

            Debug.Log("[PlayerDataSyncManager] Starting initialization...");
            UpdateConnectionState(ConnectionState.Connecting);

            // Create sync service but don't initialize yet
            _syncService = new PlayFabSyncService();

            // Wait for authentication first
            yield return StartCoroutine(WaitForAuthenticationCoroutine());

            // Now initialize the sync service
            yield return StartCoroutine(InitializeSyncServiceCoroutine());

            _isInitialized = true;

            // Start connection monitoring
            _ = StartCoroutine(MonitorConnectionCoroutine());

            Debug.Log($"[PlayerDataSyncManager] Initialization complete - Ready: {IsReady}, Connected: {IsConnected}");
        }

        private IEnumerator WaitForAuthenticationCoroutine()
        {
            Debug.Log("[PlayerDataSyncManager] Waiting for PlayFab authentication...");
            UpdateConnectionState(ConnectionState.WaitingForAuth);
            _waitingForAuth = true;

            float startTime = Time.time;
            bool authCheckComplete = false;

            while (!authCheckComplete && (Time.time - startTime) < _authWaitTimeout)
            {
                // Check if PlayFab is logged in
                bool isLoggedIn = PlayFab.PlayFabClientAPI.IsClientLoggedIn();

                if (isLoggedIn)
                {
                    Debug.Log("[PlayerDataSyncManager] PlayFab authentication detected!");
                    authCheckComplete = true;
                    _waitingForAuth = false;
                    break;
                }

                // Also check if we should proceed in offline mode
                if (ShouldProceedOffline())
                {
                    Debug.Log("[PlayerDataSyncManager] Proceeding in offline mode");
                    authCheckComplete = true;
                    _waitingForAuth = false;
                    break;
                }

                yield return YieldInstructionPool.WaitForSecondsPooled(0.5f); // Check every 500ms
            }

            if (!authCheckComplete)
            {
                Debug.LogWarning("[PlayerDataSyncManager] Authentication timeout - proceeding in offline mode");
                _waitingForAuth = false;
            }
        }

        private bool ShouldProceedOffline()
        {
            bool noInternet = Application.internetReachability == NetworkReachability.NotReachable;
            return noInternet;
        }

        private IEnumerator InitializeSyncServiceCoroutine()
        {
            Debug.Log("[PlayerDataSyncManager] Initializing sync service...");

            bool serviceInitialized = false;
            bool initCallbackReceived = false;

            // Now initialize the sync service (it should find PlayFab logged in)
            _syncService.Initialize(ready => {
                Debug.Log($"[PlayerDataSyncManager] Sync service callback - ready: {ready}, PlayFab LoggedIn: {PlayFab.PlayFabClientAPI.IsClientLoggedIn()}");
                _serviceReady = ready;
                serviceInitialized = ready;
                initCallbackReceived = true;
            });

            // Wait for service initialization with timeout
            float startTime = Time.time;
            while (!initCallbackReceived && (Time.time - startTime) < _initializationTimeout)
            {
                yield return YieldInstructionPool.WaitForSecondsPooled(0.1f);
            }

            if (!initCallbackReceived)
            {
                Debug.LogWarning("[PlayerDataSyncManager] Sync service initialization timeout");
                _serviceReady = false;
                UpdateConnectionState(ConnectionState.Failed);
            }
            else if (serviceInitialized)
            {
                Debug.Log("[PlayerDataSyncManager] Sync service ready - connected to PlayFab");
                UpdateConnectionState(ConnectionState.Connected);
            }
            else
            {
                Debug.LogWarning("[PlayerDataSyncManager] Sync service failed to initialize - offline mode");
                _serviceReady = false;
                UpdateConnectionState(ConnectionState.Disconnected);
            }
        }

        public void Initialize(Action<bool> onComplete = null)
        {
            _ = StartCoroutine(InitializeWithCallbackCoroutine(onComplete));
        }

        private IEnumerator InitializeWithCallbackCoroutine(Action<bool> onComplete)
        {
            if (_isInitialized)
            {
                onComplete?.Invoke(true);
                yield break;
            }

            yield return StartCoroutine(InitializeCoroutine());
            onComplete?.Invoke(_isInitialized);
        }

        #endregion

        #region Connection Management

        private IEnumerator MonitorConnectionCoroutine()
        {
            while (!_isDisposed && _isInitialized)
            {
                // Skip monitoring if we're still waiting for auth
                if (_waitingForAuth)
                {
                    yield return YieldInstructionPool.WaitForSecondsPooled(1f);
                    continue;
                }

                var currentlyReady = _syncService?.IsReady == true;
                var newState = currentlyReady ? ConnectionState.Connected : ConnectionState.Disconnected;

                if (newState != _connectionState)
                {
                    Debug.Log($"[PlayerDataSyncManager] Connection state changed: {_connectionState} -> {newState}");
                    UpdateConnectionState(newState);

                    // If we just connected and haven't loaded initial data, load it
                    if (newState == ConnectionState.Connected && !_hasLoadedInitialData && _dataChunks.Count > 0)
                    {
                        Debug.Log("[PlayerDataSyncManager] Connection established - loading initial data");
                        yield return StartCoroutine(LoadAllChunksCoroutine());
                        _hasLoadedInitialData = true;
                    }
                }

                yield return YieldInstructionPool.WaitForSecondsPooled(5f);
            }
        }

        private void UpdateConnectionState(ConnectionState newState)
        {
            if (_connectionState != newState)
            {
                var oldState = _connectionState;
                _connectionState = newState;

                try
                {
                    OnConnectionStateChanged?.Invoke(newState);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[PlayerDataSyncManager] Error in connection state change event: {ex.Message}");
                }

                string message = newState switch
                {
                    ConnectionState.Connected => "Connected to PlayFab",
                    ConnectionState.Connecting => "Connecting to PlayFab...",
                    ConnectionState.Disconnected => "Offline mode",
                    ConnectionState.Failed => "Connection failed",
                    ConnectionState.WaitingForAuth => "Waiting for authentication...",
                    _ => "Unknown state"
                };

                OnSyncProgress?.Invoke(message);
                Debug.Log($"[PlayerDataSyncManager] Connection: {oldState} -> {newState} ({message})");
            }
        }

        #endregion

        #region Authentication Event Handling

        public void OnAuthenticationStateChanged(bool isAuthenticated)
        {
            Debug.Log($"[PlayerDataSyncManager] Authentication state changed: {isAuthenticated}");

            if (isAuthenticated && _waitingForAuth)
            {
                Debug.Log("[PlayerDataSyncManager] Authentication completed - reinitializing sync service");
                _waitingForAuth = false;
                _ = StartCoroutine(ReinitializeSyncServiceCoroutine());
            }
            else if (!isAuthenticated)
            {
                Debug.Log("[PlayerDataSyncManager] Authentication lost - switching to offline mode");
                _serviceReady = false;
                UpdateConnectionState(ConnectionState.Disconnected);
            }
        }

        private IEnumerator ReinitializeSyncServiceCoroutine()
        {
            Debug.Log("[PlayerDataSyncManager] Reinitializing sync service after authentication");
            yield return StartCoroutine(InitializeSyncServiceCoroutine());

            // Load data if we just connected and have registered chunks
            if (IsConnected && _dataChunks.Count > 0 && !_hasLoadedInitialData)
            {
                Debug.Log("[PlayerDataSyncManager] Loading data after authentication");
                yield return StartCoroutine(LoadAllChunksCoroutine());
                _hasLoadedInitialData = true;
            }
        }

        #endregion

        #region Data Chunk Management

        public void RegisterDataChunk(ISyncableDataChunk dataChunk)
        {
            if (dataChunk == null || _isDisposed)
            {
                Debug.LogWarning("[PlayerDataSyncManager] Cannot register null data chunk or manager is disposed");
                return;
            }

            var key = dataChunk.Key;
            if (string.IsNullOrEmpty(key))
            {
                Debug.LogError("[PlayerDataSyncManager] Cannot register data chunk with null/empty key");
                return;
            }

            var wasAdded = !_dataChunks.ContainsKey(key);
            _ = _dataChunks.AddOrUpdate(key, dataChunk, (k, v) => dataChunk);

            if (wasAdded)
            {
                Debug.Log($"[PlayerDataSyncManager] Registered data chunk: {key}");

                // Try to load local data immediately for new chunks
                _ = StartCoroutine(LoadChunkFromLocalCoroutine(key));
            }
            else
            {
                Debug.Log($"[PlayerDataSyncManager] Updated existing data chunk: {key}");
            }
        }

        public void UnregisterDataChunk(string key)
        {
            if (!string.IsNullOrEmpty(key) && _dataChunks.TryRemove(key, out var _))
            {
                Debug.Log($"[PlayerDataSyncManager] Unregistered data chunk: {key}");
            }
        }

        public T GetDataChunk<T>(string key) where T : class, ISyncableDataChunk
        {
            return _dataChunks.TryGetValue(key, out var chunk) ? chunk as T : null;
        }

        #endregion

        #region Data Loading

        public void LoadAllChunks()
        {
            _ = StartCoroutine(LoadAllChunksCoroutine());
        }

        public IEnumerator LoadAllChunksCoroutine()
        {
            if (!_isInitialized || _isDisposed)
            {
                Debug.LogWarning("[PlayerDataSyncManager] Cannot load chunks - not initialized or disposed");
                yield break;
            }

            var keys = _dataChunks.Keys.ToList();
            if (keys.Count == 0)
            {
                Debug.Log("[PlayerDataSyncManager] No data chunks to load");
                yield break;
            }

            Debug.Log($"[PlayerDataSyncManager] Loading {keys.Count} data chunks...");
            Debug.Log($"[PlayerDataSyncManager] Connection state: {_connectionState}, IsReady: {IsReady}, IsConnected: {IsConnected}");
            OnSyncProgress?.Invoke($"Loading {keys.Count} data chunks...");

            // Try cloud first if connected, otherwise local
            if (IsConnected)
            {
                Debug.Log("[PlayerDataSyncManager] Loading from cloud...");
                yield return StartCoroutine(LoadChunksFromCloudCoroutine(keys));
            }
            else
            {
                Debug.Log("[PlayerDataSyncManager] Loading from local storage...");
                yield return StartCoroutine(LoadChunksFromLocalCoroutine(keys));
            }

            if (!_hasLoadedInitialData)
            {
                _hasLoadedInitialData = true;
                Debug.Log("[PlayerDataSyncManager] Initial data loading completed");
            }
        }

        private IEnumerator LoadChunksFromCloudCoroutine(List<string> keys)
        {
            if (!IsReady)
            {
                Debug.LogWarning("[PlayerDataSyncManager] Service not ready for cloud loading - falling back to local");
                yield return StartCoroutine(LoadChunksFromLocalCoroutine(keys));
                yield break;
            }

            Debug.Log($"[PlayerDataSyncManager] 🌐 Attempting cloud load for {keys.Count} keys");
            if (_verboseLogging)
            {
                Debug.Log($"[PlayerDataSyncManager] Keys to load: {string.Join(", ", keys)}");
            }
            Debug.Log($"[PlayerDataSyncManager] PlayFab IsClientLoggedIn: {PlayFab.PlayFabClientAPI.IsClientLoggedIn()}");

            bool callbackReceived = false;
            PlayFabResult<Dictionary<string, UserDataRecord>> result = null;
            Exception cloudException = null;

            // Start the cloud request
            _syncService.GetUserData(keys, callbackResult => {
                try
                {
                    result = callbackResult;
                    Debug.Log($"[PlayerDataSyncManager] Cloud callback received - Success: {callbackResult.IsSuccess}");
                    if (callbackResult.IsSuccess)
                    {
                        Debug.Log($"[PlayerDataSyncManager] Retrieved {callbackResult.Data?.Count ?? 0} items from cloud");
                    }
                    else
                    {
                        Debug.LogError($"[PlayerDataSyncManager] Cloud load failed: {callbackResult.ErrorMessage}");
                    }
                }
                catch (Exception ex)
                {
                    cloudException = ex;
                    Debug.LogError($"[PlayerDataSyncManager] Exception in cloud callback: {ex.Message}");
                }
                finally
                {
                    callbackReceived = true;
                }
            });

            float timeout = 10f;
            float startTime = Time.time;

            while (!callbackReceived && (Time.time - startTime) < timeout)
            {
                yield return YieldInstructionPool.WaitForSecondsPooled(0.1f);
            }

            // Handle results
            if (cloudException != null)
            {
                Debug.LogError($"[PlayerDataSyncManager] Exception during cloud loading: {cloudException.Message} - falling back to local");
                yield return StartCoroutine(LoadChunksFromLocalCoroutine(keys));
                yield break;
            }

            if (!callbackReceived)
            {
                Debug.LogWarning("[PlayerDataSyncManager] Cloud loading timeout - falling back to local");
                yield return StartCoroutine(LoadChunksFromLocalCoroutine(keys));
                yield break;
            }

            if (result.IsSuccess)
            {
                Debug.Log($"[PlayerDataSyncManager] ✅ Successfully retrieved {result.Data.Count} chunks from cloud");

                if (_verboseLogging)
                {
                    Debug.Log($"[PlayerDataSyncManager] 📋 Cloud keys received: {string.Join(", ", result.Data.Keys)}");
                }

                int loadedCount = 0;
                foreach (var key in keys)
                {
                    if (result.Data.ContainsKey(key))
                    {
                        var record = result.Data[key];
                        Debug.Log($"[PlayerDataSyncManager] ⬇️ Loading cloud data for key: {key}");
                        yield return StartCoroutine(LoadChunkFromCloudDataCoroutine(key, record));
                        loadedCount++;
                    }
                    else
                    {
                        Debug.Log($"[PlayerDataSyncManager] ⚠️ No cloud data for key '{key}' - trying local");
                        yield return StartCoroutine(LoadChunkFromLocalCoroutine(key));
                    }

                    // Yield periodically to prevent frame drops
                    if (loadedCount % 3 == 0)
                    {
                        yield return null;
                    }
                }

                OnSyncProgress?.Invoke($"Loaded {loadedCount} chunks from cloud");
            }
            else
            {
                Debug.LogWarning($"[PlayerDataSyncManager] Cloud loading failed: {result.ErrorMessage} - falling back to local");
                yield return StartCoroutine(LoadChunksFromLocalCoroutine(keys));
            }
        }

        private IEnumerator LoadChunksFromLocalCoroutine(List<string> keys)
        {
            Debug.Log($"[PlayerDataSyncManager] Loading {keys.Count} chunks from local storage");

            int loadedCount = 0;
            foreach (var key in keys)
            {
                yield return StartCoroutine(LoadChunkFromLocalCoroutine(key));
                loadedCount++;

                if (loadedCount % 3 == 0)
                {
                    OnSyncProgress?.Invoke($"Loaded {loadedCount}/{keys.Count} local chunks");
                    yield return null; // Prevent frame drops
                }
            }

            OnSyncProgress?.Invoke($"Loaded {loadedCount} chunks from local storage");
        }

        private IEnumerator LoadChunkFromLocalCoroutine(string key)
        {
            if (!_dataChunks.TryGetValue(key, out var chunk))
            {
                yield break;
            }

            bool success = false;
            string loadedData = null;

            yield return StartCoroutine(LocalStorageService.LoadDataCoroutine(key, localDataJson => {
                loadedData = localDataJson;

                if (!string.IsNullOrEmpty(localDataJson))
                {
                    success = chunk.LoadFromMetaDataJson(localDataJson);
                    if (success)
                    {
                        chunk.MarkAsClean();
                        LogDataLoad(key, "LOCAL STORAGE", localDataJson, true);
                        LogDataSource(key, "LOCAL", chunk.LastModified);
                    }
                }
                else
                {
                    success = true;
                    Debug.Log($"[PlayerDataSyncManager] 📝 No local data for '{key}' - using defaults");
                }
            }));

            OnChunkLoaded?.Invoke(key, success);
        }

        private IEnumerator LoadChunkFromCloudDataCoroutine(string key, UserDataRecord cloudRecord)
        {
            if (!_dataChunks.TryGetValue(key, out var chunk))
            {
                yield break;
            }

            // Step 1: Load local data first
            bool hasLocalData = false;
            DateTime localTimestamp = DateTime.MinValue;
            string localData = null;

            yield return StartCoroutine(LocalStorageService.LoadDataCoroutine(key, localDataJson => {
                localData = localDataJson;

                if (!string.IsNullOrEmpty(localDataJson))
                {
                    var tempChunk = chunk.Clone();
                    hasLocalData = tempChunk.LoadFromMetaDataJson(localDataJson);
                    if (hasLocalData)
                    {
                        localTimestamp = tempChunk.LastModified;
                        // Load into main chunk temporarily
                        _ = chunk.LoadFromMetaDataJson(localDataJson);

                        if (_verboseLogging)
                        {
                            Debug.Log($"[PlayerDataSyncManager] 📦 Local data found for '{key}'\n" +
                                      $"Local timestamp: {localTimestamp:yyyy-MM-dd HH:mm:ss}");
                        }
                    }
                }
            }));

            // Step 2: Simple timestamp comparison - use newer data
            DateTime cloudTimestamp = cloudRecord.LastUpdated;
            bool useCloudData = !hasLocalData || cloudTimestamp > localTimestamp;

            if (_verboseLogging)
            {
                Debug.Log($"[PlayerDataSyncManager] ⚖️ COMPARISON for '{key}'\n" +
                          $"Local timestamp: {(hasLocalData ? localTimestamp.ToString("yyyy-MM-dd HH:mm:ss") : "N/A")}\n" +
                          $"Cloud timestamp: {cloudTimestamp:yyyy-MM-dd HH:mm:ss}\n" +
                          $"Decision: Use {(useCloudData ? "CLOUD" : "LOCAL")} data");
            }

            // Step 3: Load the newer data
            bool success = false;
            if (useCloudData)
            {
                success = chunk.LoadFromCleanJson(cloudRecord.Value);
                if (success)
                {
                    chunk.LastModified = cloudRecord.LastUpdated;
                    chunk.MarkAsClean();

                    LogDataLoad(key, "CLOUD (PlayFab)", cloudRecord.Value, true);
                    LogDataSource(key, "CLOUD", cloudTimestamp);
                }
            }
            else
            {
                // Local data already loaded and is newer
                success = true;
                chunk.MarkAsClean();

                LogDataLoad(key, "LOCAL (newer than cloud)", localData, true);
                LogDataSource(key, "LOCAL (kept)", localTimestamp);
            }

            // Step 4: Always save locally with wrapper format
            if (success)
            {
                yield return StartCoroutine(LocalStorageService.SaveDataCoroutine(key, chunk.ToJsonWithMetadata(), _ => { }));
            }

            OnChunkLoaded?.Invoke(key, success);
        }

        private IEnumerator SaveBackupCoroutine(string key, string data)
        {
            bool backupCompleted = false;
            yield return StartCoroutine(LocalStorageService.SaveDataCoroutine(key, data, result => {
                if (result)
                {
                    Debug.Log($"[PlayerDataSyncManager] Saved cloud data locally for backup: {key}");
                }
                else
                {
                    Debug.LogWarning($"[PlayerDataSyncManager] Failed to save backup for: {key}");
                }
                backupCompleted = true;
            }));

            // Wait briefly for completion
            float timeout = 2f;
            float startTime = Time.time;
            while (!backupCompleted && (Time.time - startTime) < timeout)
            {
                yield return null;
            }
        }

        #endregion

        #region Debug Logging

        private void LogDataLoad(string key, string source, string data, bool success)
        {
            if (!_verboseLogging) return;

            // Keys that should show full data
            var fullDataKeys = new[] { "FacilitiesData", "KarthikeyaData" };

            // Show full data for specific keys, preview for others
            string dataToLog;
            if (fullDataKeys.Contains(key))
            {
                dataToLog = data ?? "null";
            }
            else
            {
                dataToLog = data?.Length > 200 ? data.Substring(0, 200) + "..." : data;
            }

            Debug.Log($"[PlayerDataSyncManager] 📥 LOADED from {source}\n" +
                      $"Key: {key}\n" +
                      $"Success: {success}\n" +
                      $"Data: {dataToLog}");
        }

        private void LogDataSource(string key, string source, DateTime timestamp)
        {
            if (!_verboseLogging) return;

            Debug.Log($"[PlayerDataSyncManager] 📍 SOURCE: {source}\n" +
                      $"Key: {key}\n" +
                      $"Timestamp: {timestamp:yyyy-MM-dd HH:mm:ss}");
        }

        #endregion

        #region Public Methods for Integration

        public void NotifyAuthenticationComplete(bool success)
        {
            OnAuthenticationStateChanged(success);
        }

        [ContextMenu("Force Reload from Cloud")]
        public void ForceReloadFromCloud()
        {
            if (IsConnected)
            {
                _hasLoadedInitialData = false;
                _ = StartCoroutine(LoadAllChunksCoroutine());
            }
            else
            {
                Debug.LogWarning("[PlayerDataSyncManager] Cannot reload from cloud - not connected");
            }
        }

        #endregion

        #region Data Synchronization

        public void SyncDirtyChunks()
        {
            _ = StartCoroutine(SyncDirtyChunksCoroutine());
        }

        private IEnumerator SyncDirtyChunksCoroutine()
        {
            if (!_isInitialized || _isSyncing)
            {
                Debug.LogWarning("[PlayerDataSyncManager] Cannot sync - not initialized or already syncing");
                OnSyncCompleted?.Invoke(SyncResult.Failed);
                yield break;
            }

            _isSyncing = true;
            var dirtyChunks = _dataChunks.Where(kvp => kvp.Value.IsDirty).ToList();

            if (dirtyChunks.Count == 0)
            {
                Debug.Log("[PlayerDataSyncManager] No dirty chunks to sync");
                OnSyncCompleted?.Invoke(SyncResult.Success);
                _isSyncing = false;
                yield break;
            }

            Debug.Log($"[PlayerDataSyncManager] Syncing {dirtyChunks.Count} dirty chunks");
            OnSyncProgress?.Invoke($"Syncing {dirtyChunks.Count} data chunks...");

            // Always save locally first
            yield return StartCoroutine(SaveDirtyChunksLocallyCoroutine(dirtyChunks));

            // Then sync to cloud if connected
            var syncResult = SyncResult.NoConnection;
            if (IsReady && IsConnected)
            {
                yield return StartCoroutine(SyncChunksToCloudCoroutine(dirtyChunks, result => syncResult = result));
            }
            else
            {
                Debug.Log("[PlayerDataSyncManager] Not connected - saved locally only");
                syncResult = SyncResult.NoConnection;
            }

            OnSyncCompleted?.Invoke(syncResult);
            _isSyncing = false;
        }

        private IEnumerator SaveDirtyChunksLocallyCoroutine(List<KeyValuePair<string, ISyncableDataChunk>> dirtyChunks)
        {
            if (_config?.saveLocalBackups != true) yield break;

            foreach (var kvp in dirtyChunks)
            {
                yield return StartCoroutine(LocalStorageService.SaveDataCoroutine(
                    kvp.Key,
                    kvp.Value.ToJsonWithMetadata(), // Always wrapper format for local
                    _ => { }
                ));
            }
        }

        private IEnumerator SyncChunksToCloudCoroutine(List<KeyValuePair<string, ISyncableDataChunk>> chunksToSync, Action<SyncResult> onComplete)
        {
            if (!IsReady)
            {
                Debug.LogWarning("[PlayerDataSyncManager] Service not ready for cloud sync");
                onComplete?.Invoke(SyncResult.NoConnection);
                yield break;
            }

            var batchSize = _config?.syncBatchSize ?? 10;
            var batches = ChunkIntoBatches(chunksToSync, batchSize);
            var successCount = 0;
            var totalCount = chunksToSync.Count;

            Debug.Log($"[PlayerDataSyncManager] Syncing {totalCount} chunks in {batches.Count} batches to cloud");

            foreach (var batch in batches)
            {
                if (_cancellationTokenSource.Token.IsCancellationRequested)
                {
                    Debug.LogWarning("[PlayerDataSyncManager] Cloud sync cancelled");
                    onComplete?.Invoke(SyncResult.Failed);
                    yield break;
                }

                // Prepare batch data outside try-catch to avoid yield issues
                var dataToUpdate = new Dictionary<string, string>();
                var serializationErrors = new List<string>();

                foreach (var kvp in batch)
                {
                    try
                    {
                        string json = kvp.Value.ToJson();
                        if (!string.IsNullOrEmpty(json))
                        {
                            dataToUpdate[kvp.Key] = json;
                        }
                        else
                        {
                            serializationErrors.Add($"Empty JSON for {kvp.Key}");
                        }
                    }
                    catch (Exception ex)
                    {
                        serializationErrors.Add($"Serialization failed for {kvp.Key}: {ex.Message}");
                    }
                }

                // Log any serialization errors
                foreach (var error in serializationErrors)
                {
                    Debug.LogError($"[PlayerDataSyncManager] {error}");
                }

                if (dataToUpdate.Count == 0)
                {
                    Debug.LogWarning("[PlayerDataSyncManager] No valid data in batch - skipping");
                    continue;
                }

                bool batchResult = false;
                yield return StartCoroutine(SyncBatchToCloudCoroutine(dataToUpdate, batch, result => batchResult = result));

                if (batchResult)
                {
                    successCount += batch.Count;
                    OnSyncProgress?.Invoke($"Synced {successCount}/{totalCount} chunks...");
                    Debug.Log($"[PlayerDataSyncManager] Batch synced successfully ({successCount}/{totalCount})");
                }
                else
                {
                    Debug.LogWarning($"[PlayerDataSyncManager] Batch sync failed");
                }

                // Brief pause between batches
                yield return YieldInstructionPool.WaitForSecondsPooled(0.1f);
            }

            var finalResult = successCount == totalCount ? SyncResult.Success :
                             successCount > 0 ? SyncResult.PartialSuccess :
                             SyncResult.Failed;

            Debug.Log($"[PlayerDataSyncManager] Cloud sync completed: {finalResult} ({successCount}/{totalCount})");
            onComplete?.Invoke(finalResult);
        }

        private IEnumerator SyncBatchToCloudCoroutine(Dictionary<string, string> dataToUpdate,
            List<KeyValuePair<string, ISyncableDataChunk>> batch, Action<bool> onComplete)
        {
            bool isComplete = false;
            bool result = false;
            Exception syncException = null;

            // Start the sync operation outside try-catch
            _syncService.UpdateUserData(dataToUpdate, callbackResult => {
                try
                {
                    if (callbackResult.IsSuccess)
                    {
                        // Mark chunks as clean on successful sync
                        foreach (var kvp in batch)
                        {
                            kvp.Value.MarkAsClean();
                            kvp.Value.LastModified = DateTime.UtcNow;
                        }
                        result = true;
                        Debug.Log($"[PlayerDataSyncManager] Successfully synced batch of {batch.Count} chunks");
                    }
                    else
                    {
                        Debug.LogError($"[PlayerDataSyncManager] Failed to sync batch: {callbackResult.ErrorMessage}");
                        result = false;
                    }
                }
                catch (Exception ex)
                {
                    syncException = ex;
                    result = false;
                }
                finally
                {
                    isComplete = true;
                }
            });

            // Wait for completion with timeout
            float timeout = 15f;
            float startTime = Time.time;
            while (!isComplete && (Time.time - startTime) < timeout)
            {
                yield return YieldInstructionPool.WaitForSecondsPooled(0.1f);
            }

            // Handle any exceptions or timeout
            if (syncException != null)
            {
                Debug.LogError($"[PlayerDataSyncManager] Exception during batch sync: {syncException.Message}");
                result = false;
            }
            else if (!isComplete)
            {
                Debug.LogError("[PlayerDataSyncManager] Batch sync timeout");
                result = false;
            }

            onComplete?.Invoke(result);
        }

        #endregion

        #region Local Storage

        private IEnumerator SaveAllChunksLocallyCoroutine()
        {
            if (_config?.saveLocalBackups != true) yield break;

            var allChunks = _dataChunks.ToList();
            foreach (var kvp in allChunks)
            {
                yield return StartCoroutine(LocalStorageService.SaveDataCoroutine(
                    kvp.Key,
                    kvp.Value.ToJsonWithMetadata(), // Always wrapper format for local
                    _ => { }
                ));
            }
        }

        public void SaveAllChunksLocally()
        {
            _ = StartCoroutine(SaveAllChunksLocallyCoroutine());
        }

        public void GetUserData(List<string> keys, Action<PlayFabResult<Dictionary<string, UserDataRecord>>> callback)
        {
            if (_syncService != null && IsReady)
            {
                _syncService.GetUserData(keys, callback);
            }
            else
            {
                var errorMsg = !IsReady ? "SyncService not ready" : "SyncService not available";
                callback?.Invoke(new PlayFabResult<Dictionary<string, UserDataRecord>>
                {
                    IsSuccess = false,
                    ErrorMessage = errorMsg
                });
            }
        }

        public void UpdateUserData(Dictionary<string, string> data, Action<PlayFabResult<bool>> callback)
        {
            if (_syncService != null && IsReady)
            {
                _syncService.UpdateUserData(data, callback);
            }
            else
            {
                var errorMsg = !IsReady ? "SyncService not ready" : "SyncService not available";
                callback?.Invoke(new PlayFabResult<bool>
                {
                    IsSuccess = false,
                    ErrorMessage = errorMsg
                });
            }
        }

        #endregion

        #region Utility Methods

        private static List<List<T>> ChunkIntoBatches<T>(List<T> source, int batchSize)
        {
            var batches = new List<List<T>>();
            for (int i = 0; i < source.Count; i += batchSize)
            {
                batches.Add(source.Skip(i).Take(batchSize).ToList());
            }
            return batches;
        }

        public Dictionary<string, bool> GetSyncStatus()
        {
            var status = new Dictionary<string, bool>();
            foreach (var kvp in _dataChunks)
            {
                status[kvp.Key] = !kvp.Value.IsDirty; // true = synced (not dirty)
            }
            return status;
        }

        public string GetDetailedStatus()
        {
            var chunkCount = _dataChunks.Count;
            var dirtyCount = _dataChunks.Count(kvp => kvp.Value.IsDirty);

            return $"Initialized: {IsInitialized}, Ready: {IsReady}, Connected: {IsConnected}, " +
                   $"State: {_connectionState}, Chunks: {chunkCount}, Dirty: {dirtyCount}, " +
                   $"InitialDataLoaded: {_hasLoadedInitialData}, WaitingForAuth: {_waitingForAuth}, " +
                   $"PlayFabLoggedIn: {PlayFab.PlayFabClientAPI.IsClientLoggedIn()}";
        }

        #endregion

        #region Async Compatibility

        public async Task OnLoginStateChangedAsync(bool isLoggedIn)
        {
            var tcs = new TaskCompletionSource<bool>();
            _ = StartCoroutine(OnLoginStateChangedCoroutine(isLoggedIn, () => tcs.SetResult(true)));
            _ = await tcs.Task;
        }

        private IEnumerator OnLoginStateChangedCoroutine(bool isLoggedIn, Action onComplete)
        {
            Debug.Log($"[PlayerDataSyncManager] Login state changed: {isLoggedIn}");
            OnAuthenticationStateChanged(isLoggedIn);
            onComplete?.Invoke();
            yield return null;
        }

        #endregion

        #region Cleanup

        public void Dispose()
        {
            if (_isDisposed) return;

            Debug.Log("[PlayerDataSyncManager] Disposing...");

            try
            {
                _cancellationTokenSource?.Cancel();
                _cancellationTokenSource?.Dispose();
                _dataChunks.Clear();
                _syncService = null;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PlayerDataSyncManager] Error during disposal: {ex.Message}");
            }

            _isDisposed = true;
            _isInitialized = false;

            Debug.Log("[PlayerDataSyncManager] Disposed successfully");
        }

        #endregion
    }
}