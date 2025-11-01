using Nukebox.Games.Playfab.Enum;
using Nukebox.Games.Playfab.Interface;
using Nukebox.Games.Playfab.Model;
using Nukebox.Games.Playfab.ScriptableObjects;
using PlayFab;
using PlayFab.ClientModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Nukebox.Games.Playfab.Controller
{
    public class PlayFabAuthManager : Singleton<PlayFabAuthManager>, IDisposable
    {
        [Header("Configuration")]
        [SerializeField] private PlayFabConfig _config;
        [SerializeField] private bool _initializeOnStart = true;
        [SerializeField] private bool _integrateWithSyncManager = true;

        private IAuthProviderFactory _providerFactory;
        private IPlayerDataSyncManager _syncManager;

        private readonly Dictionary<AuthProvider, IAuthProvider> _availableProviders = new Dictionary<AuthProvider, IAuthProvider>();
        private IAuthProvider _currentProvider;
        private bool _isInitialized = false;
        private bool _isDisposed = false;
        public static string masterPlayerId;
        public static string titlePlayerId;
        private readonly object _stateLock = new object();

        public bool IsInitialized
        {
            get
            {
                lock (_stateLock)
                {
                    return _isInitialized;
                }
            }
        }

        public bool IsAuthenticated => _currentProvider?.IsAuthenticated ?? false;
        public string CurrentPlayFabId => _currentProvider?.CurrentPlayFabId;
        public AuthProvider CurrentAuthProvider => _currentProvider?.ProviderType ?? AuthProvider.DeviceID;

        public event Action<AuthResult> OnAuthenticationChanged;
        public event Action<AccountUpgradeInfo> OnAccountUpgradeAvailable;

        #region Unity Lifecycle

        protected override void Awake()
        {
            base.Awake();

            if (_config == null)
            {
                _config = Resources.Load<PlayFabConfig>("PlayFabConfig");
                if (_config == null)
                {
                    _config = CreateDefaultConfig();
                }
            }
        }

        private void Start()
        {
            if (_initializeOnStart)
            {
                _ = InitializeAsync();
            }
        }

        protected void OnDestroy()
        {
            Dispose();
        }

        #endregion

        #region Initialization

        public async Task<bool> InitializeAsync(IAuthProviderFactory providerFactory = null, IPlayerDataSyncManager syncManager = null)
        {
            if (_isDisposed)
            {
                return false;
            }

            lock (_stateLock)
            {
                if (_isInitialized)
                {
                    return true;
                }
            }

            try
            {
                _providerFactory = providerFactory ?? new DefaultAuthProviderFactory();
                _syncManager = syncManager;

                await SetupProvidersAsync();

                lock (_stateLock)
                {
                    _isInitialized = true;
                }

                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        private async Task SetupProvidersAsync()
        {
            try
            {
                var deviceProvider = await _providerFactory.CreateProviderAsync(AuthProvider.DeviceID, gameObject);
                if (deviceProvider != null)
                {
                    RegisterProvider(deviceProvider);
                    _currentProvider = deviceProvider;
                }

                if (_config.enableGooglePlayAuth)
                {
                    var googleProvider = await _providerFactory.CreateProviderAsync(AuthProvider.GooglePlay, gameObject);
                    if (googleProvider != null)
                    {
                        RegisterProvider(googleProvider);
                    }
                }
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        private void RegisterProvider(IAuthProvider provider)
        {
            if (provider == null) return;

            _availableProviders[provider.ProviderType] = provider;
            provider.OnAuthStateChanged += OnProviderAuthStateChanged;
        }

        #endregion

        #region Authentication Methods

        public async Task<AuthResult> LoginWithDeviceIDAsync()
        {
            if (!EnsureInitialized())
            {
                return AuthResult.Failure("Auth manager not initialized", AuthProvider.DeviceID);
            }

            try
            {
                if (!_availableProviders.TryGetValue(AuthProvider.DeviceID, out var deviceProvider))
                {
                    return AuthResult.Failure("Device ID provider not available", AuthProvider.DeviceID);
                }

                _currentProvider = deviceProvider;

                var result = await LoginAsync(deviceProvider);

                if (result.IsSuccess)
                {
                    await HandleSuccessfulLogin(result);
                }

                return result;
            }
            catch (Exception ex)
            {
                return AuthResult.Failure(ex.Message, AuthProvider.DeviceID);
            }
        }

        private async Task<AuthResult> LoginAsync(IAuthProvider provider)
        {
            return await ErrorHandler.ExecuteWithRetryAsync(
                async () =>
                {
                    var tcs = new TaskCompletionSource<AuthResult>();

                    provider.Login(result => tcs.SetResult(result));

                    return await tcs.Task;
                },
                maxRetries: _config.maxRetryAttempts,
                delay: TimeSpan.FromSeconds(_config.retryDelaySeconds)
            );
        }

        private async Task HandleSuccessfulLogin(AuthResult result)
        {
            CheckAccountUpgradeOptions();

            if (_integrateWithSyncManager && _syncManager != null)
            {
                await _syncManager.OnLoginStateChangedAsync(true);
            }

            if (result.IsSuccess)
            {
                FetchPlayerIdentifiers(result.PlayFabId);
            }

            if (result.IsNewlyCreated)
            {
                await HandleNewAccountCreated(result);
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
                masterPlayerId = accountInfoResult.AccountInfo.PlayFabId;
                titlePlayerId = accountInfoResult.AccountInfo.TitleInfo.TitlePlayerAccount.Id;

                Debug.Log($"✅ Master ID: {masterPlayerId}");
                Debug.Log($"✅ Title Player ID: {titlePlayerId}");
            },
            error =>
            {
                Debug.LogError("❌ Failed to get account info: " + error.GenerateErrorReport());
            });
        }

        private async Task HandleNewAccountCreated(AuthResult result)
        {
            await Task.CompletedTask;
        }

        #endregion

        #region Account Management

        public async Task<AuthResult> UpgradeAccountAsync(AuthProvider targetProvider, LinkAccountData linkData)
        {
            if (!IsAuthenticated)
            {
                return AuthResult.Failure("Must be logged in to upgrade account", targetProvider);
            }

            if (!_currentProvider.CanLinkTo(targetProvider))
            {
                return AuthResult.Failure($"Cannot link to {targetProvider} from {_currentProvider.ProviderType}", targetProvider);
            }

            try
            {
                var result = await LinkAccountAsync(linkData);

                if (result.IsSuccess)
                {
                    CheckAccountUpgradeOptions();
                }

                return result;
            }
            catch (Exception ex)
            {
                return AuthResult.Failure(ex.Message, targetProvider);
            }
        }

        private async Task<AuthResult> LinkAccountAsync(LinkAccountData linkData)
        {
            return await ErrorHandler.ExecuteWithRetryAsync(
                async () =>
                {
                    var tcs = new TaskCompletionSource<AuthResult>();

                    _currentProvider.LinkAccount(linkData, result => tcs.SetResult(result));

                    return await tcs.Task;
                },
                maxRetries: _config.maxRetryAttempts
            );
        }

        private void CheckAccountUpgradeOptions()
        {
            try
            {
                var upgradeInfo = GetAccountUpgradeInfo();

                if (upgradeInfo.CanUpgrade)
                {
                    OnAccountUpgradeAvailable?.Invoke(upgradeInfo);
                }
            }
            catch (Exception ex)
            {
            }
        }

        public AccountUpgradeInfo GetAccountUpgradeInfo()
        {
            var info = new AccountUpgradeInfo
            {
                CurrentProvider = CurrentAuthProvider,
                IsAnonymous = CurrentAuthProvider == AuthProvider.DeviceID,
                CanUpgrade = false
            };

            if (IsAuthenticated && _currentProvider != null)
            {
                foreach (AuthProvider provider in System.Enum.GetValues(typeof(AuthProvider)))
                {
                    if (_currentProvider.CanLinkTo(provider))
                    {
                        info.AvailableProviders.Add(provider);
                    }
                }

                info.CanUpgrade = info.AvailableProviders.Count > 0;
            }

            return info;
        }

        #endregion

        #region Event Handling

        private void OnProviderAuthStateChanged(AuthResult result)
        {
            try
            {
                OnAuthenticationChanged?.Invoke(result);
            }
            catch (Exception ex)
            {
            }
        }

        #endregion

        #region Utility Methods

        private bool EnsureInitialized()
        {
            lock (_stateLock)
            {
                if (!_isInitialized)
                {
                    return false;
                }
                return true;
            }
        }

        private PlayFabConfig CreateDefaultConfig()
        {
            var config = ScriptableObject.CreateInstance<PlayFabConfig>();
            config.maxRetryAttempts = 3;
            config.retryDelaySeconds = 2f;
            config.enableGooglePlayAuth = false;
            return config;
        }

        public string GetAuthStatus()
        {
            if (_isDisposed) return "Disposed";

            lock (_stateLock)
            {
                if (!_isInitialized) return "Not initialized";
            }

            if (!IsAuthenticated) return "Not authenticated";

            return $"Provider: {CurrentAuthProvider}, PlayFabId: {CurrentPlayFabId}";
        }

        #endregion

        #region Cleanup and Disposal

        public void Dispose()
        {
            if (_isDisposed) return;

            try
            {
                CleanupEventSubscriptions();
                CleanupProviders();
                ClearCollections();
            }
            catch (Exception ex)
            {
            }
            finally
            {
                lock (_stateLock)
                {
                    _isDisposed = true;
                    _isInitialized = false;
                }
            }
        }

        private void CleanupEventSubscriptions()
        {
            try
            {
                foreach (var provider in _availableProviders.Values)
                {
                    if (provider != null)
                    {
                        provider.OnAuthStateChanged -= OnProviderAuthStateChanged;
                    }
                }
            }
            catch (Exception ex)
            {
            }
        }

        private void CleanupProviders()
        {
            try
            {
                foreach (var provider in _availableProviders.Values)
                {
                    if (provider is MonoBehaviour providerMono && providerMono != null)
                    {
                        Destroy(providerMono.gameObject);
                    }
                }
            }
            catch (Exception ex)
            {
            }
        }

        private void ClearCollections()
        {
            try
            {
                _availableProviders?.Clear();
                _currentProvider = null;
            }
            catch (Exception ex)
            {
            }
        }

        #endregion
    }

    #region Supporting Classes

    public interface IAuthProviderFactory
    {
        Task<IAuthProvider> CreateProviderAsync(AuthProvider providerType, GameObject hostObject);
    }

    public class DefaultAuthProviderFactory : IAuthProviderFactory
    {
        public async Task<IAuthProvider> CreateProviderAsync(AuthProvider providerType, GameObject hostObject)
        {
            await Task.CompletedTask;

            switch (providerType)
            {
                case AuthProvider.DeviceID:
                    var deviceProvider = hostObject.GetComponent<DeviceIDAuthProvider>();
                    if (deviceProvider == null)
                    {
                        deviceProvider = hostObject.AddComponent<DeviceIDAuthProvider>();
                    }
                    return deviceProvider;

                case AuthProvider.GooglePlay:
                    return null;

                default:
                    return null;
            }
        }
    }

    public interface IPlayerDataSyncManager
    {
        Task OnLoginStateChangedAsync(bool isLoggedIn);
    }

    public static class ErrorHandler
    {
        public static async Task<T> ExecuteWithRetryAsync<T>(
            Func<Task<T>> operation,
            int maxRetries = 3,
            TimeSpan? delay = null)
        {
            var actualDelay = delay ?? TimeSpan.FromSeconds(1);

            for (int attempt = 0; attempt <= maxRetries; attempt++)
            {
                try
                {
                    return await operation();
                }
                catch (Exception ex) when (attempt < maxRetries && IsRetryableException(ex))
                {
                    await Task.Delay(actualDelay);
                    actualDelay = TimeSpan.FromMilliseconds(actualDelay.TotalMilliseconds * 2);
                }
            }

            throw new InvalidOperationException($"Operation failed after {maxRetries + 1} attempts");
        }

        private static bool IsRetryableException(Exception ex)
        {
            return ex is System.Net.Http.HttpRequestException ||
                   ex is TaskCanceledException ||
                   ex is System.Net.Sockets.SocketException ||
                   (ex.Message?.Contains("network") == true) ||
                   (ex.Message?.Contains("timeout") == true);
        }
    }

    #endregion
}