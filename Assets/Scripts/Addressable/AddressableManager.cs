using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Nukebox.Games.Addressable;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace AddressableManagement
{
    public class AddressableManager : Singleton<AddressableManager>, IAddressableManager
    {
        private const string LOG_TAG = "[ADDRESSABLES]";

        [Header("Configuration")]
        [SerializeField] private AddressableConfig config;

        [Header("Components")]
        [SerializeField] private VersionChecker versionChecker;
        [SerializeField] private CacheManager cacheManager;
        [SerializeField] private CatalogManager catalogManager;
        [SerializeField] private DownloadManager downloadManager;
        [SerializeField] private AssetLoader assetLoader;

        [Header("Addressable")]
        [SerializeField] private AddressableFirebaseConfig addressableFirebaseConfig;

        // State
        private bool isInitialized = false;
        private bool areCriticalAssetsReady = false;
        private bool isInitializing = false;
        [SerializeField] private string currentVersion = "";

        // Events
        public event Action OnCriticalAssetsReady;
        public event Action<string> OnVersionChanged;
        public event Action<string, float> OnCriticalAssetProgress;
        public event Action<string> OnInitializationError;

        // Properties
        public bool IsInitialized => isInitialized;
        public bool AreCriticalAssetsReady => areCriticalAssetsReady;

        protected override void Awake()
        {
            base.Awake();

            if (config == null)
            {
                Debug.LogError($"{LOG_TAG} AddressableConfig is not assigned!");
                return;
            }

            ValidateComponents();
            InitializeComponents();
        }

        private void InitializeComponents()
        {
            if (versionChecker != null)
                versionChecker.Initialize(config, addressableFirebaseConfig);
            if (catalogManager != null)
                catalogManager.Initialize(config);
            if (downloadManager != null)
                downloadManager.Initialize(config);
            if (assetLoader != null)
                assetLoader.Initialize(config);
            if (cacheManager != null)
                cacheManager.Initialize(config);
        }

        private void Start()
        {
            if (config.autoInitialize)
            {
                Init();
            }
        }

        public void Init()
        {
            try
            {
                StartCoroutine(Initialize());
            }
            catch (Exception ex)
            {
                string error = $"Initialization failed: {ex.Message}";
                Debug.LogError($"{LOG_TAG} {error}");
                OnInitializationError?.Invoke(error);
            }
            finally
            {
                isInitializing = false;
            }
        }

        public IEnumerator Initialize()
        {
            if (isInitializing || isInitialized)
            {
                Debug.LogWarning($"{LOG_TAG} Already initialized or initializing");
                yield break;
            }

            isInitializing = true;
            Debug.Log($"{LOG_TAG} Starting initialization...");

            //try
            //{
                // Step 1: Check version from Firebase
                yield return CheckAndHandleVersion();

                // Step 2: Load catalog with Firebase version
                yield return LoadCatalog();

                // Step 3: Download critical assets
                yield return DownloadCriticalAssets();

                // Step 4: Mark as ready
                isInitialized = true;
                areCriticalAssetsReady = true;

                Debug.Log($"{LOG_TAG} Initialization completed successfully with version: {currentVersion}");
                OnCriticalAssetsReady?.Invoke();
            //}
            //catch (Exception ex)
            //{
            //    string error = $"Initialization failed: {ex.Message}";
            //    Debug.LogError($"{LOG_TAG} {error}");
            //    OnInitializationError?.Invoke(error);
            //    isInitializing = false;
            //}
        }

        private IEnumerator CheckAndHandleVersion()
        {
            Debug.Log($"{LOG_TAG} [VERSION] Checking Firebase version...");

            bool versionReceived = false;
            bool versionError = false;
            string receivedVersion = "";
            string errorMessage = "";

            versionChecker.CheckVersion(
                version =>
                {
                    receivedVersion = version;
                    versionReceived = true;
                    Debug.Log($"{LOG_TAG} [VERSION] Firebase returned: '{version}'");
                },
                error =>
                {
                    errorMessage = error;
                    versionError = true;
                    Debug.LogError($"{LOG_TAG} [VERSION] Firebase error: {error}");
                });

            yield return new WaitUntil(() => versionReceived || versionError);

            if (versionError)
            {
                throw new Exception($"Version check failed: {errorMessage}");
            }

            string cachedVersion = cacheManager.GetCachedVersion();
            bool versionChanged = !string.Equals(receivedVersion, cachedVersion, StringComparison.Ordinal);

            Debug.Log($"{LOG_TAG} [VERSION] Firebase: '{receivedVersion}' | Cached: '{cachedVersion}' | Changed: {versionChanged}");

            if (versionChanged)
            {
                Debug.Log($"{LOG_TAG} [VERSION] Version changed - clearing all cache");
                cacheManager.ClearAllCache();
                downloadManager.ClearDownloadCache();
                catalogManager.ClearOldLocators();

                yield return new WaitForEndOfFrame(); // Ensure clean frame
                Addressables.ClearResourceLocators();

                yield return new WaitForSeconds(0.5f); // Give time for cache clearing to complete
                yield return new WaitForEndOfFrame(); // Ensure clean frame

                OnVersionChanged?.Invoke(receivedVersion);
            }

            // CRITICAL: Always use Firebase version, not cached
            currentVersion = receivedVersion;
            cacheManager.SaveCachedVersion(receivedVersion);

            Debug.Log($"{LOG_TAG} [VERSION] Final version set to: '{currentVersion}'");
        }

        private IEnumerator LoadCatalog()
        {
            Debug.Log($"{LOG_TAG} [CATALOG] Loading catalog for version: '{currentVersion}'");

            if (string.IsNullOrEmpty(currentVersion))
            {
                throw new Exception("Current version is empty - cannot load catalog");
            }

            // Check if catalog has changes (only if online)
            bool catalogCheckCompleted = false;
            bool catalogHasChanges = false;
            string catalogError = "";

            if (Application.internetReachability != NetworkReachability.NotReachable)
            {
                Debug.Log($"{LOG_TAG} [CATALOG] Online - checking for catalog changes");

                yield return catalogManager.CheckCatalogChanges(currentVersion,
                    hasChanges =>
                    {
                        catalogHasChanges = hasChanges;
                        catalogCheckCompleted = true;
                        Debug.Log($"{LOG_TAG} [CATALOG] Changes detected: {hasChanges}");
                    },
                    error =>
                    {
                        catalogError = error;
                        catalogCheckCompleted = true;
                        Debug.LogWarning($"{LOG_TAG} [CATALOG] Check failed: {error}");
                    });

                yield return new WaitUntil(() => catalogCheckCompleted);

                if (!string.IsNullOrEmpty(catalogError))
                {
                    Debug.LogWarning($"{LOG_TAG} [CATALOG] Check failed, continuing: {catalogError}");
                }
            }
            else
            {
                Debug.Log($"{LOG_TAG} [CATALOG] Offline - skipping catalog change check");
                catalogCheckCompleted = true;
                catalogHasChanges = false;
            }

            // Load catalog with CURRENT VERSION (Firebase version)
            bool needToLoadCatalog = catalogHasChanges || !catalogManager.IsCatalogLoaded;

            if (Application.internetReachability == NetworkReachability.NotReachable)
            {
                if (!catalogManager.IsCatalogLoaded)
                {
                    Debug.Log($"{LOG_TAG} [CATALOG] Offline mode - attempting to load cached catalog");
                    needToLoadCatalog = true;
                }
            }

            if (needToLoadCatalog)
            {
                string reason = catalogHasChanges ? "Changes detected" : "Not loaded";
                Debug.Log($"{LOG_TAG} [CATALOG] Loading catalog - Reason: {reason}, Version: '{currentVersion}'");

                bool catalogLoaded = false;
                string loadError = "";

                yield return catalogManager.LoadCatalog(currentVersion,
                    () => {
                        catalogLoaded = true;
                        Debug.Log($"{LOG_TAG} [CATALOG] ✅ Loaded successfully for version: '{currentVersion}'");
                    },
                    error => {
                        loadError = error;
                        Debug.LogError($"{LOG_TAG} [CATALOG] ❌ Loading failed: {error}");
                    });

                if (!catalogLoaded)
                {
                    if (Application.internetReachability == NetworkReachability.NotReachable)
                    {
                        Debug.LogWarning($"{LOG_TAG} [CATALOG] Offline catalog load failed: {loadError}");

                        var existingLocators = Addressables.ResourceLocators;
                        if (existingLocators != null && existingLocators.Count() > 0)
                        {
                            Debug.Log($"{LOG_TAG} [CATALOG] Using existing locators - continuing offline");
                            catalogManager.SetCatalogLoadedState(true);
                        }
                        else
                        {
                            throw new Exception($"No catalog available for offline use: {loadError}");
                        }
                    }
                    else
                    {
                        throw new Exception($"Failed to load catalog: {loadError}");
                    }
                }

                if (catalogLoaded && catalogHasChanges)
                {
                    try
                    {
                        var availableKeys = catalogManager.GetAvailableKeys();
                        cacheManager.ValidateCacheAfterCatalogUpdate(availableKeys);
                        Debug.Log($"{LOG_TAG} [CATALOG] Cache validated with {availableKeys?.Count ?? 0} keys");
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"{LOG_TAG} [CATALOG] Cache validation failed: {ex.Message}");
                    }
                }
            }
            else
            {
                Debug.Log($"{LOG_TAG} [CATALOG] Using existing catalog for version: '{currentVersion}'");
            }

            Debug.Log($"{LOG_TAG} [CATALOG] ✅ Ready for version: '{currentVersion}'");
        }

        private IEnumerator DownloadCriticalAssets()
        {
            if (catalogManager != null && !catalogManager.IsUsingRemoteMode())
            {
                Debug.Log($"{LOG_TAG} [DOWNLOAD] Local mode - skipping critical asset download");

                if (catalogManager.AreCriticalAssetsCached())
                {
                    foreach (string label in config.criticalLabels)
                    {
                        OnCriticalAssetProgress?.Invoke(label, 1.0f);
                    }
                }
                yield break;
            }

            if (config.criticalLabels.Count == 0)
            {
                Debug.Log($"{LOG_TAG} [DOWNLOAD] No critical assets to download");
                yield break;
            }

            Debug.Log($"{LOG_TAG} [DOWNLOAD] Downloading {config.criticalLabels.Count} critical asset labels");

            bool downloadCompleted = false;
            string downloadError = "";

            yield return downloadManager.DownloadLabels(config.criticalLabels,
                (label, progress) =>
                {
                    OnCriticalAssetProgress?.Invoke(label, progress);
                },
                () => downloadCompleted = true,
                error => downloadError = error);

            if (!downloadCompleted)
            {
                throw new Exception($"Critical assets download failed: {downloadError}");
            }

            Debug.Log($"{LOG_TAG} [DOWNLOAD] ✅ Critical assets downloaded successfully");
        }

        public IEnumerator DownloadFeatureLabel(string label,
            Action<float> onProgress,
            Action onComplete,
            Action<string> onError)
        {
            if (!isInitialized)
            {
                onError?.Invoke("AddressableManager is not initialized");
                yield break;
            }

            if (string.IsNullOrEmpty(label))
            {
                onError?.Invoke("Label cannot be null or empty");
                yield break;
            }

            Debug.Log($"{LOG_TAG} [DOWNLOAD] Downloading feature label: {label}");
            yield return downloadManager.DownloadLabel(label, onProgress, onComplete, onError);
        }

        public IEnumerator LoadAsset<T>(string key, Action<T> onLoaded, Action<string> onError) where T : UnityEngine.Object
        {
            if (!isInitialized)
            {
                onError?.Invoke("AddressableManager is not initialized");
                yield break;
            }

            yield return assetLoader.LoadAsset<T>(key, onLoaded, onError);
        }

        public void UnloadAsset(string key)
        {
            if (!isInitialized)
            {
                Debug.LogWarning($"{LOG_TAG} Cannot unload asset - not initialized");
                return;
            }

            assetLoader.UnloadAsset(key);
        }

        public bool IsAssetLoaded(string key)
        {
            if (!isInitialized) return false;
            return assetLoader.IsAssetLoaded(key);
        }

        public bool IsCriticalLabelReady(string label)
        {
            if (!isInitialized || string.IsNullOrEmpty(label)) return false;
            return config.criticalLabels.Contains(label) && downloadManager.IsLabelDownloaded(label);
        }

        public bool IsFeatureLabelReady(string label)
        {
            if (!isInitialized || string.IsNullOrEmpty(label)) return false;
            return downloadManager.IsLabelDownloaded(label);
        }

        public IEnumerator IsFeatureLabelCached(string label, System.Action<bool> onResult)
        {
            if (!isInitialized || string.IsNullOrEmpty(label))
            {
                onResult?.Invoke(false);
                yield break;
            }

            yield return downloadManager.IsLabelCached(label, onResult);
        }

        public IEnumerator IsCriticalLabelCached(string label, System.Action<bool> onResult)
        {
            if (!isInitialized || string.IsNullOrEmpty(label) || !config.criticalLabels.Contains(label))
            {
                onResult?.Invoke(false);
                yield break;
            }

            yield return downloadManager.IsLabelCached(label, onResult);
        }

        private void ValidateComponents()
        {
            versionChecker = new VersionChecker();
            cacheManager = new CacheManager();
            catalogManager = new CatalogManager();
            downloadManager = new DownloadManager();
            assetLoader = new AssetLoader();
        }

        // Utility Methods
        public void SetCriticalLabels(List<string> labels)
        {
            config.criticalLabels = labels ?? new List<string>();
        }

        public void SetFeatureLabels(List<string> labels)
        {
            config.featureLabels = labels ?? new List<string>();
        }

        public List<string> GetCriticalLabels()
        {
            return new List<string>(config.criticalLabels);
        }

        public List<string> GetFeatureLabels()
        {
            return new List<string>(config.featureLabels);
        }

        public string GetCurrentVersion()
        {
            return currentVersion;
        }

        public void LogSystemInfo()
        {
            Debug.Log($"{LOG_TAG} [INFO] Initialized: {isInitialized} | Critical Ready: {areCriticalAssetsReady} | Version: '{currentVersion}'");
        }

        private void OnDestroy()
        {
            if (assetLoader != null)
            {
                assetLoader.UnloadAllAssets();
            }

            if (downloadManager != null)
            {
                downloadManager.ClearDownloadCache();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && isInitialized)
            {
                CheckForUpdates();
            }
        }

        private void CheckForUpdates()
        {
            versionChecker.CheckVersion(
                version =>
                {
                    if (!string.Equals(version, currentVersion, StringComparison.Ordinal))
                    {
                        Debug.Log($"{LOG_TAG} [UPDATE] New version available: {version}");
                        OnVersionChanged?.Invoke(version);
                    }
                },
                error => Debug.LogWarning($"{LOG_TAG} [UPDATE] Check failed: {error}"));
        }

        public IEnumerator Reinitialize()
        {
            Debug.Log($"{LOG_TAG} Force reinitializing...");

            isInitialized = false;
            areCriticalAssetsReady = false;
            currentVersion = "";

            assetLoader?.UnloadAllAssets();
            downloadManager?.ClearDownloadCache();
            catalogManager?.ClearOldLocators();

            yield return Initialize();
        }

        public static string GetVersion()
        {
            return "1.0.0";
        }
    }
}