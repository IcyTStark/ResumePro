using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace AddressableManagement
{
    public class AssetLoader : IAssetLoader
    {
        private const string LOG_TAG = "[ADDRESSABLES]";

        private AddressableConfig config;

        // Simple asset tracking
        private Dictionary<string, AsyncOperationHandle> loadedAssets = new Dictionary<string, AsyncOperationHandle>();
        private Dictionary<string, UnityEngine.Object> assetCache = new Dictionary<string, UnityEngine.Object>();
        private Dictionary<string, int> assetRefCounts = new Dictionary<string, int>();
        private int activeOperations = 0;

        public int LoadedAssetCount => loadedAssets.Count;

        public void Initialize(AddressableConfig configData)
        {
            config = configData;
        }

        public IEnumerator LoadAsset<T>(string key, Action<T> onLoaded, Action<string> onError) where T : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(key))
            {
                onError?.Invoke("Asset key cannot be null or empty");
                yield break;
            }

            // Increment reference count
            if (!assetRefCounts.ContainsKey(key))
                assetRefCounts[key] = 0;
            assetRefCounts[key]++;

            // Check if already loaded
            if (assetCache.TryGetValue(key, out UnityEngine.Object cachedAsset))
            {
                if (cachedAsset is T typedAsset)
                {
                    Debug.Log($"{LOG_TAG} [ASSET] ✅ Cached asset loaded: '{key}'");
                    onLoaded?.Invoke(typedAsset);
                    yield break;
                }
                else
                {
                    onError?.Invoke($"Asset '{key}' exists but is not of type {typeof(T).Name}");
                    yield break;
                }
            }

            // Wait if too many concurrent operations
            yield return new WaitUntil(() => activeOperations < config.maxConcurrentOperations);

            // Load the asset
            yield return LoadAssetInternal<T>(key, onLoaded, onError);
        }

        private IEnumerator LoadAssetInternal<T>(string key, Action<T> onLoaded, Action<string> onError) where T : UnityEngine.Object
        {
            activeOperations++;
            Debug.Log($"{LOG_TAG} [ASSET] Loading asset: '{key}'");

            var loadOp = Addressables.LoadAssetAsync<T>(key);
            yield return loadOp;

            activeOperations--;

            if (loadOp.Status == AsyncOperationStatus.Succeeded && loadOp.Result != null)
            {
                // Store the asset
                loadedAssets[key] = loadOp;
                assetCache[key] = loadOp.Result;

                Debug.Log($"{LOG_TAG} [ASSET] ✅ Asset loaded successfully: '{key}'");
                onLoaded?.Invoke(loadOp.Result);
            }
            else
            {
                string error = $"Failed to load asset '{key}': {loadOp.OperationException?.Message}";
                Debug.LogError($"{LOG_TAG} [ASSET] {error}");
                Addressables.Release(loadOp);
                onError?.Invoke(error);
            }
        }

        public void UnloadAsset(string key)
        {
            if (string.IsNullOrEmpty(key)) return;

            // Check reference count
            if (assetRefCounts.ContainsKey(key))
            {
                assetRefCounts[key]--;
                if (assetRefCounts[key] > 0) return; // Still has references
                assetRefCounts.Remove(key);
            }

            // Unload the asset
            if (loadedAssets.TryGetValue(key, out AsyncOperationHandle handle))
            {
                if (handle.IsValid())
                    Addressables.Release(handle);

                loadedAssets.Remove(key);
                assetCache.Remove(key);

                Debug.Log($"{LOG_TAG} [ASSET] Asset unloaded: '{key}'");
            }
        }

        public bool IsAssetLoaded(string key)
        {
            return !string.IsNullOrEmpty(key) && assetCache.ContainsKey(key);
        }

        public void UnloadAllAssets()
        {
            foreach (var handle in loadedAssets.Values)
            {
                if (handle.IsValid())
                    Addressables.Release(handle);
            }

            loadedAssets.Clear();
            assetCache.Clear();
            assetRefCounts.Clear();

            Debug.Log($"{LOG_TAG} [ASSET] All assets unloaded");
        }

        public void LogAssetInfo()
        {
            Debug.Log($"{LOG_TAG} [ASSET] Loaded: {loadedAssets.Count} | Active: {activeOperations}");
        }

        public void Cleanup()
        {
            UnloadAllAssets();
        }
    }
}