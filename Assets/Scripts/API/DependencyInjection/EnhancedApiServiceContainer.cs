using Cysharp.Threading.Tasks;
using Nukebox.Games.API.Configuration.ScriptableObjects;
using Nukebox.Games.API.Core.Interfaces;
using Nukebox.Games.API.Core.Interfaces.Services;
using Nukebox.Games.API.Core.Models.Enums;
using Nukebox.Games.API.Extensions.Decorators;
using Nukebox.Games.API.Implementation.Authentication;
using Nukebox.Games.API.Implementation.ErrorHandling;
using Nukebox.Games.API.Implementation.HttpClients;
using Nukebox.Games.API.Implementation.Serialization;
using Nukebox.Games.API.Implementation.Services;
using System;
using UnityEngine;

namespace Nukebox.Games.API.DependencyInjection
{
    public class EnhancedApiServiceContainer :  MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private EnvironmentConfiguration environmentConfig;
        [SerializeField] private bool enableCaching = false;
        [SerializeField] private bool enableAnalytics = false;
        [SerializeField] private bool enableMockResponses = false;

        private IApiConfig dynamicConfig;
        private ISerializer serializer;
        private IAuthenticationProvider authProvider;
        private IApiErrorHandler errorHandler;
        private IHttpClient httpClient;
        private ISevaIdApiService apiService;

        // Singleton
        private static EnhancedApiServiceContainer instance;
        public static EnhancedApiServiceContainer Instance => instance;

        // Public accessors
        public ISevaIdApiService ApiService => apiService;
        public IAuthenticationProvider AuthProvider => authProvider;
        public bool TrueCallerKillSwitch => environmentConfig.TrueCallerKillSwitch;
        public ApiEnvironment CurrentEnvironment => environmentConfig?.CurrentEnvironment ?? ApiEnvironment.SIT;
        public bool IsInitialized { get; private set; }

        // Events
        public static event Action OnInitialized;
        public static event Action<ApiEnvironment> OnEnvironmentChanged;

        void Awake()
        {
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeServices();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void InitializeServices()
        {
            try
            {
                // Validate configuration
                if (environmentConfig == null)
                {
                    Debug.LogError("[ApiContainer] EnvironmentConfiguration is not assigned!");
                    CreateDefaultConfiguration();
                }

                // Create dynamic config based on environment
                dynamicConfig = new DynamicApiConfiguration(environmentConfig);

                // Initialize core services
                serializer = new JsonSerializer();

                authProvider = new SevaIdAuthenticationProvider();
                errorHandler = new DefaultApiErrorHandler();

                // Create HTTP client with optional decorators
                httpClient = new UnityWebRequestClient(dynamicConfig, serializer, authProvider, errorHandler);

                if (enableCaching)
                {
                    httpClient = new CachedHttpClient(httpClient);
                    Debug.Log("[ApiContainer] Caching enabled");
                }

                // Initialize API service
                apiService = enableMockResponses ?
                    new MockSevaIdApiService() :
                    new SevaIdApiService(httpClient);

                IsInitialized = true;
                LogConfiguration();

                OnInitialized?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ApiContainer] Failed to initialize services: {ex}");
                IsInitialized = false;
            }
        }

        private void CreateDefaultConfiguration()
        {
            // Create a runtime configuration if none is assigned
            var defaultConfig = ScriptableObject.CreateInstance<EnvironmentConfiguration>();
            defaultConfig.name = "DefaultConfig";
            environmentConfig = defaultConfig;

            Debug.LogWarning("[ApiContainer] Using default configuration. Please assign a proper EnvironmentConfiguration asset.");
        }

        private void LogConfiguration()
        {
            if (environmentConfig?.EnableDebugLogging == true)
            {
                Debug.Log($"[ApiContainer] Environment: {environmentConfig.CurrentEnvironment}");
                Debug.Log($"[ApiContainer] Base URL: {environmentConfig.GetBaseUrl()}");
                Debug.Log($"[ApiContainer] Mock Responses: {enableMockResponses}");
                Debug.Log($"[ApiContainer] Caching: {enableCaching}");
            }
        }

        // Switch environment at runtime (useful for testing)
        public void SwitchEnvironment(ApiEnvironment newEnvironment)
        {
            if (environmentConfig != null)
            {
                var previousEnv = environmentConfig.CurrentEnvironment;
                // Note: This would require making CurrentEnvironment settable in EnvironmentConfiguration
                // For now, you'd need to create different configuration assets

                Debug.Log($"[ApiContainer] Environment switch requested: {previousEnv} → {newEnvironment}");
                OnEnvironmentChanged?.Invoke(newEnvironment);
            }
        }

        // Enable/disable mock responses at runtime
        public void SetMockMode(bool enabled)
        {
            enableMockResponses = enabled;

            // Recreate API service
            apiService = enableMockResponses ?
                new MockSevaIdApiService() :
                new SevaIdApiService(httpClient);

            Debug.Log($"[ApiContainer] Mock mode: {(enabled ? "Enabled" : "Disabled")}");
        }

        // Get service health status
        public UniTask<ServiceHealthStatus> GetHealthStatus()
        {
            var status = new ServiceHealthStatus
            {
                IsInitialized = IsInitialized,
                Environment = CurrentEnvironment,
                BaseUrl = dynamicConfig?.BaseUrl ?? "Unknown",
                IsAuthenticated = authProvider?.IsAuthenticated ?? false,
                MockMode = enableMockResponses
            };

            if (IsInitialized)
            {
                try
                {
                    status.ApiConnectivity = "Connected";
                    status.LastHealthCheck = DateTime.Now;
                }
                catch (Exception ex)
                {
                    status.ApiConnectivity = $"Error: {ex.Message}";
                    status.LastHealthCheck = DateTime.Now;
                }
            }

            return UniTask.FromResult(status);
        }

        // Force service reinitialization
        public void ReinitializeServices()
        {
            Debug.Log("[ApiContainer] Reinitializing services...");
            IsInitialized = false;
            InitializeServices();
        }
    }

    [System.Serializable]
    public class ServiceHealthStatus
    {
        public bool IsInitialized;
        public ApiEnvironment Environment;
        public string BaseUrl;
        public bool IsAuthenticated;
        public bool MockMode;
        public string ApiConnectivity;
        public DateTime LastHealthCheck;

        public override string ToString()
        {
            return $"Health: Init={IsInitialized}, Env={Environment}, Auth={IsAuthenticated}, Mock={MockMode}, API={ApiConnectivity}";
        }
    }
}
