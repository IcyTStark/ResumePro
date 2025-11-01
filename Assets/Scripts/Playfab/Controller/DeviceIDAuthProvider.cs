using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Playfab.Enum;
using Nukebox.Games.Playfab.Interface;
using Nukebox.Games.Playfab.Model;
using Nukebox.Games.Playfab.ScriptableObjects;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine;

namespace Nukebox.Games.Playfab.Controller
{
    /// <summary>
    /// Refactored Device ID authentication provider with proper cleanup and async support
    /// </summary>
    public class DeviceIDAuthProvider : MonoBehaviour, IAuthProvider, IDisposable
    {
        [Header("Configuration")]
        [SerializeField] private PlayFabConfig _config;
        [SerializeField] private bool _autoLoginOnStart = true;

        // State management
        private bool _isLoggingIn = false;
        private bool _isDisposed = false;
        private CancellationTokenSource _cancellationTokenSource;

        // Thread safety
        private readonly object _stateLock = new object();

        // Coroutine tracking
        private readonly List<Coroutine> _activeCoroutines = new List<Coroutine>();

        // Properties
        public AuthProvider ProviderType => AuthProvider.DeviceID;

        public bool IsAuthenticated
        {
            get
            {
                lock (_stateLock)
                {
                    return !_isDisposed && PlayFabClientAPI.IsClientLoggedIn();
                }
            }
        }

        public string CurrentPlayFabId { get; private set; }

        // Events
        public event Action<AuthResult> OnAuthStateChanged;

        #region Unity Lifecycle

        private void Awake()
        {
            InitializeComponent();
        }

        private void Start()
        {
            if (_autoLoginOnStart && !_isDisposed)
            {
                _ = LoginAsync();
            }
        }

        private void OnDestroy()
        {
            Dispose();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                // App is being paused - clean up resources
                CancelActiveOperations();
            }
        }

        #endregion

        #region Initialization

        private void InitializeComponent()
        {
            // Load configuration if not assigned
            if (_config == null)
            {
                _config = Resources.Load<PlayFabConfig>("PlayFabConfig");
                if (_config == null)
                {
                    Debug.LogWarning("[DeviceIDAuthProvider] No PlayFabConfig found. Using defaults.");
                }
            }

            _cancellationTokenSource = new CancellationTokenSource();
        }

        #endregion

        #region Authentication Methods

        /// <summary>
        /// Async login method (modern approach)
        /// </summary>
        public async Task<AuthResult> LoginAsync()
        {
            if (_isDisposed)
            {
                return AuthResult.Failure("Provider is disposed", ProviderType);
            }

            lock (_stateLock)
            {
                if (_isLoggingIn)
                {
                    Debug.LogWarning("[DeviceIDAuthProvider] Login already in progress");
                    return AuthResult.Failure("Login already in progress", ProviderType);
                }

                if (IsAuthenticated)
                {
                    Debug.Log("[DeviceIDAuthProvider] Already authenticated");
                    return AuthResult.Success(CurrentPlayFabId, ProviderType);
                }

                _isLoggingIn = true;
            }

            try
            {
                Debug.Log("[DeviceIDAuthProvider] Starting device ID login...");

                var result = await AttemptLoginWithRetryAsync();

                return result;
            }
            catch (OperationCanceledException)
            {
                Debug.LogWarning("[DeviceIDAuthProvider] Login operation was cancelled");
                return AuthResult.Failure("Login cancelled", ProviderType);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DeviceIDAuthProvider] Login failed with exception: {ex.Message}");
                return AuthResult.Failure(ex.Message, ProviderType);
            }
            finally
            {
                lock (_stateLock)
                {
                    _isLoggingIn = false;
                }
            }
        }

        /// <summary>
        /// Legacy callback-based login for backward compatibility
        /// </summary>
        public void Login(Action<AuthResult> onComplete)
        {
            if (_isDisposed)
            {
                onComplete?.Invoke(AuthResult.Failure("Provider is disposed", ProviderType));
                return;
            }

            _ = LoginAsyncWrapper(onComplete);
        }

        private async Task LoginAsyncWrapper(Action<AuthResult> onComplete)
        {
            try
            {
                var result = await LoginAsync();
                onComplete?.Invoke(result);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DeviceIDAuthProvider] Login wrapper failed: {ex.Message}");
                onComplete?.Invoke(AuthResult.Failure(ex.Message, ProviderType));
            }
        }

        /// <summary>
        /// Attempt login with retry logic and exponential backoff
        /// </summary>
        private async Task<AuthResult> AttemptLoginWithRetryAsync()
        {
            var maxRetries = _config?.maxRetryAttempts ?? 3;
            var baseDelay = _config?.retryDelaySeconds ?? 2f;

            for (int attempt = 0; attempt <= maxRetries; attempt++)
            {
                _cancellationTokenSource.Token.ThrowIfCancellationRequested();

                try
                {
                    var result = await AttemptSingleLoginAsync();

                    if (result.IsSuccess)
                    {
                        await HandleLoginSuccess(result);
                        return result;
                    }

                    // Check if we should retry
                    if (attempt < maxRetries && IsRetryableError(result.ErrorMessage))
                    {
                        var delay = TimeSpan.FromSeconds(baseDelay * Math.Pow(2, attempt));
                        Debug.Log($"[DeviceIDAuthProvider] Retrying login in {delay.TotalSeconds}s... (Attempt {attempt + 1}/{maxRetries})");

                        await Task.Delay(delay, _cancellationTokenSource.Token);
                        continue;
                    }

                    // Max retries reached or non-retryable error
                    await HandleLoginFailure(result);
                    return result;
                }
                catch (OperationCanceledException)
                {
                    throw; // Re-throw cancellation
                }
                catch (Exception ex)
                {
                    if (attempt < maxRetries)
                    {
                        Debug.LogWarning($"[DeviceIDAuthProvider] Login attempt {attempt + 1} failed: {ex.Message}. Retrying...");
                        var delay = TimeSpan.FromSeconds(baseDelay * Math.Pow(2, attempt));
                        await Task.Delay(delay, _cancellationTokenSource.Token);
                        continue;
                    }

                    return AuthResult.Failure(ex.Message, ProviderType);
                }
            }

            return AuthResult.Failure("Max retry attempts exceeded", ProviderType);
        }

        /// <summary>
        /// Single login attempt
        /// </summary>
        private async Task<AuthResult> AttemptSingleLoginAsync()
        {
            var tcs = new TaskCompletionSource<AuthResult>();

            // Register for cancellation
            using (var registration = _cancellationTokenSource.Token.Register(() =>
                tcs.TrySetCanceled(_cancellationTokenSource.Token)))
            {
                var request = new LoginWithCustomIDRequest
                {
                    CustomId = GetDeviceIdentifier(),
                    CreateAccount = _config?.createAccountIfNotExists ?? true,
                    InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
                    {
                        GetPlayerProfile = true
                    }
                };

                PlayFabClientAPI.LoginWithCustomID(request,
                    result =>
                    {
                        var authResult = CreateSuccessResult(result);
                        PlayerPrefs.SetString("CurrentPlayFabId", result.PlayFabId);
                        PlayerPrefs.Save();
                        tcs.TrySetResult(authResult);
                    },
                    error =>
                    {
                        var authResult = AuthResult.Failure(error.ErrorMessage, ProviderType);                       
                        tcs.TrySetResult(authResult);
                    });

                return await tcs.Task;
            }
        }

        private AuthResult CreateSuccessResult(LoginResult result)
        {
            CurrentPlayFabId = result.PlayFabId;
            string displayName = result.InfoResultPayload?.PlayerProfile?.DisplayName;
            bool isNewlyCreated = result.NewlyCreated;

            return AuthResult.Success(CurrentPlayFabId, ProviderType, isNewlyCreated, displayName);
        }

        private async Task HandleLoginSuccess(AuthResult result)
        {
            Debug.Log($"[DeviceIDAuthProvider] Login successful! PlayFabId: {CurrentPlayFabId}, New: {result.IsNewlyCreated}");

            try
            {
                OnAuthStateChanged?.Invoke(result);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DeviceIDAuthProvider] Error in success handler: {ex.Message}");
            }

            await Task.CompletedTask;
        }

        private async Task HandleLoginFailure(AuthResult result)
        {
            Debug.LogError($"[DeviceIDAuthProvider] Login failed permanently: {result.ErrorMessage}");

            try
            {
                OnAuthStateChanged?.Invoke(result);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DeviceIDAuthProvider] Error in failure handler: {ex.Message}");
            }

            await Task.CompletedTask;
        }

        #endregion

        #region Device Identification

        /// <summary>
        /// Generate a consistent device identifier with fallback mechanisms
        /// </summary>
        private string GetDeviceIdentifier()
        {
            try
            {
                // Try to get a persistent device ID
                string deviceId = SystemInfo.deviceUniqueIdentifier;

                // Fallback for platforms where deviceUniqueIdentifier might not be reliable
                if (string.IsNullOrEmpty(deviceId) || deviceId == SystemInfo.unsupportedIdentifier)
                {
                    deviceId = GetOrCreatePersistentDeviceId();
                }

                return deviceId;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DeviceIDAuthProvider] Failed to get device identifier: {ex.Message}");
                return GetOrCreatePersistentDeviceId();
            }
        }

        private string GetOrCreatePersistentDeviceId()
        {
            const string DEVICE_ID_KEY = "PlayFab_DeviceID";

            try
            {
                string deviceId = PlayerPrefs.GetString(DEVICE_ID_KEY, string.Empty);

                if (string.IsNullOrEmpty(deviceId))
                {
                    // Generate new unique ID
                    deviceId = $"device_{Guid.NewGuid():N}";
                    PlayerPrefs.SetString(DEVICE_ID_KEY, deviceId);
                    PlayerPrefs.Save();
                    Debug.Log($"[DeviceIDAuthProvider] Generated new device ID: {deviceId}");
                }

                return deviceId;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DeviceIDAuthProvider] Failed to get/create persistent device ID: {ex.Message}");
                // Last resort - generate temporary ID
                return $"temp_{Guid.NewGuid():N}";
            }
        }

        #endregion

        #region Account Linking

        public bool CanLinkTo(AuthProvider targetProvider)
        {
            if (_isDisposed || !IsAuthenticated)
                return false;

            // Device ID can be linked to any other provider except itself
            return targetProvider != AuthProvider.DeviceID;
        }

        public void LinkAccount(LinkAccountData linkData, Action<AuthResult> onComplete)
        {
            if (_isDisposed)
            {
                onComplete?.Invoke(AuthResult.Failure("Provider is disposed", ProviderType));
                return;
            }

            _ = LinkAccountAsync(linkData, onComplete);
        }

        private async Task LinkAccountAsync(LinkAccountData linkData, Action<AuthResult> onComplete)
        {
            if (!IsAuthenticated)
            {
                onComplete?.Invoke(AuthResult.Failure("Must be logged in to link accounts", ProviderType));
                return;
            }

            try
            {
                Debug.Log($"[DeviceIDAuthProvider] Linking account to {linkData.TargetProvider}...");

                var result = await PerformAccountLinking(linkData);
                onComplete?.Invoke(result);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DeviceIDAuthProvider] Account linking failed: {ex.Message}");
                onComplete?.Invoke(AuthResult.Failure(ex.Message, linkData.TargetProvider));
            }
        }

        private async Task<AuthResult> PerformAccountLinking(LinkAccountData linkData)
        {
            return linkData.TargetProvider switch
            {
                AuthProvider.StudioAccount => await LinkStudioAccountAsync(linkData),
                AuthProvider.GooglePlay => await LinkGooglePlayAccountAsync(linkData),
                AuthProvider.Email => await LinkEmailAccountAsync(linkData),
                AuthProvider.Facebook => await LinkFacebookAccountAsync(linkData),
                _ => AuthResult.Failure($"Linking to {linkData.TargetProvider} not implemented yet", linkData.TargetProvider)
            };
        }

        private async Task<AuthResult> LinkStudioAccountAsync(LinkAccountData linkData)
        {
            var tcs = new TaskCompletionSource<AuthResult>();

            var request = new LinkCustomIDRequest
            {
                CustomId = $"studio_{linkData.Identifier}",
                ForceLink = false
            };

            PlayFabClientAPI.LinkCustomID(request,
                result =>
                {
                    Debug.Log("[DeviceIDAuthProvider] Successfully linked studio account");
                    tcs.SetResult(AuthResult.Success(CurrentPlayFabId, AuthProvider.StudioAccount));
                },
                error =>
                {
                    Debug.LogError($"[DeviceIDAuthProvider] Failed to link studio account: {error.ErrorMessage}");
                    tcs.SetResult(AuthResult.Failure(error.ErrorMessage, AuthProvider.StudioAccount));
                });

            return await tcs.Task;
        }

        private async Task<AuthResult> LinkGooglePlayAccountAsync(LinkAccountData linkData)
        {
            if (string.IsNullOrEmpty(linkData.AccessToken))
            {
                return AuthResult.Failure("Google Play access token required", AuthProvider.GooglePlay);
            }

            var tcs = new TaskCompletionSource<AuthResult>();

            var request = new LinkGoogleAccountRequest
            {
                ServerAuthCode = linkData.AccessToken,
                ForceLink = false
            };

            PlayFabClientAPI.LinkGoogleAccount(request,
                result =>
                {
                    Debug.Log("[DeviceIDAuthProvider] Successfully linked Google Play account");
                    tcs.SetResult(AuthResult.Success(CurrentPlayFabId, AuthProvider.GooglePlay));
                },
                error =>
                {
                    Debug.LogError($"[DeviceIDAuthProvider] Failed to link Google Play account: {error.ErrorMessage}");
                    tcs.SetResult(AuthResult.Failure(error.ErrorMessage, AuthProvider.GooglePlay));
                });

            return await tcs.Task;
        }

        private async Task<AuthResult> LinkEmailAccountAsync(LinkAccountData linkData)
        {
            if (string.IsNullOrEmpty(linkData.Identifier) || string.IsNullOrEmpty(linkData.Password))
            {
                return AuthResult.Failure("Email and password required", AuthProvider.Email);
            }

            var tcs = new TaskCompletionSource<AuthResult>();

            var request = new AddUsernamePasswordRequest
            {
                Email = linkData.Identifier,
                Password = linkData.Password,
                Username = linkData.Identifier.Split('@')[0]
            };

            PlayFabClientAPI.AddUsernamePassword(request,
                result =>
                {
                    Debug.Log("[DeviceIDAuthProvider] Successfully linked email account");
                    tcs.SetResult(AuthResult.Success(CurrentPlayFabId, AuthProvider.Email));
                },
                error =>
                {
                    Debug.LogError($"[DeviceIDAuthProvider] Failed to link email account: {error.ErrorMessage}");
                    tcs.SetResult(AuthResult.Failure(error.ErrorMessage, AuthProvider.Email));
                });

            return await tcs.Task;
        }

        private async Task<AuthResult> LinkFacebookAccountAsync(LinkAccountData linkData)
        {
            if (string.IsNullOrEmpty(linkData.AccessToken))
            {
                return AuthResult.Failure("Facebook access token required", AuthProvider.Facebook);
            }

            var tcs = new TaskCompletionSource<AuthResult>();

            var request = new LinkFacebookAccountRequest
            {
                AccessToken = linkData.AccessToken,
                ForceLink = false
            };

            PlayFabClientAPI.LinkFacebookAccount(request,
                result =>
                {
                    Debug.Log("[DeviceIDAuthProvider] Successfully linked Facebook account");
                    tcs.SetResult(AuthResult.Success(CurrentPlayFabId, AuthProvider.Facebook));
                },
                error =>
                {
                    Debug.LogError($"[DeviceIDAuthProvider] Failed to link Facebook account: {error.ErrorMessage}");
                    tcs.SetResult(AuthResult.Failure(error.ErrorMessage, AuthProvider.Facebook));
                });

            return await tcs.Task;
        }

        #endregion

        #region Logout

        public void Logout()
        {
            if (_isDisposed)
                return;

            try
            {
                if (IsAuthenticated)
                {
                    PlayFabClientAPI.ForgetAllCredentials();
                    CurrentPlayFabId = null;

                    Debug.Log("[DeviceIDAuthProvider] Logged out");

                    var result = AuthResult.Failure("Logged out", ProviderType);
                    OnAuthStateChanged?.Invoke(result);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DeviceIDAuthProvider] Error during logout: {ex.Message}");
            }
        }

        #endregion

        #region Utility Methods

        private bool IsRetryableError(string errorMessage)
        {
            if (string.IsNullOrEmpty(errorMessage))
                return false;

            var retryableKeywords = new[]
            {
                "network", "timeout", "connection", "unavailable",
                "internal server", "service unavailable"
            };

            var lowerError = errorMessage.ToLower();
            return Array.Exists(retryableKeywords, keyword => lowerError.Contains(keyword));
        }

        private void CancelActiveOperations()
        {
            try
            {
                _cancellationTokenSource?.Cancel();

                // Stop all active coroutines
                foreach (var coroutine in _activeCoroutines.ToArray())
                {
                    if (coroutine != null)
                    {
                        StopCoroutine(coroutine);
                    }
                }
                _activeCoroutines.Clear();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DeviceIDAuthProvider] Error cancelling operations: {ex.Message}");
            }
        }

        #endregion

        #region Cleanup and Disposal

        public void Dispose()
        {
            if (_isDisposed)
                return;

            Debug.Log("[DeviceIDAuthProvider] Disposing...");

            try
            {
                CancelActiveOperations();
                CleanupResources();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DeviceIDAuthProvider] Error during disposal: {ex.Message}");
            }
            finally
            {
                _isDisposed = true;
                Debug.Log("[DeviceIDAuthProvider] Disposed successfully");
            }
        }

        private void CleanupResources()
        {
            try
            {
                // Cancel any pending operations
                _cancellationTokenSource?.Cancel();
                _cancellationTokenSource?.Dispose();
                _cancellationTokenSource = null;

                // Clear state
                CurrentPlayFabId = null;

                lock (_stateLock)
                {
                    _isLoggingIn = false;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DeviceIDAuthProvider] Error cleaning up resources: {ex.Message}");
            }
        }

        #endregion

    }
}