using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets;
using static Nukebox.Games.Addressable.AddressableConstants;

namespace AddressableManagement
{
    public class CacheManager : ICacheManager
    {
        private const string LOG_TAG = "[ADDRESSABLES]";

        private AddressableConfig config;

        public void Initialize(AddressableConfig configData)
        {
            config = configData;
        }

        public void ClearAllCache()
        {
            try
            {
                Debug.Log($"{LOG_TAG} [CACHE] Clearing all Addressables cache...");

                // Skip bundle cache clearing in Asset Database mode
                bool skipBundleCache = false;

#if UNITY_EDITOR
                try
                {
                    var settings = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings;
                    if (settings != null)
                    {
                        var playModeDataBuilder = settings.ActivePlayModeDataBuilder;
                        if (playModeDataBuilder != null &&
                            (playModeDataBuilder.Name.Contains("Asset Database") ||
                             playModeDataBuilder.Name.Contains("Fastest")))
                        {
                            skipBundleCache = true;
                            Debug.LogWarning($"{LOG_TAG} [CACHE] Asset Database mode detected - skipping bundle cache operations");
                        }
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"{LOG_TAG} [CACHE] Could not determine play mode: {ex.Message}");
                }
#endif

                if (!skipBundleCache)
                {
                    try
                    {
                        Addressables.CleanBundleCache();
                        Debug.Log($"{LOG_TAG} [CACHE] ✅ Addressables bundle cache cleared");
                    }
                    catch (System.Exception ex)
                    {
                        if (ex.Message.Contains("Use Asset Database") ||
                            ex.Message.Contains("catalog file") ||
                            ex.Message.Contains("Bundle cache was not modified"))
                        {
                            Debug.LogWarning($"{LOG_TAG} [CACHE] Skipping bundle cache clear - Asset Database mode");
                        }
                        else
                        {
                            Debug.LogError($"{LOG_TAG} [CACHE] Bundle cache clear failed: {ex.Message}");
                        }
                    }
                }

                // Clear Unity's cache
                try
                {
                    bool cleared = Caching.ClearCache();
                    if (cleared)
                    {
                        Debug.Log($"{LOG_TAG} [CACHE] ✅ Unity cache cleared");
                    }
                    else
                    {
                        Debug.LogWarning($"{LOG_TAG} [CACHE] Unity cache clear returned false");
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"{LOG_TAG} [CACHE] Unity cache clear failed: {ex.Message}");
                }

                // Reset cache validity
                try
                {
                    PlayerPrefs.SetInt(PlayerPrefsKeys.CACHE_VALIDITY, 0);
                    PlayerPrefs.Save();
                    Debug.Log($"{LOG_TAG} [CACHE] ✅ Cache validity reset");
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"{LOG_TAG} [CACHE] Failed to reset cache validity: {ex.Message}");
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"{LOG_TAG} [CACHE] Error in ClearAllCache: {ex.Message}");
            }
        }

        public void ValidateCacheAfterCatalogUpdate(List<string> validBundleIds)
        {
            if (validBundleIds == null || validBundleIds.Count == 0)
            {
                Debug.LogWarning($"{LOG_TAG} [CACHE] No valid bundle IDs provided for cache validation");
                return;
            }

            try
            {
                Debug.Log($"{LOG_TAG} [CACHE] Validating cache with {validBundleIds.Count} valid bundles");

                var cachedBundles = GetCachedBundles();
                var invalidBundles = cachedBundles.Where(bundleId => !validBundleIds.Contains(bundleId)).ToList();

                if (invalidBundles.Count > 0)
                {
                    RemoveInvalidCacheEntries(invalidBundles);
                }

                PlayerPrefs.SetInt(PlayerPrefsKeys.CACHE_VALIDITY, 1);
                PlayerPrefs.Save();

                Debug.Log($"{LOG_TAG} [CACHE] ✅ Validation complete. Removed {invalidBundles.Count} invalid entries");
            }
            catch (Exception ex)
            {
                Debug.LogError($"{LOG_TAG} [CACHE] Error during cache validation: {ex.Message}");
                PlayerPrefs.SetInt(PlayerPrefsKeys.CACHE_VALIDITY, 0);
                PlayerPrefs.Save();
            }
        }

        public void RemoveInvalidCacheEntries(List<string> invalidBundleIds)
        {
            if (invalidBundleIds == null || invalidBundleIds.Count == 0)
            {
                return;
            }

            try
            {
                Debug.Log($"{LOG_TAG} [CACHE] Removing {invalidBundleIds.Count} invalid cache entries");

                foreach (string bundleId in invalidBundleIds)
                {
                    RemoveCachedBundle(bundleId);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"{LOG_TAG} [CACHE] Error removing invalid cache entries: {ex.Message}");
            }
        }

        public bool IsCacheValid()
        {
            return PlayerPrefs.GetInt(PlayerPrefsKeys.CACHE_VALIDITY, 0) == 1;
        }

        public void SaveCachedVersion(string version)
        {
            if (string.IsNullOrEmpty(version))
            {
                Debug.LogWarning($"{LOG_TAG} [CACHE] Attempted to save empty version");
                return;
            }

            PlayerPrefs.SetString(PlayerPrefsKeys.CACHE_VERSION, version);
            PlayerPrefs.Save();

            Debug.Log($"{LOG_TAG} [CACHE] Cached version saved: '{version}'");
        }

        public string GetCachedVersion()
        {
            return PlayerPrefs.GetString(PlayerPrefsKeys.CACHE_VERSION, "");
        }

        private List<string> GetCachedBundles()
        {
            var cachedBundles = new List<string>();

            try
            {
                var cachePaths = new List<string>();
                Caching.GetAllCachePaths(cachePaths);

                foreach (string cachePath in cachePaths)
                {
                    if (!string.IsNullOrEmpty(cachePath))
                    {
                        var cache = Caching.GetCacheByPath(cachePath);
                        if (cache.valid)
                        {
                            try
                            {
                                if (Directory.Exists(cachePath))
                                {
                                    var directories = Directory.GetDirectories(cachePath);
                                    foreach (string dir in directories)
                                    {
                                        string bundleName = Path.GetFileName(dir);
                                        if (!string.IsNullOrEmpty(bundleName))
                                        {
                                            cachedBundles.Add(bundleName);
                                        }
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                Debug.LogWarning($"{LOG_TAG} [CACHE] Error reading cache directory {cachePath}: {ex.Message}");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"{LOG_TAG} [CACHE] Error getting cached bundles: {ex.Message}");
            }

            return cachedBundles;
        }

        private void RemoveCachedBundle(string bundleId)
        {
            try
            {
                var cachePaths = new List<string>();
                Caching.GetAllCachePaths(cachePaths);

                foreach (string cachePath in cachePaths)
                {
                    if (!string.IsNullOrEmpty(cachePath))
                    {
                        var cache = Caching.GetCacheByPath(cachePath);
                        if (cache.valid)
                        {
                            try
                            {
                                string bundlePath = Path.Combine(cachePath, bundleId);
                                if (Directory.Exists(bundlePath))
                                {
                                    Directory.Delete(bundlePath, true);
                                }
                            }
                            catch (Exception ex)
                            {
                                Debug.LogWarning($"{LOG_TAG} [CACHE] Error removing bundle directory for {bundleId}: {ex.Message}");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"{LOG_TAG} [CACHE] Error removing cached bundle {bundleId}: {ex.Message}");
            }
        }

        public void InvalidateCache()
        {
            PlayerPrefs.SetInt(PlayerPrefsKeys.CACHE_VALIDITY, 0);
            PlayerPrefs.Save();
            Debug.Log($"{LOG_TAG} [CACHE] Cache marked as invalid");
        }

        public long GetCacheSize()
        {
            long totalSize = 0;

            try
            {
                var cachePaths = new List<string>();
                Caching.GetAllCachePaths(cachePaths);

                foreach (string cachePath in cachePaths)
                {
                    if (!string.IsNullOrEmpty(cachePath))
                    {
                        var cache = Caching.GetCacheByPath(cachePath);
                        if (cache.valid)
                        {
                            totalSize += cache.spaceOccupied;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"{LOG_TAG} [CACHE] Error calculating cache size: {ex.Message}");
            }

            return totalSize;
        }

        public void LogCacheInfo()
        {
            try
            {
                long cacheSize = GetCacheSize();
                bool isValid = IsCacheValid();
                string version = GetCachedVersion();

                Debug.Log($"{LOG_TAG} [CACHE] Size: {cacheSize / (1024 * 1024)}MB | Valid: {isValid} | Version: '{version}'");
            }
            catch (Exception ex)
            {
                Debug.LogError($"{LOG_TAG} [CACHE] Error logging cache info: {ex.Message}");
            }
        }
    }
}