using System;
using System.Collections;
using UnityEngine;
using AddressableManagement;
using Nukebox.Games.Feature.NightMode;
using Utils.Signals;
using Utils.ServiceLocator;
using Firebase.Messaging;

namespace Nukebox.Games.Feature.Environment
{
    public class NightModeEnvironmentPrefabHandler : Singleton<NightModeEnvironmentPrefabHandler>
    {
        private const string LOG_KEY = "[NightMode][Environment]";

        [Header("Asset Settings")]
        [SerializeField] private string defaultPrefabKey;
        [SerializeField] private string defaultSOKey;
        [SerializeField] private string bundleLabel;

        [Header("Firebase config")]
        [SerializeField] private EnvironmentFirebaseConfig firebaseConfig;
        [SerializeField] private NightModeTempleHandler nightModeTempleHandler;

        [Header("Debug")]
        [SerializeField] private bool logDebugInfo = true;

        private GameObject defaultEnvironment;
        private CurrentWorldFacilities defaultFacilities;

        public GameObject DefaultEnvironment => defaultEnvironment;
        public CurrentWorldFacilities DefaultFacilities => defaultFacilities;

        private bool isLoading = false;
        private bool hasLoaded = false;
        private int pendingLoads = 0;

        private ISignalManager signalManager;

        private void OnEnable()
        {
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            signalManager?.AddListener<OnDownloadComplete>(OnDownloadCompleted);
        }

        private void Start()
        {
            Init();
        }

        private void OnDisable()
        {
            signalManager?.RemoveListener<OnDownloadComplete>(OnDownloadCompleted);
        }

        private void Init()
        {
            // Only load if we haven't already loaded and aren't currently loading
            if (!hasLoaded && !isLoading)
            {
                // Check if AddressableManager is ready
                if (AddressableManager.Instance.IsInitialized && AddressableManager.Instance.IsFeatureLabelReady(bundleLabel))
                    CheckAndLoadEnvironment();
                else
                    StartCoroutine(WaitForInitializationAndLoad());
            }
        }

        private void OnDownloadCompleted(OnDownloadComplete complete)
        {
            if (complete.labelKey == bundleLabel)
                Init();
        }

        private IEnumerator WaitForInitializationAndLoad()
        {
            Debug.Log($"{LOG_KEY} Waiting for AddressableManager initialization...", this);

            yield return new WaitUntil(() => AddressableManager.Instance.IsInitialized);

            Debug.Log($"{LOG_KEY} AddressableManager ready, loading environment...", this);
            CheckAndLoadEnvironment();
        }

        private void CheckAndLoadEnvironment()
        {
            StartCoroutine(AddressableManager.Instance.IsFeatureLabelCached(bundleLabel, (isCached) =>
            {
                if (isCached)
                    LoadEnvironment();
                else
                {
                    Debug.Log($"{LOG_KEY} assets not cached, loading default environmnet", this);
                    LoadDefaultEnvironmentAssets();
                }
            }));
        }

        public void LoadEnvironment()
        {
            bool shouldShow = firebaseConfig.IsEnabled();
            if (!shouldShow)
            {
                LoadDefaultEnvironmentAssets();
                return;
            }

            // Validate inputs
            if (string.IsNullOrEmpty(firebaseConfig.EnvironmentPrefabKey) || string.IsNullOrEmpty(firebaseConfig.FacilitiesSOKey))
            {
                Debug.LogError($"{LOG_KEY} keys are not set!", this);
                return;
            }

            if (isLoading)
            {
                if (logDebugInfo)
                    Debug.LogWarning($"{LOG_KEY} Already loading prefab", this);
                return;
            }

            if (logDebugInfo)
            {
                Debug.Log($"{LOG_KEY} Loading prefab with key: {firebaseConfig.EnvironmentPrefabKey}", this);
                Debug.Log($"{LOG_KEY} Loading SO with key: {firebaseConfig.FacilitiesSOKey}", this);
            }

            // Begin loading
            isLoading = true;
            pendingLoads = 2; // prefab + SO

            StartCoroutine(AddressableManager.Instance.LoadAsset<GameObject>(
                firebaseConfig.EnvironmentPrefabKey,
                OnEnvironmentLoaded,
                OnEnvironmentLoadError));

            StartCoroutine(AddressableManager.Instance.LoadAsset<CurrentWorldFacilities>(
                firebaseConfig.FacilitiesSOKey,
                OnFacilitySOLoaded,
                OnFacilitySOLoadError));

            nightModeTempleHandler.LoadNightModeTemples(OnNightModeTemplesLoaded, OnNightModeTemplesLoadError);
        }

        private void OnNightModeTemplesLoaded()
        {
            DecrementPendingLoads();
        }

        private void OnNightModeTemplesLoadError(string obj)
        {
            nightModeTempleHandler.LoadDefaultTemples(OnDeafultTemplesLoaded, OnDefaultTemplesLoadError);
            DecrementPendingLoads();
        }

        private void OnFacilitySOLoadError(string error)
        {
            Debug.LogError($"{LOG_KEY} Failed to load SO: {error}", this);
            LoadDefaultFacilitySOs();
            DecrementPendingLoads();
        }

        private void OnFacilitySOLoaded(CurrentWorldFacilities facilities)
        {
            Debug.Log($"{LOG_KEY} SO loaded successfully: {facilities.name}", this);
            defaultFacilities = facilities;
            DecrementPendingLoads();
        }

        private void LoadDefaultEnvironmentAssets()
        {
            isLoading = true;
            pendingLoads = 2; // prefab + SO
            pendingLoads += nightModeTempleHandler.ExpectedLoads;

            LoadDefaultEnvironmentPrefab();
            LoadDefaultFacilitySOs();
            nightModeTempleHandler.LoadDefaultTemples(OnDeafultTemplesLoaded,OnDefaultTemplesLoadError);
        }

        private void OnDefaultTemplesLoadError(string error)
        {
            Debug.LogError($"{LOG_KEY} Failed to load temple prefabs: {error}", this);
            DecrementPendingLoads();
        }

        private void OnDeafultTemplesLoaded()
        {
            DecrementPendingLoads();
        }

        private void LoadDefaultFacilitySOs()
        {
            StartCoroutine(AddressableManager.Instance.LoadAsset<CurrentWorldFacilities>(
                defaultSOKey,
                OnDefaultSOLoaded,
                OnDefaultSOLoadedError));
        }

        private void LoadDefaultEnvironmentPrefab()
        {
            StartCoroutine(AddressableManager.Instance.LoadAsset<GameObject>(
                defaultPrefabKey,
                OnDefaultEnvironmentLoaded,
                OnDefaultEnvironmnetLoadError));
        }

        private void OnDefaultSOLoadedError(string error)
        {
            Debug.LogError($"{LOG_KEY} Failed to load Facility SO: {error}", this);
            DecrementPendingLoads();
        }

        private void OnDefaultSOLoaded(CurrentWorldFacilities facilitiesSO)
        {
            defaultFacilities = facilitiesSO;
            DecrementPendingLoads();
        }

        private void OnDefaultEnvironmnetLoadError(string error)
        {
            Debug.LogError($"{LOG_KEY} Failed to load prefab: {error}", this);
            DecrementPendingLoads();
        }

        private void OnDefaultEnvironmentLoaded(GameObject prefab)
        {
            defaultEnvironment = prefab;
            DecrementPendingLoads();
        }

        private void OnEnvironmentLoaded(GameObject prefab)
        {
            Debug.Log($"{LOG_KEY} prefab loaded successfully: {prefab.name}", this);
            defaultEnvironment = prefab;
            DecrementPendingLoads();
        }

        private void OnEnvironmentLoadError(string error)
        {
            Debug.LogError($"{LOG_KEY} Failed to load prefab: {error}", this);
            LoadDefaultEnvironmentPrefab();
            DecrementPendingLoads();
        }

        private void DecrementPendingLoads()
        {
            pendingLoads = Mathf.Max(0, pendingLoads - 1);

            if (pendingLoads == 0)
            {
                isLoading = false;
                hasLoaded = true;

                if (logDebugInfo)
                    Debug.Log($"{LOG_KEY} All assets loaded. isLoading={isLoading}, hasLoaded={hasLoaded}", this);
            }
        }
    }
}
