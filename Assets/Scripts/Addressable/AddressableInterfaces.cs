using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AddressableManagement
{
    public interface IVersionChecker
    {
        void CheckVersion(Action<string> onVersionReceived, Action<string> onError);
        string CachedVersion { get; }
        bool IsInitialized { get; }
    }

    public interface ICacheManager
    {
        void ClearAllCache();
        void ValidateCacheAfterCatalogUpdate(List<string> validBundleIds);
        void RemoveInvalidCacheEntries(List<string> invalidBundleIds);
        bool IsCacheValid();
        void SaveCachedVersion(string version);
        string GetCachedVersion();
    }

    public interface ICatalogManager
    {
        IEnumerator LoadCatalog(string version, Action onSuccess, Action<string> onError);
        IEnumerator CheckCatalogChanges(string version, Action<bool> onResult, Action<string> onError);
        void ClearOldLocators();
        bool IsCatalogLoaded { get; }
        string CurrentCatalogHash { get; }
    }

    public interface IDownloadManager
    {
        IEnumerator DownloadLabels(List<string> labels,
            Action<string, float> onProgress,
            Action onComplete,
            Action<string> onError);

        IEnumerator DownloadLabel(string label,
            Action<float> onProgress,
            Action onComplete,
            Action<string> onError);

        bool IsLabelDownloaded(string label);
        void ClearDownloadCache();
    }

    public interface IAssetLoader
    {
        IEnumerator LoadAsset<T>(string key, Action<T> onLoaded, Action<string> onError) where T : UnityEngine.Object;
        void UnloadAsset(string key);
        bool IsAssetLoaded(string key);
        void UnloadAllAssets();
        int LoadedAssetCount { get; }
    }

    public interface IAddressableManager
    {
        bool IsInitialized { get; }
        bool AreCriticalAssetsReady { get; }

        // Initialization
        IEnumerator Initialize();

        // Feature downloads
        IEnumerator DownloadFeatureLabel(string label,
            Action<float> onProgress,
            Action onComplete,
            Action<string> onError);

        // Asset management
        IEnumerator LoadAsset<T>(string key, Action<T> onLoaded, Action<string> onError) where T : UnityEngine.Object;
        void UnloadAsset(string key);
        bool IsAssetLoaded(string key);

        // Status checks
        bool IsCriticalLabelReady(string label);
        bool IsFeatureLabelReady(string label);

        // Events
        event Action OnCriticalAssetsReady;
        event Action<string> OnVersionChanged;
        event Action<string, float> OnCriticalAssetProgress;
        event Action<string> OnInitializationError;
    }
}