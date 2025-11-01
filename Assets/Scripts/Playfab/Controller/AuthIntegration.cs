using Nukebox.Games.Playfab.Enum;
using Nukebox.Games.Playfab.Model;
using Nukebox.Games.Playfab.ScriptableObjects;
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Collections;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;

namespace Nukebox.Games.Playfab.Controller
{
    public class AuthIntegration : MonoBehaviour, IDisposable
    {
        [Header("Configuration")]
        [SerializeField] private PlayFabConfig _config;
        [SerializeField] private float _initializationDelay = 0.1f;
        [SerializeField] private float _connectionTimeout = 30f;

        [Header("References")]
        [SerializeField] private PlayFabAuthManager _authManager;
        [SerializeField] private PlayerDataSyncManager _syncManager;

        private bool _isInitialized = false;
        private bool _isDisposed = false;
        private CancellationTokenSource _cancellationTokenSource;

        // Add connection state tracking
        private bool _authCompleted = false;
        private bool _syncManagerReady = false;
        private AuthResult _lastAuthResult;

        public event Action<bool> OnAuthenticationComplete;
        public event Action<AuthResult> OnAuthenticationResult;
        public event Action<string> OnStatusUpdate;

        #region Unity Lifecycle

        private void Awake()
        {
            if (_config == null)
            {
                _config = Resources.Load<PlayFabConfig>("PlayFabConfig");
            }

            _cancellationTokenSource = new CancellationTokenSource();
        }

        private void Start()
        {
            StartCoroutine(DelayedInitializationCoroutine());
        }

        private void OnDestroy()
        {
            Dispose();
        }

        #endregion

        #region Initialization

        private IEnumerator DelayedInitializationCoroutine()
        {
            if (_initializationDelay > 0)
            {
                yield return new WaitForSeconds(_initializationDelay);
            }

            yield return StartCoroutine(InitializeAuthenticationCoroutine());
        }

        private IEnumerator InitializeAuthenticationCoroutine()
        {
            if (_isDisposed || _isInitialized) yield break;

            OnStatusUpdate?.Invoke("Initializing authentication system...");

            // Step 1: Setup manager references and wait for them to be ready
            yield return StartCoroutine(SetupManagerReferencesCoroutine());

            if (_authManager == null)
            {
                OnStatusUpdate?.Invoke("Failed to initialize - AuthManager not available");
                yield break;
            }

            // Step 2: Setup event subscriptions
            SetupEventSubscriptions();

            // Step 3: Initialize LocalStorageService explicitly
            OnStatusUpdate?.Invoke("Initializing local storage...");
            LocalStorageService.Initialize();
            yield return null; // Give it one frame

            _isInitialized = true;
            OnStatusUpdate?.Invoke("Authentication system ready");

            // Step 4: Start authentication process
            yield return StartCoroutine(StartSilentLoginCoroutine());
        }

        private IEnumerator SetupManagerReferencesCoroutine()
        {
            OnStatusUpdate?.Invoke("Setting up managers...");

            // Setup Auth Manager with proper initialization sequence
            if (_authManager == null)
            {
                _authManager = PlayFabAuthManager.Instance;
            }

            if (_authManager == null)
            {
                Debug.LogError("[AuthIntegration] PlayFabAuthManager not found");
                yield break;
            }

            // Wait for auth manager to initialize with timeout
            if (!_authManager.IsInitialized)
            {
                OnStatusUpdate?.Invoke("Initializing PlayFab authentication...");

                var initTask = _authManager.InitializeAsync();
                float startTime = Time.time;

                while (!initTask.IsCompleted && (Time.time - startTime) < _connectionTimeout)
                {
                    yield return new WaitForSeconds(0.1f);
                }

                if (!initTask.IsCompleted)
                {
                    Debug.LogError("[AuthIntegration] PlayFabAuthManager initialization timeout");
                    yield break;
                }

                if (!initTask.Result)
                {
                    Debug.LogError("[AuthIntegration] Failed to initialize PlayFabAuthManager");
                    yield break;
                }
            }

            OnStatusUpdate?.Invoke("PlayFab authentication manager ready");

            // Setup Sync Manager with proper sequencing
            if (_syncManager == null)
            {
                _syncManager = PlayerDataSyncManager.Instance;
            }

            if (_syncManager != null)
            {
                OnStatusUpdate?.Invoke("Initializing data sync manager...");

                if (!_syncManager.IsInitialized)
                {
                    bool syncInitialized = false;
                    bool initCallbackReceived = false;

                    _syncManager.Initialize(success =>
                    {
                        syncInitialized = success;
                        initCallbackReceived = true;
                        _syncManagerReady = success;
                    });

                    // Wait for sync manager initialization with timeout
                    float startTime = Time.time;
                    while (!initCallbackReceived && (Time.time - startTime) < _connectionTimeout)
                    {
                        yield return new WaitForSeconds(0.1f);
                    }

                    if (!initCallbackReceived)
                    {
                        Debug.LogWarning("[AuthIntegration] Sync manager initialization timeout - proceeding without it");
                        _syncManagerReady = false;
                    }
                    else if (!syncInitialized)
                    {
                        Debug.LogWarning("[AuthIntegration] Sync manager failed to initialize - proceeding without it");
                        _syncManagerReady = false;
                    }
                }
                else
                {
                    _syncManagerReady = true;
                }

                if (_syncManagerReady)
                {
                    OnStatusUpdate?.Invoke("Data sync manager ready");
                }
                else
                {
                    OnStatusUpdate?.Invoke("Data sync manager unavailable - offline mode");
                }
            }
            else
            {
                Debug.LogWarning("[AuthIntegration] PlayerDataSyncManager not found - proceeding without sync");
                _syncManagerReady = false;
            }
        }

        private void SetupEventSubscriptions()
        {
            if (_authManager != null)
            {
                _authManager.OnAuthenticationChanged += OnAuthenticationChanged;
            }

            if (_syncManager != null)
            {
                _syncManager.OnSyncCompleted += OnSyncCompleted;
                _syncManager.OnSyncProgress += OnSyncProgress;
                _syncManager.OnConnectionStateChanged += OnConnectionStateChanged;
            }
        }

        #endregion

        #region Authentication Flow

        private IEnumerator StartSilentLoginCoroutine()
        {
            OnStatusUpdate?.Invoke("Starting authentication...");

            // Check if already authenticated
            if (_authManager.IsAuthenticated)
            {
                OnStatusUpdate?.Invoke("Already authenticated");
                var existingResult = new AuthResult
                {
                    IsSuccess = true,
                    PlayFabId = _authManager.CurrentPlayFabId,
                    Provider = _authManager.CurrentAuthProvider
                };
                FetchPlayerIdentifiers(existingResult.PlayFabId);
                yield return StartCoroutine(HandleAuthenticationSuccessCoroutine(existingResult));
                yield break;
            }

            OnStatusUpdate?.Invoke("Connecting to PlayFab...");

            // Start async login with proper coroutine handling
            bool loginCompleted = false;
            AuthResult loginResult = null;

            // Start the async operation
            var loginTask = _authManager.LoginWithDeviceIDAsync();

            // Wait for completion with proper coroutine pattern
            while (!loginTask.IsCompleted)
            {
                yield return null;
            }

            try
            {
                loginResult = loginTask.Result;
                loginCompleted = true;
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[AuthIntegration] Login task failed: {ex.Message}");
                loginResult = AuthResult.Failure(ex.Message, AuthProvider.DeviceID);
                loginCompleted = true;
            }

            if (loginCompleted && loginResult != null)
            {
                yield return StartCoroutine(HandleLoginResultCoroutine(loginResult));
            }
            else
            {
                var failureResult = AuthResult.Failure("Login timeout or unknown error", AuthProvider.DeviceID);
                yield return StartCoroutine(HandleAuthenticationFailureCoroutine(failureResult));
            }
        }

        private void FetchPlayerIdentifiers(string playFabId)
        {
            PlayFabClientAPI.GetAccountInfo(new GetAccountInfoRequest
            {
                PlayFabId = playFabId
            },
            accountInfoResult =>
            {
                PlayFabAuthManager.masterPlayerId = accountInfoResult.AccountInfo.PlayFabId;
                PlayFabAuthManager.titlePlayerId = accountInfoResult.AccountInfo.TitleInfo.TitlePlayerAccount.Id;

                Debug.Log($"✅ Master ID: {PlayFabAuthManager.masterPlayerId}");
                Debug.Log($"✅ Title Player ID: {PlayFabAuthManager.titlePlayerId}");
            },
            error =>
            {
                Debug.LogError("❌ Failed to get account info: " + error.GenerateErrorReport());
            });
        }

        private IEnumerator HandleLoginResultCoroutine(AuthResult result)
        {
            _lastAuthResult = result;

            if (result.IsSuccess)
            {
                yield return StartCoroutine(HandleAuthenticationSuccessCoroutine(result));
            }
            else
            {
                yield return StartCoroutine(HandleAuthenticationFailureCoroutine(result));
            }
        }

        private IEnumerator HandleAuthenticationSuccessCoroutine(AuthResult result)
        {
            OnStatusUpdate?.Invoke("Authentication successful!");
            _authCompleted = true;

            // NOTIFY SYNC MANAGER IMMEDIATELY
            if (_syncManagerReady && _syncManager != null)
            {
                Debug.Log("[AuthIntegration] Notifying SyncManager of successful authentication");
                _syncManager.NotifyAuthenticationComplete(true);
            }

            if (result.IsNewlyCreated)
            {
                OnStatusUpdate?.Invoke("New account created - setting up profile...");
                yield return new WaitForSeconds(0.5f); // Give PlayFab time to process
            }

            // Load data after notifying sync manager
            if (_syncManagerReady && _syncManager != null)
            {
                OnStatusUpdate?.Invoke("Loading your data...");

                // Give sync manager time to reinitialize after auth notification
                yield return new WaitForSeconds(1f);

                // Now load data
                yield return StartCoroutine(LoadDataWithTimeoutCoroutine());
            }
            else
            {
                OnStatusUpdate?.Invoke("Connected - local data mode");
            }

            // Fire completion events
            OnAuthenticationComplete?.Invoke(true);
            OnAuthenticationResult?.Invoke(result);
        }

        private IEnumerator LoadDataWithTimeoutCoroutine()
        {
            bool loadingCompleted = false;
            SyncResult? syncResult = null;

            // Subscribe to sync completion
            System.Action<SyncResult> onSyncCompleted = (result) =>
            {
                syncResult = result;
                loadingCompleted = true;
            };

            _syncManager.OnSyncCompleted += onSyncCompleted;

            try
            {
                // Start the loading process
                yield return StartCoroutine(_syncManager.LoadAllChunksCoroutine());

                // Wait a bit more for any final sync operations
                float timeout = 10f;
                float startTime = Time.time;

                while (!loadingCompleted && (Time.time - startTime) < timeout)
                {
                    yield return new WaitForSeconds(0.1f);
                }

                if (loadingCompleted)
                {
                    string message = syncResult switch
                    {
                        SyncResult.Success => "Data loaded successfully",
                        SyncResult.PartialSuccess => "Data partially loaded",
                        SyncResult.NoConnection => "Using local data",
                        _ => "Data loading completed"
                    };
                    OnStatusUpdate?.Invoke(message);
                }
                else
                {
                    OnStatusUpdate?.Invoke("Data loading timeout - proceeding");
                }
            }
            finally
            {
                _syncManager.OnSyncCompleted -= onSyncCompleted;
            }
        }

        private IEnumerator HandleAuthenticationFailureCoroutine(AuthResult result)
        {
            OnStatusUpdate?.Invoke($"Connection failed: {result.ErrorMessage}");
            _authCompleted = true;

            // NOTIFY SYNC MANAGER OF FAILURE
            if (_syncManagerReady && _syncManager != null)
            {
                Debug.Log("[AuthIntegration] Notifying SyncManager of failed authentication");
                _syncManager.NotifyAuthenticationComplete(false);
            }

            // Attempt to load offline data
            if (_syncManagerReady && _syncManager != null)
            {
                OnStatusUpdate?.Invoke("Loading offline data...");

                // Load local data only
                //try
                //{
                    var localKeys = LocalStorageService.GetAllDataKeys();
                    if (localKeys.Count > 0)
                    {
                        // Load each chunk from local storage
                        foreach (var key in localKeys)
                        {
                            bool loadCompleted = false;
                            StartCoroutine(LocalStorageService.LoadDataCoroutine(key, data =>
                            {
                                loadCompleted = true;
                                // Data loaded, chunks should handle their own loading
                            }));

                            // Wait for this load to complete
                            float timeout = 2f;
                            float startTime = Time.time;
                            while (!loadCompleted && (Time.time - startTime) < timeout)
                            {
                                yield return null;
                            }
                        }
                        OnStatusUpdate?.Invoke($"Loaded {localKeys.Count} offline data chunks");
                    }
                    else
                    {
                        OnStatusUpdate?.Invoke("No offline data available");
                    }
                //}
                //catch (System.Exception ex)
                //{
                //    Debug.LogError($"[AuthIntegration] Failed to load offline data: {ex.Message}");
                //    OnStatusUpdate?.Invoke("Failed to load offline data");
                //}
            }

            OnStatusUpdate?.Invoke("Playing offline - progress will sync when connected");
            OnAuthenticationComplete?.Invoke(false);
            OnAuthenticationResult?.Invoke(result);
        }

        #endregion

        #region Event Handlers

        private void OnAuthenticationChanged(AuthResult result)
        {
            _lastAuthResult = result;
            OnAuthenticationResult?.Invoke(result);

            if (result.IsSuccess)
            {
                OnStatusUpdate?.Invoke("Authentication state changed - connected");

                // If sync manager is ready, notify it about the login state change
                if (_syncManagerReady && _syncManager != null)
                {
                    StartCoroutine(NotifySyncManagerLoginStateCoroutine(true));
                }
            }
            else
            {
                OnStatusUpdate?.Invoke($"Authentication state changed - disconnected: {result.ErrorMessage}");

                if (_syncManagerReady && _syncManager != null)
                {
                    StartCoroutine(NotifySyncManagerLoginStateCoroutine(false));
                }
            }
        }

        private IEnumerator NotifySyncManagerLoginStateCoroutine(bool isLoggedIn)
        {
            if (_syncManager == null) yield break;

            var task = _syncManager.OnLoginStateChangedAsync(isLoggedIn);
            while (!task.IsCompleted)
            {
                yield return null;
            }
        }

        private void OnSyncCompleted(SyncResult result)
        {
            string message = result switch
            {
                SyncResult.Success => "Data synced successfully",
                SyncResult.PartialSuccess => "Data partially synced",
                SyncResult.Failed => "Data sync failed",
                SyncResult.NoConnection => "Data saved locally",
                _ => "Unknown sync result"
            };

            OnStatusUpdate?.Invoke(message);
        }

        private void OnSyncProgress(string progressMessage)
        {
            OnStatusUpdate?.Invoke(progressMessage);
        }

        private void OnConnectionStateChanged(PlayerDataSyncManager.ConnectionState state)
        {
            string message = state switch
            {
                PlayerDataSyncManager.ConnectionState.Connected => "Connected to cloud",
                PlayerDataSyncManager.ConnectionState.Connecting => "Connecting to cloud...",
                PlayerDataSyncManager.ConnectionState.Disconnected => "Offline mode",
                PlayerDataSyncManager.ConnectionState.Failed => "Connection failed",
                _ => $"Connection state: {state}"
            };

            OnStatusUpdate?.Invoke(message);
        }

        #endregion

        #region Public API

        public bool IsAuthenticated => _authManager?.IsAuthenticated ?? false;
        public string CurrentPlayFabId => _authManager?.CurrentPlayFabId;
        public bool IsInitialized => _isInitialized && !_isDisposed;
        public bool IsSyncManagerReady => _syncManagerReady;
        public bool IsAuthCompleted => _authCompleted;

        public void RetryAuthentication()
        {
            if (_isInitialized && !_isDisposed)
            {
                OnStatusUpdate?.Invoke("Retrying authentication...");
                _authCompleted = false;
                StartCoroutine(StartSilentLoginCoroutine());
            }
        }

        public async Task<AuthResult> UpgradeAccountAsync(AuthProvider targetProvider, LinkAccountData linkData)
        {
            if (_isDisposed || _authManager == null)
            {
                return AuthResult.Failure("Service not available", targetProvider);
            }

            try
            {
                OnStatusUpdate?.Invoke($"Upgrading account to {targetProvider}...");
                var result = await _authManager.UpgradeAccountAsync(targetProvider, linkData);

                if (result.IsSuccess)
                {
                    OnStatusUpdate?.Invoke("Account upgrade successful!");
                }
                else
                {
                    OnStatusUpdate?.Invoke($"Account upgrade failed: {result.ErrorMessage}");
                }

                return result;
            }
            catch (Exception ex)
            {
                OnStatusUpdate?.Invoke($"Account upgrade failed: {ex.Message}");
                return AuthResult.Failure(ex.Message, targetProvider);
            }
        }

        public string GetAuthStatus()
        {
            if (_isDisposed) return "Disposed";
            if (_authManager == null) return "Auth Manager not found";

            var status = _authManager.GetAuthStatus();
            var syncStatus = _syncManagerReady ? "Sync Ready" : "Sync Unavailable";
            var authStatus = _authCompleted ? "Auth Complete" : "Auth Pending";

            return $"{status}, {syncStatus}, {authStatus}";
        }

        #endregion

        #region Async Compatibility

        public async Task<bool> InitializeAuthenticationAsync()
        {
            if (_isDisposed)
            {
                return false;
            }

            if (_isInitialized)
            {
                return true;
            }

            var tcs = new TaskCompletionSource<bool>();

            StartCoroutine(InitializeWithCallbackCoroutine(success => tcs.SetResult(success)));

            return await tcs.Task;
        }

        private IEnumerator InitializeWithCallbackCoroutine(Action<bool> onComplete)
        {
            yield return StartCoroutine(InitializeAuthenticationCoroutine());
            onComplete?.Invoke(_isInitialized);
        }

        public async Task<bool> RetryAuthenticationAsync()
        {
            if (_isDisposed || !_isInitialized)
            {
                return false;
            }

            var tcs = new TaskCompletionSource<bool>();

            StartCoroutine(RetryWithCallbackCoroutine(success => tcs.SetResult(success)));

            return await tcs.Task;
        }

        private IEnumerator RetryWithCallbackCoroutine(Action<bool> onComplete)
        {
            _authCompleted = false;
            yield return StartCoroutine(StartSilentLoginCoroutine());
            onComplete?.Invoke(_authManager?.IsAuthenticated ?? false);
        }

        #endregion

        #region Cleanup

        public void Dispose()
        {
            if (_isDisposed) return;

            // Cleanup event subscriptions
            if (_authManager != null)
            {
                _authManager.OnAuthenticationChanged -= OnAuthenticationChanged;
            }

            if (_syncManager != null)
            {
                _syncManager.OnSyncCompleted -= OnSyncCompleted;
                _syncManager.OnSyncProgress -= OnSyncProgress;
                _syncManager.OnConnectionStateChanged -= OnConnectionStateChanged;
            }

            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = null;

            _authManager = null;
            _syncManager = null;

            _isDisposed = true;
            _isInitialized = false;
        }

        #endregion

        #region Legacy Support

        public void InitializeAuthentication()
        {
            StartCoroutine(InitializeAuthenticationCoroutine());
        }

        #endregion
    }
}