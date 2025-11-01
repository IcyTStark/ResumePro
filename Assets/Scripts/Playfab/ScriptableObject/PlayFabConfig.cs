using UnityEngine;

namespace Nukebox.Games.Playfab.ScriptableObjects
{
    /// <summary>
    /// Essential configuration settings for PlayFab integration system
    /// </summary>
    [CreateAssetMenu(fileName = "PlayFabConfig", menuName = "PlayFab/Configuration", order = 1)]
    public class PlayFabConfig : ScriptableObject
    {
        [Header("Authentication Settings")]
        [Tooltip("Maximum number of retry attempts for authentication")]
        [Range(1, 5)]
        public int maxRetryAttempts = 3;

        [Tooltip("Delay between retry attempts in seconds")]
        [Range(0.5f, 5f)]
        public float retryDelaySeconds = 2f;

        [Tooltip("Create account automatically if it doesn't exist")]
        public bool createAccountIfNotExists = true;

        [Header("Provider Settings")]
        [Tooltip("Enable Google Play Games authentication")]
        public bool enableGooglePlayAuth = false;

        [Tooltip("Enable Facebook authentication")]
        public bool enableFacebookAuth = false;

        [Tooltip("Enable email/password authentication")]
        public bool enableEmailAuth = false;

        [Tooltip("Enable Game Center authentication (iOS)")]
        public bool enableGameCenterAuth = false;

        [Header("Save Frequency Settings")]
        [Tooltip("How often to save data locally in seconds (0 = disabled)")]
        [Range(0, 300)] // Max 5 minutes
        public float localSaveFrequency = 30f;

        [Tooltip("How often to sync data to cloud in seconds (0 = disabled)")]
        [Range(0, 1800)] // Max 30 minutes
        public float cloudSyncFrequency = 300f;

        [Header("Data Synchronization")]
        [Tooltip("Automatically sync data when user logs in")]
        public bool autoSyncOnLogin = true;

        [Tooltip("Save local backups of all data")]
        public bool saveLocalBackups = true;

        [Tooltip("Batch size for sync operations")]
        [Range(1, 20)]
        public int syncBatchSize = 10;

        [Header("Debug Settings")]
        [Tooltip("Enable verbose logging for debugging")]
        public bool enableVerboseLogging = false;

        #region Validation

        private void OnValidate()
        {
            // Ensure reasonable values
            maxRetryAttempts = Mathf.Clamp(maxRetryAttempts, 1, 5);
            retryDelaySeconds = Mathf.Clamp(retryDelaySeconds, 0.5f, 5f);
            localSaveFrequency = Mathf.Clamp(localSaveFrequency, 0f, 300f);
            cloudSyncFrequency = Mathf.Clamp(cloudSyncFrequency, 0f, 1800f);
            syncBatchSize = Mathf.Clamp(syncBatchSize, 1, 20);
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Get retry delay with exponential backoff
        /// </summary>
        public float GetRetryDelay(int attemptNumber)
        {
            return retryDelaySeconds * Mathf.Pow(2, attemptNumber - 1);
        }

        /// <summary>
        /// Check if local save is enabled and get frequency
        /// </summary>
        public bool IsLocalSaveEnabled(out float frequency)
        {
            frequency = localSaveFrequency;
            return localSaveFrequency > 0;
        }

        /// <summary>
        /// Check if cloud sync is enabled and get frequency
        /// </summary>
        public bool IsCloudSyncEnabled(out float frequency)
        {
            frequency = cloudSyncFrequency;
            return cloudSyncFrequency > 0;
        }

        /// <summary>
        /// Check if any social auth providers are enabled
        /// </summary>
        public bool HasSocialAuthEnabled()
        {
            return enableGooglePlayAuth || enableFacebookAuth || enableGameCenterAuth;
        }

        /// <summary>
        /// Get enabled auth providers as flags
        /// </summary>
        public AuthProviderFlags GetEnabledProviders()
        {
            var flags = AuthProviderFlags.DeviceID; // Always enabled

            if (enableGooglePlayAuth) flags |= AuthProviderFlags.GooglePlay;
            if (enableFacebookAuth) flags |= AuthProviderFlags.Facebook;
            if (enableEmailAuth) flags |= AuthProviderFlags.Email;
            if (enableGameCenterAuth) flags |= AuthProviderFlags.GameCenter;

            return flags;
        }

        #endregion
    }

    /// <summary>
    /// Flags for enabled authentication providers
    /// </summary>
    [System.Flags]
    public enum AuthProviderFlags
    {
        None = 0,
        DeviceID = 1 << 0,
        GooglePlay = 1 << 1,
        Facebook = 1 << 2,
        Email = 1 << 3,
        GameCenter = 1 << 4,
        StudioAccount = 1 << 5
    }
}