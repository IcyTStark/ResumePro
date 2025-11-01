using System;
using System.Threading.Tasks;
using System.Collections;
using UnityEngine;
using Nukebox.Games.Playfab.Controller;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.Playfab.Interface;
using Nukebox.Games.Core;
using Nukebox.Games.Facility.DonationBox;

namespace Nukebox.Games.GameSaveSystem.Data
{
    public static class SaveSystemHelper
    {
        #region Data Access Properties

        public static CurrencySaveDataHandler Currency =>
            GetDataHandler<CurrencySaveDataHandler>("currency_data");

        public static DonationBoxProgressDataHandler DonationBox => GetDataHandler<DonationBoxProgressDataHandler>("donation_box");

        public static KarthikeyaSaveDataHandler KarthikeyaSaveData =>
            GetDataHandler<KarthikeyaSaveDataHandler>("KarthikeyaData");

        public static GameDataHandler GameData =>
            GetDataHandler<GameDataHandler>("GameData");

        public static PreferenceSaveDataHandler Preferences =>
            GetDataHandler<PreferenceSaveDataHandler>("PreferenceSaveData");

        public static FacilitiesMasterSaveDataHandler Facilities =>
            GetDataHandler<FacilitiesMasterSaveDataHandler>("FacilitiesData");

        public static FeedbackSaveDataHandler Feedback =>
            GetDataHandler<FeedbackSaveDataHandler>("FeedbackData");

        public static AnalyticsDataSaveHandler Analytics =>
            GetDataHandler<AnalyticsDataSaveHandler>("AnalyticsData");

        public static BoosterSaveDataHandler Boosters =>
            GetDataHandler<BoosterSaveDataHandler>("BoosterSaveData");

        public static PendingRewardsSaveDataHandler PendingRewards =>
            GetDataHandler<PendingRewardsSaveDataHandler>("PendingRewardsSaveData");

        public static RathyatraSaveDataHandler Rathyatra =>
            GetDataHandler<RathyatraSaveDataHandler>("RathyatraSaveData");

        public static WallPaperViewSaveDataHandler WallPaper =>
            GetDataHandler<WallPaperViewSaveDataHandler>("WallPaperViewSaveData");

        public static MissionProgressSaveHandler MissionProgress =>
            GetDataHandler<MissionProgressSaveHandler>("MissionProgressSaveData");

        public static DoubleMultiplierSaveDataHandler DoubleMultiplier =>
            GetDataHandler<DoubleMultiplierSaveDataHandler>("DoubleMultiplierData");

        public static FTUEProgressDataHandler FTUEProgressDataHandler =>
           GetDataHandler<FTUEProgressDataHandler>("ftue_data");

        #endregion

        #region Data Access

        private static T GetDataHandler<T>(string key) where T : class, ISyncableDataChunk
        {
            try
            {
                var syncManager = PlayerDataSyncManager.Instance;
                if (syncManager == null) return null;
                return syncManager.GetDataChunk<T>(key);
            }
            catch
            {
                return null;
            }
        }

        #endregion

        #region Core Methods

        /// <summary>
        /// Save all data using coroutines (fire and forget)
        /// </summary>
        public static void SaveAllData()
        {
            var syncManager = PlayerDataSyncManager.Instance;
            if (syncManager != null)
            {
                syncManager.SyncDirtyChunks();
            }
        }

        /// <summary>
        /// Save all data with async completion (uses coroutine wrapper)
        /// </summary>
        public static async Task SaveAllDataAsync()
        {
            var syncManager = PlayerDataSyncManager.Instance;
            if (syncManager == null)
            {
                return;
            }

            var tcs = new TaskCompletionSource<SyncResult>();

            // Subscribe to completion event
            Action<SyncResult> onCompleted = null;
            onCompleted = (result) =>
            {
                syncManager.OnSyncCompleted -= onCompleted;
                tcs.SetResult(result);
            };

            syncManager.OnSyncCompleted += onCompleted;

            // Start the sync
            syncManager.SyncDirtyChunks();

            // Wait for completion
            await tcs.Task;
        }

        /// <summary>
        /// Save all data locally only (for offline scenarios)
        /// </summary>
        public static void SaveAllDataLocally()
        {
            var syncManager = PlayerDataSyncManager.Instance;
            if (syncManager != null)
            {
                syncManager.SaveAllChunksLocally();
            }
        }

        /// <summary>
        /// Load all data chunks
        /// </summary>
        public static void LoadAllData()
        {
            var syncManager = PlayerDataSyncManager.Instance;
            if (syncManager != null)
            {
                syncManager.LoadAllChunks();
            }
        }

        /// <summary>
        /// Load all data with async completion
        /// </summary>
        public static async Task LoadAllDataAsync()
        {
            var syncManager = PlayerDataSyncManager.Instance;
            if (syncManager == null)
            {
                return;
            }

            var tcs = new TaskCompletionSource<bool>();

            // Create a simple completion tracker
            bool loadingStarted = false;
            int initialChunkCount = 0;
            int loadedChunkCount = 0;

            Action<string, bool> onChunkLoaded = null;
            onChunkLoaded = (chunkKey, success) =>
            {
                if (!loadingStarted)
                {
                    loadingStarted = true;
                    var status = syncManager.GetSyncStatus();
                    initialChunkCount = status.Count;
                }

                if (success)
                {
                    loadedChunkCount++;
                }

                // Complete when all chunks are processed
                if (loadedChunkCount >= initialChunkCount && initialChunkCount > 0)
                {
                    syncManager.OnChunkLoaded -= onChunkLoaded;
                    tcs.SetResult(true);
                }
            };

            syncManager.OnChunkLoaded += onChunkLoaded;

            // Start loading
            syncManager.LoadAllChunks();

            // Timeout after 30 seconds
            var timeoutTask = Task.Delay(30000);
            var completedTask = await Task.WhenAny(tcs.Task, timeoutTask);

            if (completedTask == timeoutTask)
            {
                syncManager.OnChunkLoaded -= onChunkLoaded;
                Debug.LogWarning("[SaveSystemHelper] LoadAllDataAsync timed out");
            }
        }

        #endregion

        #region Status Properties

        /// <summary>
        /// Check if the save system is ready to use
        /// </summary>
        public static bool IsReady
        {
            get
            {
                var syncManager = PlayerDataSyncManager.Instance;
                return syncManager != null && syncManager.IsInitialized;
            }
        }

        /// <summary>
        /// Check if we're connected to PlayFab
        /// </summary>
        public static bool IsOnline
        {
            get
            {
                var syncManager = PlayerDataSyncManager.Instance;
                return syncManager != null && syncManager.IsConnected;
            }
        }

        /// <summary>
        /// Check if PlayFab service is ready
        /// </summary>
        public static bool IsPlayFabReady
        {
            get
            {
                var syncManager = PlayerDataSyncManager.Instance;
                return syncManager != null && syncManager.IsReady;
            }
        }

        /// <summary>
        /// Get detailed sync status information
        /// </summary>
        public static SaveSystemStatus GetStatus()
        {
            var syncManager = PlayerDataSyncManager.Instance;
            if (syncManager == null)
            {
                return new SaveSystemStatus
                {
                    IsReady = false,
                    IsOnline = false,
                    IsPlayFabReady = false,
                    TotalChunks = 0,
                    SyncedChunks = 0,
                    ErrorMessage = "Sync manager not available"
                };
            }

            var syncStatus = syncManager.GetSyncStatus();
            var syncedCount = 0;
            foreach (var kvp in syncStatus)
            {
                if (kvp.Value) // Value is true when chunk is synced (not dirty)
                {
                    syncedCount++;
                }
            }

            return new SaveSystemStatus
            {
                IsReady = syncManager.IsInitialized,
                IsOnline = syncManager.IsConnected,
                IsPlayFabReady = syncManager.IsReady,
                TotalChunks = syncStatus.Count,
                SyncedChunks = syncedCount,
                SyncProgress = syncStatus.Count > 0 ? (float)syncedCount / syncStatus.Count : 1f
            };
        }

        #endregion

        #region Utility Methods

        /// <summary>
        /// Register a data chunk with the sync manager
        /// </summary>
        public static void RegisterDataChunk(ISyncableDataChunk dataChunk)
        {
            var syncManager = PlayerDataSyncManager.Instance;
            if (syncManager != null && dataChunk != null)
            {
                syncManager.RegisterDataChunk(dataChunk);
            }
        }

        /// <summary>
        /// Unregister a data chunk from the sync manager
        /// </summary>
        public static void UnregisterDataChunk(string key)
        {
            var syncManager = PlayerDataSyncManager.Instance;
            if (syncManager != null && !string.IsNullOrEmpty(key))
            {
                syncManager.UnregisterDataChunk(key);
            }
        }

        /// <summary>
        /// Mark specific data chunk as dirty to trigger sync
        /// </summary>
        public static void MarkChunkDirty(string key)
        {
            var chunk = GetDataChunk(key);
            if (chunk != null)
            {
                chunk.MarkAsDirty();
            }
        }

        /// <summary>
        /// Get a data chunk by key (generic version)
        /// </summary>
        public static ISyncableDataChunk GetDataChunk(string key)
        {
            var syncManager = PlayerDataSyncManager.Instance;
            if (syncManager == null) return null;

            // Try to get chunk using reflection or known types
            return syncManager.GetDataChunk<ISyncableDataChunk>(key);
        }

        /// <summary>
        /// Check if a specific data chunk exists and is loaded
        /// </summary>
        public static bool HasDataChunk(string key)
        {
            return GetDataChunk(key) != null;
        }

        #endregion
    }

    #region Supporting Classes

    /// <summary>
    /// Status information for the save system
    /// </summary>
    public class SaveSystemStatus
    {
        public bool IsReady { get; set; }
        public bool IsOnline { get; set; }
        public bool IsPlayFabReady { get; set; }
        public int TotalChunks { get; set; }
        public int SyncedChunks { get; set; }
        public float SyncProgress { get; set; }
        public string ErrorMessage { get; set; }

        public override string ToString()
        {
            return $"Ready: {IsReady}, Online: {IsOnline}, PlayFab: {IsPlayFabReady}, " +
                   $"Chunks: {SyncedChunks}/{TotalChunks} ({SyncProgress:P1})";
        }
    }

    #endregion
}