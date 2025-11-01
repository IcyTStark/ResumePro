using UnityEngine;
using UnityEditor;
using AddressableManagement;
using static Nukebox.Games.Addressable.AddressableConstants;

namespace AddressableManagement.Editor
{
    public class AddressableCacheCleaner : EditorWindow
    {
        [MenuItem("Addressables/Clear All Cache")]
        public static void ClearAllCache()
        {
            if (EditorUtility.DisplayDialog("Clear Addressable Cache",
                "This will clear all Addressable download cache, including:\n\n" +
                "• Downloaded bundles\n" +
                "• Cached catalog data\n" +
                "• Version information\n" +
                "• Unity cache\n\n" +
                "Are you sure you want to continue?",
                "Clear Cache", "Cancel"))
            {
                ClearCacheInternal();
            }
        }

        private static void ClearCacheInternal()
        {
            try
            {
                // Clear PlayerPrefs related to Addressables
                PlayerPrefs.DeleteKey(PlayerPrefsKeys.CACHE_VERSION);
                PlayerPrefs.DeleteKey(PlayerPrefsKeys.CACHE_VALIDITY);
                PlayerPrefs.DeleteKey(PlayerPrefsKeys.CATALOG_HASH);
                PlayerPrefs.DeleteKey(PlayerPrefsKeys.CACHED_VERSION);
                PlayerPrefs.Save();

                // Clear Unity cache
                if (Caching.ClearCache())
                {
                    Debug.Log("[AddressableCacheCleaner] Unity cache cleared successfully");
                }

                // Clear Addressables cache (if available at runtime)
                if (Application.isPlaying)
                {
                    UnityEngine.AddressableAssets.Addressables.CleanBundleCache();

                    // Clear through AddressableManager if available
                    var manager = AddressableManager.Instance;
                    if (manager != null)
                    {
                        // Force reinitialize to clear internal state
                        manager.StartCoroutine(manager.Reinitialize());
                    }
                }

                Debug.Log("[AddressableCacheCleaner] ✅ All Addressable cache cleared successfully!");

                EditorUtility.DisplayDialog("Cache Cleared",
                    "Addressable cache has been cleared successfully!\n\n" +
                    "Next time you run the game, all assets will be downloaded fresh.",
                    "OK");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[AddressableCacheCleaner] Error clearing cache: {ex.Message}");

                EditorUtility.DisplayDialog("Error",
                    $"Failed to clear cache:\n{ex.Message}",
                    "OK");
            }
        }

        // Alternative context menu option
        [MenuItem("CONTEXT/AddressableManager/Clear All Cache")]
        public static void ClearCacheFromContext(MenuCommand command)
        {
            ClearAllCache();
        }

        // Quick clear without confirmation (for development)
        [MenuItem("Addressables/Clear All Cache (No Confirmation) %#c")]
        public static void QuickClearCache()
        {
            ClearCacheInternal();
        }
    }
}