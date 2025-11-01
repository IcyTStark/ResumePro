using Nukebox.Games.Playfab.Controller;
using Nukebox.Games.Playfab.Interface;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nukebox.Games.GameSaveSystem.Data
{
    public class MissionProgressSaveHandler : SyncableDataChunk<MissionProgressSaveData>
    {
        public override string Key => "MissionProgressSaveData";

        protected override void OnDataLoaded()
        {
            // Ensure collections are initialized after loading
            Data.missionProgress ??= new Dictionary<string, float>();
            Data.missionClaimStatus ??= new Dictionary<string, bool>();
        }

        public override ISyncableDataChunk Clone()
        {
            var clone = new MissionProgressSaveHandler();
            clone.LoadFromCleanJson(ToJson());
            return clone;
        }

        // Mission progress methods
        public T GetMissionProgress<T>(string missionId) where T : IComparable<T>
        {
            if (Data.missionProgress.TryGetValue(missionId, out float progress))
            {
                try
                {
                    return (T)Convert.ChangeType(progress, typeof(T));
                }
                catch (Exception)
                {
                    return default(T);
                }
            }
            return default(T);
        }

        public void SetMissionProgress<T>(string missionId, T progress) where T : IComparable<T>
        {
            try
            {
                float progressValue = Convert.ToSingle(progress);
                ModifyData(d => d.missionProgress[missionId] = progressValue);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MissionProgressSaveHandler] Failed to set progress for {missionId}: {ex.Message}");
            }
        }

        public bool GetMissionClaimStatus(string missionId)
        {
            return Data.missionClaimStatus.TryGetValue(missionId, out bool status) && status;
        }

        public void SetMissionClaimStatus(string missionId, bool isClaimed)
        {
            ModifyData(d => d.missionClaimStatus[missionId] = isClaimed);
        }

        public void ClearMissionProgress(string missionId)
        {
            ModifyData(d =>
            {
                d.missionProgress.Remove(missionId);
                d.missionClaimStatus.Remove(missionId);
            });
        }

        public Dictionary<string, float> GetAllMissionProgress()
        {
            return new Dictionary<string, float>(Data.missionProgress);
        }

        public Dictionary<string, bool> GetAllClaimStatus()
        {
            return new Dictionary<string, bool>(Data.missionClaimStatus);
        }

        // Helper methods for common progress types
        public int GetMissionProgressInt(string missionId)
        {
            return GetMissionProgress<int>(missionId);
        }

        public float GetMissionProgressFloat(string missionId)
        {
            return GetMissionProgress<float>(missionId);
        }

        public void SetMissionProgressInt(string missionId, int progress)
        {
            SetMissionProgress(missionId, progress);
        }

        public void SetMissionProgressFloat(string missionId, float progress)
        {
            SetMissionProgress(missionId, progress);
        }
    }
}