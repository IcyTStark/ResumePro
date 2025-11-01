using System;
using Nukebox.Games.MissionSystem.Interfaces;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using Nukebox.Games.Playfab.Controller;

namespace Nukebox.Games.MissionSystem.Core
{
    /// <summary>
    /// PlayFab-integrated mission progress handler using Newtonsoft.Json
    /// </summary>
    public partial class JsonMissionProgressHandler : IMissionProgressHandler
    {
        #region Variables
        private MissionProgressSaveHandler _saveHandler;
        #endregion

        #region Constructor
        public JsonMissionProgressHandler()
        {
            InitializeSaveHandler();
        }
        #endregion

        #region Methods
        private void InitializeSaveHandler()
        {
            _saveHandler = TryGetSaveHandler();

            if (_saveHandler == null)
            {
                Debug.LogWarning("[JsonMissionProgressHandler] Mission progress save handler not available yet, will retry on first use");
            }
            else
            {
                Debug.Log("[JsonMissionProgressHandler] Mission progress save handler initialized successfully");
            }
        }

        private MissionProgressSaveHandler TryGetSaveHandler()
        {
            // Try SaveSystemHelper first (if implemented)
            try
            {
                var handler = SaveSystemHelper.MissionProgress;
                if (handler != null)
                {
                    Debug.Log("[JsonMissionProgressHandler] Found handler via SaveSystemHelper");
                    return handler;
                }
            }
            catch (Exception)
            {
                // SaveSystemHelper might not have MissionProgress property yet
            }

            // Try sync manager directly
            var syncManager = PlayerDataSyncManager.Instance;
            if (syncManager != null)
            {
                var handler = syncManager.GetDataChunk<MissionProgressSaveHandler>("MissionProgressData");
                if (handler != null)
                {
                    Debug.Log("[JsonMissionProgressHandler] Found handler via sync manager");
                    return handler;
                }

                // Register if not found
                Debug.Log("[JsonMissionProgressHandler] Handler not found, registering new one...");
                handler = new MissionProgressSaveHandler();
                syncManager.RegisterDataChunk(handler);
                return handler;
            }

            return null;
        }

        private void EnsureSaveHandler()
        {
            if (_saveHandler == null)
            {
                _saveHandler = TryGetSaveHandler();

                if (_saveHandler == null)
                {
                    Debug.LogError("[JsonMissionProgressHandler] Failed to initialize save handler - mission progress will not be saved");
                }
            }
        }

        public T LoadMissionProgress<T>(string missionId) where T : IComparable<T>
        {
            EnsureSaveHandler();

            if (_saveHandler == null)
            {
                Debug.LogWarning("[JsonMissionProgressHandler] Save handler not available for loading");
                return default(T);
            }

            try
            {
                return _saveHandler.GetMissionProgress<T>(missionId);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[JsonMissionProgressHandler] Failed to load mission progress for {missionId}: {ex.Message}");
                return default(T);
            }
        }

        public void SaveMissionProgress<T>(string missionId, T progress) where T : IComparable<T>
        {
            EnsureSaveHandler();

            if (_saveHandler == null)
            {
                Debug.LogWarning("[JsonMissionProgressHandler] Save handler not available for saving");
                return;
            }

            try
            {
                _saveHandler.SetMissionProgress(missionId, progress);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[JsonMissionProgressHandler] Failed to save mission progress for {missionId}: {ex.Message}");
            }
        }

        public void SaveMissionClaimStatus(string missionId, bool isClaimed)
        {
            EnsureSaveHandler();

            if (_saveHandler == null)
            {
                Debug.LogWarning("[JsonMissionProgressHandler] Save handler not available for saving claim status");
                return;
            }

            try
            {
                _saveHandler.SetMissionClaimStatus($"{missionId}_claimed", isClaimed);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[JsonMissionProgressHandler] Failed to save mission claim status for {missionId}: {ex.Message}");
            }
        }

        public bool GetMissionClaimStatus(string missionId)
        {
            EnsureSaveHandler();

            if (_saveHandler == null)
            {
                Debug.LogWarning("[JsonMissionProgressHandler] Save handler not available for getting claim status");
                return false;
            }

            return _saveHandler.GetMissionClaimStatus(missionId);
        }

        public void ClearMissionProgress(string missionId)
        {
            EnsureSaveHandler();

            if (_saveHandler == null)
            {
                Debug.LogWarning("[JsonMissionProgressHandler] Save handler not available for clearing progress");
                return;
            }

            try
            {
                _saveHandler.ClearMissionProgress(missionId);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[JsonMissionProgressHandler] Failed to clear mission progress for {missionId}: {ex.Message}");
            }
        }
        #endregion

        #region Cleanup
        public void StopSaving()
        {
            // No longer needed - PlayFab sync manager handles all saving
            Debug.Log("[JsonMissionProgressHandler] StopSaving called - PlayFab sync manager handles saving automatically");
        }
        #endregion
    }
}