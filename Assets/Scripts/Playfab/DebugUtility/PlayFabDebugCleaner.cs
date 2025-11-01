using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nukebox.Games.Playfab.Controller;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Nukebox.Games.DebugUtility
{
    public class PlayFabDebugCleaner : MonoBehaviour
    {
        [Header("Debug Options")]
        [SerializeField] private bool _deleteLocalData = true;
        [SerializeField] private bool _deletePlayFabData = true;
        [SerializeField] private bool _deletePlayerPrefs = true;
        [SerializeField] private bool _forceDeleteRegisteredChunks = true;

        public async void DeleteAllDataAndCloseGame()
        {
            try
            {
                Debug.Log("Starting data deletion...");

                if (_deletePlayFabData)
                {
                    await DeletePlayFabData();
                }

                if (_deleteLocalData)
                {
                    await DeleteLocalData();
                }

                if (_deletePlayerPrefs)
                {
                    DeletePlayerPrefs();
                }

                Debug.Log("All data deleted successfully");

                await Task.Delay(1000);
                CloseGame();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to delete data: {ex.Message}");
            }
        }

        public async void DeleteAllDataOnly()
        {
            try
            {
                Debug.Log("Starting data deletion...");

                if (_deletePlayFabData)
                {
                    await DeletePlayFabData();
                }

                if (_deleteLocalData)
                {
                    await DeleteLocalData();
                }

                if (_deletePlayerPrefs)
                {
                    DeletePlayerPrefs();
                }

                Debug.Log("All data deleted successfully");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to delete data: {ex.Message}");
            }
        }

        private async Task DeletePlayFabData()
        {
            var syncManager = PlayerDataSyncManager.Instance;
            if (syncManager == null || !syncManager.IsReady)
            {
                Debug.Log("PlayFab not connected - skipping cloud data deletion");
                return;
            }

            Debug.Log("Getting existing PlayFab data...");

            try
            {
                // Step 1: Get what actually exists in PlayFab first
                var tcs1 = new TaskCompletionSource<Dictionary<string, Nukebox.Games.Playfab.Model.UserDataRecord>>();

                var registeredKeys = GetAllDataChunkKeys();
                var keysToCheck = registeredKeys.Count > 0 ? registeredKeys : null;

                syncManager.GetUserData(keysToCheck, result =>
                {
                    if (result.IsSuccess)
                        tcs1.SetResult(result.Data);
                    else
                    {
                        Debug.LogError($"Failed to get PlayFab data: {result.ErrorMessage}");
                        tcs1.SetResult(new Dictionary<string, Nukebox.Games.Playfab.Model.UserDataRecord>());
                    }
                });

                var existingData = await tcs1.Task;

                if (existingData.Count == 0)
                {
                    Debug.Log("No PlayFab data found to delete");

                    if (_forceDeleteRegisteredChunks && registeredKeys.Count > 0)
                    {
                        Debug.Log($"Force deleting {registeredKeys.Count} registered chunk keys...");
                        await ForceDeleteRegisteredChunks(registeredKeys);
                    }
                    return;
                }

                // Step 2: Prepare valid keys for deletion
                var existingKeys = existingData.Keys
                    .Where(k => !string.IsNullOrWhiteSpace(k))
                    .ToList();

                if (existingKeys.Count == 0)
                {
                    Debug.LogWarning("No valid keys found to delete");
                    return;
                }

                Debug.Log($"Found {existingKeys.Count} existing keys in PlayFab: [{string.Join(", ", existingKeys)}]");

                var deletionData = new Dictionary<string, string>();
                foreach (var key in existingKeys)
                    deletionData[key] = null; // null = delete in PlayFab

                if (deletionData.Count == 0)
                {
                    Debug.LogWarning("Deletion dictionary is empty - nothing to delete");
                    return;
                }

                // Step 3: Split deletion data into batches of 10
                var batches = deletionData
                    .Select((pair, index) => new { pair, index })
                    .GroupBy(x => x.index / 10)
                    .Select(g => g.ToDictionary(x => x.pair.Key, x => x.pair.Value))
                    .ToList();

                Debug.Log($"Deleting PlayFab data in {batches.Count} batch(es)...");

                // Step 4: Process batches sequentially
                int batchIndex = 1;
                foreach (var batch in batches)
                {
                    var tcs2 = new TaskCompletionSource<bool>();

                    Debug.Log($"Deleting batch {batchIndex}/{batches.Count} with {batch.Count} keys...");

                    syncManager.UpdateUserData(batch, result =>
                    {
                        if (result.IsSuccess)
                        {
                            Debug.Log($"Batch {batchIndex}/{batches.Count} deleted successfully ({batch.Count} keys)");
                            tcs2.SetResult(true);
                        }
                        else
                        {
                            Debug.LogError($"Failed to delete batch {batchIndex}/{batches.Count}: {result.ErrorMessage}");
                            Debug.LogError($"Attempted to delete keys: {string.Join(", ", batch.Keys)}");
                            tcs2.SetResult(false);
                        }
                    });

                    await tcs2.Task;
                    batchIndex++;
                }

                Debug.Log("✅ All PlayFab data batches processed successfully.");

                // Step 5: Force delete remaining registered keys if enabled
                if (_forceDeleteRegisteredChunks)
                {
                    var remainingKeys = registeredKeys
                        .Except(existingKeys)
                        .Where(k => !string.IsNullOrWhiteSpace(k))
                        .ToList();

                    if (remainingKeys.Count > 0)
                    {
                        Debug.Log($"Force deleting {remainingKeys.Count} additional registered keys...");
                        await ForceDeleteRegisteredChunks(remainingKeys);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error during PlayFab data deletion: {ex.Message}");
                Debug.LogError($"Stack trace: {ex.StackTrace}");
            }
        }

        private async Task ForceDeleteRegisteredChunks(List<string> keys)
        {
            if (keys.Count == 0)
            {
                Debug.Log("No keys to force delete");
                return;
            }

            var syncManager = PlayerDataSyncManager.Instance;
            if (syncManager == null || !syncManager.IsReady)
            {
                Debug.LogWarning("Sync manager not ready for force deletion");
                return;
            }

            try
            {
                // Validate and filter keys
                var validKeys = keys.Where(k => !string.IsNullOrWhiteSpace(k)).ToList();

                if (validKeys.Count == 0)
                {
                    Debug.LogWarning("No valid keys to force delete after filtering");
                    return;
                }

                Debug.Log($"Force deleting {validKeys.Count} keys: [{string.Join(", ", validKeys)}]");

                var deletionData = new Dictionary<string, string>();
                foreach (var key in validKeys)
                {
                    deletionData[key] = null; // null = delete in PlayFab
                }

                var tcs = new TaskCompletionSource<bool>();

                syncManager.UpdateUserData(deletionData, result =>
                {
                    if (result.IsSuccess)
                    {
                        Debug.Log($"Force deleted {deletionData.Count} registered chunk keys");
                        tcs.SetResult(true);
                    }
                    else
                    {
                        Debug.LogWarning($"Force deletion failed: {result.ErrorMessage}");
                        Debug.LogWarning($"This is normal if keys didn't exist in PlayFab");
                        tcs.SetResult(false);
                    }
                });

                await tcs.Task;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Force deletion error: {ex.Message}");
                Debug.LogWarning("This is normal if keys didn't exist");
            }
        }

        private async Task DeleteLocalData()
        {
            try
            {
                Debug.Log("Clearing local data...");

                // Use LocalStorageService if available
                if (LocalStorageService.GetAllDataKeys().Count > 0)
                {
                    await LocalStorageService.ClearAllDataAsync();
                    Debug.Log("Local data cleared via LocalStorageService");
                    return;
                }

                // Fallback to manual deletion
                await Task.Run(() =>
                {
                    // Get paths on main thread first
                    string dataFolder = System.IO.Path.Combine(Application.persistentDataPath, "PlayerData");

                    // Clear data folder
                    if (System.IO.Directory.Exists(dataFolder))
                    {
                        System.IO.Directory.Delete(dataFolder, true);
                        Debug.Log("Local data folder deleted");
                    }
                    else
                    {
                        Debug.Log("No local data folder found");
                    }
                });

                Debug.Log("Local data cleared");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to clear local data: {ex.Message}");
            }
        }

        private void DeletePlayerPrefs()
        {
            try
            {
                PlayerPrefs.DeleteAll();
                PlayerPrefs.Save();
                Debug.Log("PlayerPrefs cleared");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to clear PlayerPrefs: {ex.Message}");
            }
        }

        private void CloseGame()
        {
            Debug.Log("Closing game...");

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        #region Debug Methods

        /// <summary>
        /// Show what's currently in PlayFab (for debugging)
        /// </summary>
        [ContextMenu("Show PlayFab Data")]
        public async void ShowPlayFabData()
        {
            var syncManager = PlayerDataSyncManager.Instance;
            if (syncManager == null || !syncManager.IsReady)
            {
                Debug.Log("PlayFab not connected");
                return;
            }

            try
            {
                var tcs = new TaskCompletionSource<Dictionary<string, Nukebox.Games.Playfab.Model.UserDataRecord>>();

                // Get all registered keys
                var registeredKeys = GetAllDataChunkKeys();
                var keysToCheck = registeredKeys.Count > 0 ? registeredKeys : null;

                syncManager.GetUserData(keysToCheck, result =>
                {
                    if (result.IsSuccess)
                    {
                        tcs.SetResult(result.Data);
                    }
                    else
                    {
                        Debug.LogError($"Failed to get PlayFab data: {result.ErrorMessage}");
                        tcs.SetResult(new Dictionary<string, Nukebox.Games.Playfab.Model.UserDataRecord>());
                    }
                });

                var data = await tcs.Task;

                Debug.Log($"=== PlayFab Data Debug Info ===");
                Debug.Log($"Registered chunks: {registeredKeys.Count}");
                Debug.Log($"PlayFab data entries: {data.Count}");

                if (data.Count == 0)
                {
                    Debug.Log("No data found in PlayFab");
                }
                else
                {
                    Debug.Log($"PlayFab contains {data.Count} keys:");
                    foreach (var kvp in data)
                    {
                        var preview = kvp.Value.Value?.Length > 50 ?
                            kvp.Value.Value.Substring(0, 50) + "..." :
                            kvp.Value.Value ?? "null";
                        var lastUpdated = kvp.Value.LastUpdated.ToString("yyyy-MM-dd HH:mm:ss");
                        Debug.Log($"  {kvp.Key}: {preview} (Updated: {lastUpdated})");
                    }
                }

                // Show registered keys that aren't in PlayFab
                var missingKeys = registeredKeys.Except(data.Keys).ToList();
                if (missingKeys.Count > 0)
                {
                    Debug.Log($"Registered chunks NOT in PlayFab ({missingKeys.Count}): [{string.Join(", ", missingKeys)}]");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error showing PlayFab data: {ex.Message}");
            }
        }

        /// <summary>
        /// Show local data information
        /// </summary>
        [ContextMenu("Show Local Data")]
        public void ShowLocalData()
        {
            try
            {
                Debug.Log("=== Local Data Debug Info ===");

                var localKeys = LocalStorageService.GetAllDataKeys();
                Debug.Log($"Local storage contains {localKeys.Count} keys:");

                foreach (var key in localKeys)
                {
                    bool exists = LocalStorageService.HasData(key);
                    Debug.Log($"  {key}: {(exists ? "EXISTS" : "MISSING")}");
                }

                if (localKeys.Count == 0)
                {
                    Debug.Log("No local data found");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error showing local data: {ex.Message}");
            }
        }

        /// <summary>
        /// Show sync manager status
        /// </summary>
        [ContextMenu("Show Sync Status")]
        public void ShowSyncStatus()
        {
            try
            {
                var syncManager = PlayerDataSyncManager.Instance;
                if (syncManager == null)
                {
                    Debug.Log("PlayerDataSyncManager not found");
                    return;
                }

                Debug.Log("=== Sync Manager Status ===");
                Debug.Log($"Initialized: {syncManager.IsInitialized}");
                Debug.Log($"Connected: {syncManager.IsConnected}");
                Debug.Log($"Ready: {syncManager.IsReady}");

                var syncStatus = syncManager.GetSyncStatus();
                Debug.Log($"Registered chunks: {syncStatus.Count}");

                foreach (var kvp in syncStatus)
                {
                    string status = kvp.Value ? "SYNCED" : "DIRTY";
                    Debug.Log($"  {kvp.Key}: {status}");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error showing sync status: {ex.Message}");
            }
        }

        #endregion

        #region Utility Methods

        private List<string> GetAllDataChunkKeys()
        {
            var syncManager = PlayerDataSyncManager.Instance;
            if (syncManager == null)
            {
                Debug.LogWarning("PlayerDataSyncManager not found");
                return new List<string>();
            }

            // Get sync status which includes registered chunks
            var status = syncManager.GetSyncStatus();
            var keys = new List<string>(status.Keys);

            return keys;
        }

        /// <summary>
        /// Quick method to clear everything
        /// </summary>
        //[ContextMenu("Clear All Data (No Close)")]
        //public void QuickClearAll()
        //{
        //    _ = DeleteAllDataOnly();
        //}

        /// <summary>
        /// Clear only local data
        /// </summary>
        [ContextMenu("Clear Local Data Only")]
        public void ClearLocalOnly()
        {
            _ = DeleteLocalData();
        }

        /// <summary>
        /// Clear only PlayFab data
        /// </summary>
        [ContextMenu("Clear PlayFab Data Only")]
        public void ClearPlayFabOnly()
        {
            _ = DeletePlayFabData();
        }

        #endregion
    }
}