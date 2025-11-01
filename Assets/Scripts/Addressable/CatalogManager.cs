using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.Networking;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;
using static Nukebox.Games.Addressable.AddressableConstants;

namespace AddressableManagement
{
    /// <summary>
    /// Catalog manager that:
    /// - Loads local or remote Addressables catalogs.
    /// - Compares remote hash vs cached to detect changes.
    /// - Rewrites bundle InternalIds via Addressables.ResourceManager.InternalIdTransformFunc (no reflection).
    /// - Exposes available keys, critical checks, etc.
    /// </summary>
    public class CatalogManager : ICatalogManager
    {
        private const string LOG_TAG = "[ADDRESSABLES]";

        private bool isCatalogLoaded = false;
        private string currentCatalogHash = "";
        private readonly List<IResourceLocator> loadedLocators = new List<IResourceLocator>();
        private string currentRuntimeVersion = "";

        public bool IsCatalogLoaded => isCatalogLoaded;
        public string CurrentCatalogHash => currentCatalogHash;

        private AddressableConfig config;

        // ---------- Initialization ----------

        public void Initialize(AddressableConfig configData)
        {
            config = configData;
            Debug.Log($"{LOG_TAG} [CATALOG] Using {(config.useRemoteMode ? "Remote" : "Local")} mode");

         
        }

        // ---------- Public API ----------

        public IEnumerator LoadCatalog(string version, Action onSuccess, Action<string> onError)
        {
            if (string.IsNullOrEmpty(version))
            {
                onError?.Invoke("Version cannot be null or empty");
                yield break;
            }

            currentRuntimeVersion = version;
            Debug.Log($"{LOG_TAG} [CATALOG] Loading catalog for version: '{version}'");

            if (config.useRemoteMode)
                yield return LoadRemoteCatalog(version, onSuccess, onError);
            else
                yield return LoadLocalCatalog(onSuccess, onError);
        }

        public IEnumerator CheckCatalogChanges(string version, Action<bool> onResult, Action<string> onError)
        {
            if (!config.useRemoteMode)
            {
                onResult?.Invoke(false);
                yield break;
            }

            if (!IsNetworkAvailable())
            {
                onResult?.Invoke(false);
                yield break;
            }

            yield return CheckRemoteCatalogChanges(version, onResult, onError);
        }

        public void ClearOldLocators()
        {
            if (!config.useRemoteMode) return;

            try
            {
                // Remove explicitly loaded locators first
                foreach (var locator in loadedLocators)
                {
                    if (locator != null)
                        Addressables.RemoveResourceLocator(locator);
                }
                loadedLocators.Clear();

                // Then remove any other dynamic ones, keeping the default in-editor/built-in
                var current = Addressables.ResourceLocators.ToList();
                foreach (var locator in current)
                {
                    if (locator != null && locator.LocatorId != "AddressableAssetSettingsDefaultObject")
                        Addressables.RemoveResourceLocator(locator);
                }

                isCatalogLoaded = false;
                Debug.Log($"{LOG_TAG} [CATALOG] Cleared {current.Count} old locators");
            }
            catch (Exception ex)
            {
                Debug.LogError($"{LOG_TAG} [CATALOG] Error clearing old locators: {ex.Message}");
            }
        }

        public List<string> GetAvailableKeys()
        {
            var keys = new HashSet<string>();
            try
            {
                if (isCatalogLoaded)
                {
                    foreach (var locator in Addressables.ResourceLocators)
                    {
                        foreach (var key in locator.Keys)
                        {
                            if (key is string s)
                                keys.Add(s);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"{LOG_TAG} [CATALOG] Error getting available keys: {ex.Message}");
            }

            return keys.ToList();
        }

        public bool IsUsingRemoteMode() => config.useRemoteMode;

        public bool AreCriticalAssetsCached()
        {
            if (!isCatalogLoaded || config == null || config.criticalLabels == null)
                return false;

            try
            {
                foreach (string label in config.criticalLabels)
                {
                    bool found = false;
                    foreach (var locator in Addressables.ResourceLocators)
                    {
                        if (locator.Locate(label, typeof(UnityEngine.Object), out var locations) &&
                            locations != null && locations.Count > 0)
                        {
                            found = true;
                            break;
                        }
                    }
                    if (!found) return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"{LOG_TAG} [CATALOG] Error checking cached critical assets: {ex.Message}");
                return false;
            }
        }

        public void SetCatalogLoadedState(bool loaded) => isCatalogLoaded = loaded;

        public string GetCurrentRuntimeVersion() => currentRuntimeVersion;

        // ---------- Internals ----------

        private IEnumerator LoadLocalCatalog(Action onSuccess, Action<string> onError)
        {
            Debug.Log($"{LOG_TAG} [CATALOG] Loading local catalog...");

            // If Addressables are already initialized and have keys, use them.
            var existing = Addressables.ResourceLocators;
            if (existing != null && existing.Count() > 0)
            {
                foreach (var locator in existing)
                {
                    if (locator != null && locator.Keys != null && locator.Keys.Count() > 0)
                    {
                        isCatalogLoaded = true;
                        Debug.Log($"{LOG_TAG} [CATALOG] ✅ Using existing locators as local catalog");
                        onSuccess?.Invoke();
                        yield break;
                    }
                }
            }

            // Initialize
            var initOp = Addressables.InitializeAsync();
            yield return initOp;

            // Release init handle (safe guard)
            if (initOp.IsValid())
            {
                try { Addressables.Release(initOp); } catch { /* ignore */ }
            }

            var locators = Addressables.ResourceLocators;
            if (locators != null && locators.Count() > 0)
            {
                isCatalogLoaded = true;
                Debug.Log($"{LOG_TAG} [CATALOG] ✅ Built-in catalog loaded with {locators.Count()} locators");
                onSuccess?.Invoke();
            }
            else
            {
                var error = "No Addressable content available offline";
                Debug.LogError($"{LOG_TAG} [CATALOG] {error}");
                onError?.Invoke(error);
            }
        }

        //private IEnumerator LoadRemoteCatalog(string version, Action onSuccess, Action<string> onError)
        //{
        //    //CatalogSwitcher.SwitchCatalog();
        //    Debug.Log($"{LOG_TAG} [CATALOG] Loading remote catalog for version: '{version}'");
        //    ClearOldLocators();

        //    // ensure version is set before any resolution/rewrites happen
        //    currentRuntimeVersion = version;

        //    var catalogUrl = GetDynamicCatalogUrl(version);
        //    Debug.Log($"{LOG_TAG} [CATALOG] Catalog URL: {catalogUrl}");
        //    //Caching.ClearCache();
        //    Addressables.ClearResourceLocators();

        //    yield return new WaitForEndOfFrame();
        //    var loadOp = Addressables.LoadContentCatalogAsync(catalogUrl,true);
        //    yield return loadOp;

        //    if (loadOp.IsValid() && loadOp.Status == AsyncOperationStatus.Succeeded && loadOp.Result != null)
        //    {
        //        var locator = loadOp.Result;
        //        loadedLocators.Add(locator);
        //        isCatalogLoaded = true;

        //        Debug.Log($"{LOG_TAG} [CATALOG] ✅ Catalog loaded successfully for version: '{version}'");
        //        onSuccess?.Invoke();


        //            // 2. Update catalogs
        //            //var updateOp = Addressables.UpdateCatalogs();
        //            //yield return updateOp;

        //            //if (updateOp.Status != AsyncOperationStatus.Succeeded)
        //            //{
        //            //    onError?.Invoke("Catalog update failed.");
        //            //    yield break;
        //            //}
        //            //Debug.Log("Catalogs updated successfully.");
        //            //Addressables.Release(updateOp);

        //        // Install a single transform func that always reads currentRuntimeVersion at call time.
        //        // Unity will invoke this whenever it resolves an InternalId.
        //        Addressables.ResourceManager.InternalIdTransformFunc = (IResourceLocation loc) =>
        //        {
        //            var id = loc.InternalId;
        //            if (string.IsNullOrEmpty(id))
        //                return id;

        //            // Only touch HTTP(S) bundle-like resources.
        //            if (!id.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        //                return id;

        //            // Only rewrite addresses that look like Addressables bundles (heuristic but cheap).
        //            bool seemsBundle =
        //                loc.ResourceType == typeof(AssetBundleResource) ||
        //                id.EndsWith(".bundle", StringComparison.OrdinalIgnoreCase) ||
        //                id.Contains("_unitybuiltinshaders") ||
        //                id.Contains("/Android/") || id.Contains("/iOS/") || id.Contains("/Standalone");

        //            if (!seemsBundle)
        //                return id;

        //            // Rewrite path to point to the current runtime version (folder/permalink swap).
        //            var rewritten = ConvertToVersionPath(id, currentRuntimeVersion);
        //            if (!ReferenceEquals(rewritten, id) && !string.Equals(rewritten, id, StringComparison.Ordinal))
        //            {
        //                Debug.Log($"{LOG_TAG} [CATALOG] Rewriting bundle path:\n  {id}\n  -> {rewritten}");
        //                return rewritten;
        //            }

        //            return id;
        //        };
        //    }
        //    else
        //    {
        //        string error = $"Failed to load catalog: {loadOp.OperationException?.Message}";
        //        Debug.LogError($"{LOG_TAG} [CATALOG] {error}");
        //        onError?.Invoke(error);
        //    }

        //    Addressables.Release(loadOp);
        //}

        private IEnumerator LoadRemoteCatalog(string version, Action onSuccess, Action<string> onError)
        {
            Debug.Log($"{LOG_TAG} [CATALOG] Loading remote catalog for version: '{version}'");

            ClearOldLocators();
            // Ensure version is set before any resolution/rewrites happen
            currentRuntimeVersion = version;

            var catalogUrl = GetDynamicCatalogUrl(version);
            Debug.Log($"{LOG_TAG} [CATALOG] Catalog URL: {catalogUrl}");

            yield return new WaitForEndOfFrame();

            // Create operation handle
            AsyncOperationHandle<IResourceLocator> loadOp = default;
            bool operationCreated = false;

            try
            {
                loadOp = Addressables.LoadContentCatalogAsync(catalogUrl);
                operationCreated = loadOp.IsValid();

                if (!operationCreated)
                {
                    onError?.Invoke("Failed to create catalog load operation");
                    yield break;
                }
            }
            catch (System.Exception ex)
            {
                string error = $"Exception creating catalog load operation: {ex.Message}";
                Debug.LogError($"{LOG_TAG} [CATALOG] {error}");
                onError?.Invoke(error);
                yield break;
            }

            // Wait for operation outside try-catch
            yield return loadOp;

            // Process results
            try
            {
                bool success = false;
                string errorMessage = "";

                if (loadOp.IsValid())
                {
                    if (loadOp.Status == AsyncOperationStatus.Succeeded && loadOp.Result != null)
                    {
                        var locator = loadOp.Result;
                        loadedLocators.Add(locator);
                        isCatalogLoaded = true;
                        success = true;

                        Debug.Log($"{LOG_TAG} [CATALOG] ✅ Catalog loaded successfully for version: '{version}'");

                        // Install transform function AFTER successful load
                        SetupInternalIdTransformFunc();
                    }
                    else
                    {
                        // Capture error info before releasing
                        var exception = loadOp.OperationException;
                        errorMessage = $"Failed to load catalog: {exception?.Message ?? "Unknown error"}";
                        Debug.LogError($"{LOG_TAG} [CATALOG] {errorMessage}");
                    }
                }
                else
                {
                    errorMessage = "Catalog load operation handle became invalid";
                    Debug.LogError($"{LOG_TAG} [CATALOG] {errorMessage}");
                }

                // Always release the handle
                if (operationCreated && loadOp.IsValid())
                {
                    Addressables.Release(loadOp);
                }

                // Call callbacks after cleanup
                if (success)
                {
                    onSuccess?.Invoke();
                }
                else
                {
                    onError?.Invoke(errorMessage);
                }
            }
            catch (System.Exception ex)
            {
                // Clean up on exception
                try
                {
                    if (operationCreated && loadOp.IsValid())
                    {
                        Addressables.Release(loadOp);
                    }
                }
                catch (System.Exception releaseEx)
                {
                    Debug.LogWarning($"{LOG_TAG} [CATALOG] Error releasing operation: {releaseEx.Message}");
                }

                string error = $"Exception processing catalog load: {ex.Message}";
                Debug.LogError($"{LOG_TAG} [CATALOG] {error}");
                onError?.Invoke(error);
            }
        }

        private void SetupInternalIdTransformFunc()
        {
            // Install a single transform func that always reads currentRuntimeVersion at call time.
            // Unity will invoke this whenever it resolves an InternalId.
            Addressables.ResourceManager.InternalIdTransformFunc = (IResourceLocation loc) =>
            {
                try
                {
                    var id = loc?.InternalId;
                    if (string.IsNullOrEmpty(id))
                        return id;

                    // Only touch HTTP(S) bundle-like resources.
                    if (!id.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                        return id;

                    // Only rewrite addresses that look like Addressables bundles (heuristic but cheap).
                    bool seemsBundle =
                        loc.ResourceType == typeof(AssetBundleResource) ||
                        id.EndsWith(".bundle", StringComparison.OrdinalIgnoreCase) ||
                        id.Contains("_unitybuiltinshaders") ||
                        id.Contains("/Android/") || id.Contains("/iOS/") || id.Contains("/Standalone");

                    if (!seemsBundle)
                        return id;

                    // Ensure we have a current runtime version
                    if (string.IsNullOrEmpty(currentRuntimeVersion))
                    {
                        Debug.LogWarning($"{LOG_TAG} [CATALOG] No runtime version set for transform");
                        return id;
                    }

                    // Rewrite path to point to the current runtime version (folder/permalink swap).
                    var rewritten = ConvertToVersionPath(id, currentRuntimeVersion);
                    if (!ReferenceEquals(rewritten, id) && !string.Equals(rewritten, id, StringComparison.Ordinal))
                    {
                        if (config.logVerbose)
                        {
                            Debug.Log($"{LOG_TAG} [CATALOG] Rewriting bundle path:\n  {id}\n  -> {rewritten}");
                        }
                        return rewritten;
                    }
                    return id;
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"{LOG_TAG} [CATALOG] Error in InternalIdTransformFunc: {ex.Message}");
                    return loc?.InternalId ?? "";
                }
            };

            Debug.Log($"{LOG_TAG} [CATALOG] InternalIdTransformFunc installed for version: {currentRuntimeVersion}");
        }

        // Add this method to clear the transform function when needed
        private void ClearInternalIdTransformFunc()
        {
            Addressables.ResourceManager.InternalIdTransformFunc = null;
            Debug.Log($"{LOG_TAG} [CATALOG] InternalIdTransformFunc cleared");
        }

        private IEnumerator CheckRemoteCatalogChanges(string version, Action<bool> onResult, Action<string> onError)
        {
            string hashUrl = GetDynamicCatalogHashUrl(version);

            using (var req = UnityWebRequest.Get(hashUrl))
            {
                req.timeout = (int)config.requestTimeout;
                yield return req.SendWebRequest();

#if UNITY_2020_2_OR_NEWER
                bool success = req.result == UnityWebRequest.Result.Success;
#else
                bool success = !req.isNetworkError && !req.isHttpError;
#endif
                if (success)
                {
                    string remoteHash = req.downloadHandler.text.Trim();
                    string cachedHash = GetCachedCatalogHash();
                    bool hasChanges = !string.Equals(remoteHash, cachedHash, StringComparison.Ordinal);

                    if (hasChanges)
                    {
                        currentCatalogHash = remoteHash;
                        SaveCatalogHash(remoteHash);
                    }

                    onResult?.Invoke(hasChanges);
                }
                else
                {
                    string errorMessage = GetNetworkErrorMessage(req);
                    if (IsNetworkError(req))
                    {
                        // Treat pure network errors as "no changes" to avoid nagging the user.
                        onResult?.Invoke(false);
                    }
                    else
                    {
                        onError?.Invoke(errorMessage);
                    }
                }
            }
        }

        // ---------- Helpers ----------

        private bool IsNetworkAvailable()
        {
            return Application.internetReachability != NetworkReachability.NotReachable;
        }

        private bool IsNetworkError(UnityWebRequest request)
        {
            // Conservative heuristics: treat common transient issues as network errors
            var err = request.error ?? string.Empty;
#if UNITY_2020_2_OR_NEWER
            return request.result == UnityWebRequest.Result.ConnectionError ||
                   err.Contains("Cannot resolve destination host") ||
                   err.Contains("Unable to complete SSL connection") ||
                   err.Contains("Timeout") ||
                   err.Contains("Connection refused") ||
                   err.Contains("Network is unreachable") ||
                   err.Contains("Host is unreachable");
#else
            return request.isNetworkError ||
                   err.Contains("Cannot resolve destination host") ||
                   err.Contains("Unable to complete SSL connection") ||
                   err.Contains("Timeout") ||
                   err.Contains("Connection refused") ||
                   err.Contains("Network is unreachable") ||
                   err.Contains("Host is unreachable");
#endif
        }

        private string GetNetworkErrorMessage(UnityWebRequest request)
        {
#if UNITY_2020_2_OR_NEWER
            switch (request.result)
            {
                case UnityWebRequest.Result.ConnectionError:
                    return $"Connection error: {request.error}";
                case UnityWebRequest.Result.DataProcessingError:
                    return $"Data processing error: {request.error}";
                case UnityWebRequest.Result.ProtocolError:
                    return $"Protocol error: {request.error} (Response code: {request.responseCode})";
                default:
                    return request.error ?? "Unknown network error";
            }
#else
            if (request.isNetworkError) return $"Connection error: {request.error}";
            if (request.isHttpError)     return $"Protocol error: {request.error} (Response code: {request.responseCode})";
            return request.error ?? "Unknown network error";
#endif
        }

        private string GetDynamicCatalogUrl(string version)
        {
            // Example: https://cdn/game/{version}/Android/catalog_{version}.json
#if UNITY_IOS
            return $"{config.catalogBaseUrl}/{version}/iOS/catalog_{version}.json";
#else
            return $"{config.catalogBaseUrl}/{version}/Android/catalog_{version}.json";
#endif
        }

        private string GetDynamicCatalogHashUrl(string version)
        {
            // Example: https://cdn/game/{version}/Android/catalog_{version}.hash
#if UNITY_IOS
            return $"{config.catalogBaseUrl}/{version}/iOS/catalog_{version}.hash";
#else
            return $"{config.catalogBaseUrl}/{version}/Android/catalog_{version}.hash";
#endif
        }

        private void SaveCatalogHash(string hash)
        {
            PlayerPrefs.SetString(PlayerPrefsKeys.CATALOG_HASH, hash);
            PlayerPrefs.Save();
        }

        private string GetCachedCatalogHash()
        {
            return PlayerPrefs.GetString(PlayerPrefsKeys.CATALOG_HASH, "");
        }

        /// <summary>
        /// Rewrites the given URL to use the provided version.
        /// Supports patterns like /V_1.0/, /v1.0/, /1.0/, or falls back to /Addressables/{version}/...
        /// </summary>
        private string ConvertToVersionPath(string originalPath, string targetVersion)
        {
            try
            {
                if (string.IsNullOrEmpty(originalPath) || string.IsNullOrEmpty(targetVersion))
                    return originalPath;

                // Patterns we’ll replace with /{targetVersion}/
                var patterns = new[]
                {
                    @"/V_\d+\.\d+/",   // /V_1.0/
                    @"/v\d+\.\d+/",    // /v1.0/
                    @"/\d+\.\d+/",     // /1.0/
                };

                foreach (var pat in patterns)
                {
                    var rx = new Regex(pat);
                    if (rx.IsMatch(originalPath))
                        return rx.Replace(originalPath, $"/{targetVersion}/");
                }

                // Fallback: try to replace the first segment after /Addressables/
                const string marker = "/Addressables/";
                int idx = originalPath.IndexOf(marker, StringComparison.Ordinal);
                if (idx >= 0)
                {
                    var basePart = originalPath.Substring(0, idx);
                    var remaining = originalPath.Substring(idx + marker.Length);
                    var segments = remaining.Split('/');
                    if (segments.Length >= 2)
                    {
                        segments[0] = targetVersion; // swap first segment under /Addressables/
                        var newRemaining = string.Join("/", segments);
                        return $"{basePart}{marker}{newRemaining}";
                    }
                }

                // If nothing matches, leave unchanged.
                return originalPath;
            }
            catch (Exception ex)
            {
                Debug.LogError($"{LOG_TAG} [CATALOG] Path conversion error: {ex.Message}");
                return originalPath;
            }
        }
    }
}

//public static class CatalogSwitcher
//{
//    private const string LOG_TAG = "[ADDRESSABLES]";

//    // Call this before loading a new catalog version
//    public static void SwitchCatalog()
//    {
//        Debug.Log($"{LOG_TAG} Clearing old catalog and AssetBundleProvider cache...");

//        // 1️⃣ Remove all loaded locators
//        var locators = new List<IResourceLocator>(Addressables.ResourceLocators);
//        foreach (var locator in locators)
//        {
//            if (locator != null)
//            {
//                Addressables.RemoveResourceLocator(locator);
//            }
//        }

//        // 2️⃣ Clear all loaded bundles from AssetBundleProvider
//        var providerType = typeof(AssetBundleProvider);
//        var loadedBundlesField = providerType.GetField("m_LoadedAssetBundles",
//            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);

//        if (loadedBundlesField != null)
//        {
//            foreach (var provider in Addressables.ResourceLocators)
//            {
//                if (provider is AssetBundleProvider)
//                {
//                    var dict = loadedBundlesField.GetValue(provider) as IDictionary;
//                    if (dict != null)
//                    {
//                        dict.Clear();
//                        Debug.Log($"{LOG_TAG} Cleared {dict.Count} loaded bundles from provider.");
//                    }
//                }
//            }
//        }

//        Debug.Log($"{LOG_TAG} Old catalog and bundles cleared. Ready to load new catalog.");
//    }

//    // Optional: release all cached bundles in PlayerPrefs/LocalCache
//    public static IEnumerator ClearCachedBundles(Action onComplete = null)
//    {
//        var cacheOp = Caching.ClearCache();
//        while (!cacheOp)
//            yield return null;

//        Debug.Log($"{LOG_TAG} AssetBundle cache cleared.");
//        onComplete?.Invoke();
//    }
//}
