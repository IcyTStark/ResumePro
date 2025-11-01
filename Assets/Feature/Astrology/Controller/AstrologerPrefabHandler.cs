using System.Collections;
using UnityEngine;
using AddressableManagement;
using Utils.Signals;
using Utils.ServiceLocator;
using System;
using Nukebox.Games.GameSaveSystem.Data;
using static DebugMenu;
using Nukebox.Games.Feature.Astrology.Firebase;

namespace Nukebox.Games.Feature.Astrology.Controller
{
    public class AstrologerPrefabHandler : MonoBehaviour
    {
        [Header("Asset Settings")]
        [SerializeField] private string astrologerPrefabKey;

        [Header("Asset Settings")]
        [SerializeField] private string bundleLabel;

        [Header("Spawn Settings")]
        [SerializeField] private Transform spanPosition;

        [Header("Dependencies")]
        [SerializeField] private AddressableManager addressableManager;

        [Header("Firebase config")]
        [SerializeField] private AstrologyFirebaseConfig firebaseConfig;

        [Header("Debug")]
        [SerializeField] private bool logDebugInfo = true;

        // Track instantiated object
        private GameObject instantiatedAstrologer;
        private bool isLoading = false;
        private bool hasLoaded = false;
        private ISignalManager signalManager;

        private void Start()
        {
            // Find AddressableManager if not assigned
            if (addressableManager == null)
            {
                addressableManager = AddressableManager.Instance;
                if (addressableManager == null)
                {
                    Debug.LogError("[AstrologerPrefabHandler] AddressableManager not found in scene!", this);
                    return;
                }
            }
        }

        private void OnEnable()
        {
            Init();

            signalManager ??= ServiceLocator.GetService<ISignalManager>();

            signalManager.AddListener<OnDownloadComplete>(OnDownloadCompleted);
            signalManager.AddListener<OnDivinityLevelIncreased>(OnDivinityLevelUpdated);
        }

        private void Init()
        {
            if (addressableManager == null)
            {
                addressableManager = AddressableManager.Instance;
                if (addressableManager == null)
                {
                    Debug.LogError("[AstrologerPrefabHandler] AddressableManager not found in scene!", this);
                    return;
                }
            }

            // Only load if we haven't already loaded and aren't currently loading
            if (!hasLoaded && !isLoading)
            {
                // Check if AddressableManager is ready
                if (addressableManager != null && addressableManager.IsInitialized && addressableManager.IsFeatureLabelReady(bundleLabel))
                {
                    CheckAndLoadAstrologer();
                }
                else
                {
                    // Wait for initialization
                    StartCoroutine(WaitForInitializationAndLoad());
                }
            }
        }

        private void OnDisable()
        {
            signalManager.RemoveListener<OnDownloadComplete>(OnDownloadCompleted);
            signalManager.RemoveListener<OnDivinityLevelIncreased>(OnDivinityLevelUpdated);

        }

        private void OnDivinityLevelUpdated(OnDivinityLevelIncreased increased)
        {
            Init();
        }

        private void OnDownloadCompleted(OnDownloadComplete complete)
        {
            if (complete.labelKey == bundleLabel)
                Init();
        }

        private IEnumerator WaitForInitializationAndLoad()
        {
            if (logDebugInfo)
                Debug.Log("[AstrologerPrefabHandler] Waiting for AddressableManager initialization...", this);

            // Wait for AddressableManager to be initialized
            yield return new WaitUntil(() => addressableManager != null && addressableManager.IsInitialized);

            if (logDebugInfo)
                Debug.Log("[AstrologerPrefabHandler] AddressableManager ready, loading astrologer...", this);

            CheckAndLoadAstrologer();
        }

        private void CheckAndLoadAstrologer()
        {
            StartCoroutine(addressableManager.IsFeatureLabelCached(bundleLabel, (isCached) => {
                if (isCached)
                {
                    LoadAstrologer();
                }
                else
                {
                    Debug.Log("❌ Astrologer assets not cached");
                }
            }));
        }

        public void LoadAstrologer()
        {

            int currentDivinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
            bool shouldShow = firebaseConfig.IsEnabled(currentDivinityLevel);
            if (!shouldShow)
                return;

            // Validate inputs
            if (string.IsNullOrEmpty(astrologerPrefabKey))
            {
                Debug.LogError("[AstrologerPrefabHandler] Astrologer prefab key is not set!", this);
                return;
            }

            if (spanPosition == null)
            {
                Debug.LogError("[AstrologerPrefabHandler] Spawn position is not set!", this);
                return;
            }

            if (addressableManager == null || !addressableManager.IsInitialized)
            {
                Debug.LogError("[AstrologerPrefabHandler] AddressableManager is not available or initialized!", this);
                return;
            }

            if (isLoading)
            {
                if (logDebugInfo)
                    Debug.LogWarning("[AstrologerPrefabHandler] Already loading astrologer prefab", this);
                return;
            }

            if (logDebugInfo)
                Debug.Log($"[AstrologerPrefabHandler] Loading astrologer prefab with key: {astrologerPrefabKey}", this);

          
            isLoading = true;

            // Use AddressableManager to load the asset
            StartCoroutine(addressableManager.LoadAsset<GameObject>(astrologerPrefabKey,
                OnAstrologerLoaded,
                OnAstrologerLoadError));
        }

        private void OnAstrologerLoaded(GameObject prefab)
        {
            try
            {
                if (prefab != null)
                {
                    // Instantiate the prefab
                    instantiatedAstrologer = Instantiate(prefab, spanPosition.position, Quaternion.identity, spanPosition);
                    hasLoaded = true;

                    if (logDebugInfo)
                        Debug.Log("[AstrologerPrefabHandler] Astrologer prefab loaded and instantiated successfully!", this);
                }
                else
                {
                    Debug.LogError("[AstrologerPrefabHandler] Loaded prefab is null!", this);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[AstrologerPrefabHandler] Exception while instantiating astrologer: {ex.Message}", this);
            }
            finally
            {
                isLoading = false;
            }
        }

        private void OnAstrologerLoadError(string error)
        {
            Debug.LogError($"[AstrologerPrefabHandler] Failed to load astrologer prefab: {error}", this);
            isLoading = false;
        }

        private void OnDestroy()
        {
            // Clean up when this component is destroyed
            DestroyAstrologer();

            // Unload the asset through AddressableManager
            if (addressableManager != null && !string.IsNullOrEmpty(astrologerPrefabKey))
            {
                addressableManager.UnloadAsset(astrologerPrefabKey);
                if (logDebugInfo)
                    Debug.Log("[AstrologerPrefabHandler] Unloaded astrologer prefab asset", this);
            }
        }

        /// <summary>
        /// Manually destroy the instantiated astrologer
        /// </summary>
        public void DestroyAstrologer()
        {
            if (instantiatedAstrologer != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(instantiatedAstrologer);
                }
                else
                {
                    DestroyImmediate(instantiatedAstrologer);
                }

                instantiatedAstrologer = null;
                hasLoaded = false;

                if (logDebugInfo)
                    Debug.Log("[AstrologerPrefabHandler] Astrologer destroyed", this);
            }
        }

        /// <summary>
        /// Reload the astrologer (useful for testing)
        /// </summary>
        [ContextMenu("Reload Astrologer")]
        public void ReloadAstrologer()
        {
            DestroyAstrologer();
            CheckAndLoadAstrologer();
        }

        /// <summary>
        /// Check if the astrologer is currently loaded
        /// </summary>
        public bool IsAstrologerLoaded => instantiatedAstrologer != null;

        /// <summary>
        /// Get the instantiated astrologer GameObject
        /// </summary>
        public GameObject GetAstrologer() => instantiatedAstrologer;

        /// <summary>
        /// Check if the astrologer asset is ready to load
        /// </summary>
        public bool IsAstrologerAssetReady()
        {
            return addressableManager != null &&
                   addressableManager.IsInitialized &&
                   addressableManager.IsAssetLoaded(astrologerPrefabKey);
        }
    }
}