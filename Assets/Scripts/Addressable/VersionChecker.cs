using System;
using System.Collections;
using Nukebox.Games.Addressable;
using UnityEngine;
using static Nukebox.Games.Addressable.AddressableConstants;

namespace AddressableManagement
{
    public class VersionChecker : IVersionChecker
    {
        private const string LOG_TAG = "[ADDRESSABLES]";

        private string cachedVersion;
        private bool isInitialized = false;

        public string CachedVersion => cachedVersion;
        public bool IsInitialized => isInitialized;

        private AddressableConfig config;
        private AddressableFirebaseConfig addressableFirebaseConfig;

        public void Initialize(AddressableConfig configData, AddressableFirebaseConfig firebaseConfig)
        {
            config = configData;
            addressableFirebaseConfig = firebaseConfig;
            LoadCachedVersion();
            isInitialized = true;
        }

        public void CheckVersion(Action<string> onVersionReceived, Action<string> onError)
        {
            if (!isInitialized)
            {
                onError?.Invoke("VersionChecker not initialized");
                return;
            }

            Debug.Log($"{LOG_TAG} [VERSION] Checking Firebase Remote Config...");
            ActivateRemoteConfig(onVersionReceived, onError);
        }

        private void ActivateRemoteConfig(Action<string> onVersionReceived, Action<string> onError)
        {
            if (addressableFirebaseConfig == null)
            {
                string error = "AddressableFirebaseConfig is null";
                Debug.LogError($"{LOG_TAG} [VERSION] {error}");
                onError?.Invoke(error);
                return;
            }

            string firebaseVersion = addressableFirebaseConfig.BundleVersion;

            if (string.IsNullOrEmpty(firebaseVersion))
            {
                string error = "Firebase BundleVersion is null or empty";
                Debug.LogError($"{LOG_TAG} [VERSION] {error}");
                onError?.Invoke(error);
                return;
            }

            Debug.Log($"{LOG_TAG} [VERSION] Firebase Remote Config returned: '{firebaseVersion}'");

            // Cache the version locally for next session
            cachedVersion = firebaseVersion;
            SaveCachedVersion(firebaseVersion);

            Debug.Log($"{LOG_TAG} [VERSION] ✅ Version resolved: '{firebaseVersion}'");
            onVersionReceived?.Invoke(firebaseVersion);
        }

        private void LoadCachedVersion()
        {
            cachedVersion = PlayerPrefs.GetString(PlayerPrefsKeys.CACHED_VERSION, "");

            if (!string.IsNullOrEmpty(cachedVersion))
            {
                Debug.Log($"{LOG_TAG} [VERSION] Loaded cached version: '{cachedVersion}'");
            }
            else
            {
                Debug.Log($"{LOG_TAG} [VERSION] No cached version found");
            }
        }

        private void SaveCachedVersion(string version)
        {
            if (string.IsNullOrEmpty(version))
            {
                Debug.LogWarning($"{LOG_TAG} [VERSION] Attempted to save empty version");
                return;
            }

            PlayerPrefs.SetString(PlayerPrefsKeys.CACHED_VERSION, version);
            PlayerPrefs.Save();
            Debug.Log($"{LOG_TAG} [VERSION] Cached version saved: '{version}'");
        }

        public void ClearCachedVersion()
        {
            PlayerPrefs.DeleteKey(PlayerPrefsKeys.CACHED_VERSION);
            PlayerPrefs.Save();
            cachedVersion = "";
            Debug.Log($"{LOG_TAG} [VERSION] Cached version cleared");
        }
    }
}