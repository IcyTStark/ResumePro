using Nukebox.Games.Analytics.Core;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.MissionSystem.Interfaces;
using Nukebox.Games.MissionSystem.Trackers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.MissionSystem.Core
{
    public class MissionManager<T> where T : IComparable<T>
    {
        #region Variables
        private static readonly List<IMission<T>> _allMissions = new();
        private static readonly List<IMission<T>> _activeMissions = new();
        private static Dictionary<string, IMissionTracker<T>> _trackers = new();
        private static List<IMission<T>> activeMissionPool;
        private static IMission<T> specialMission;

        public List<IMission<T>> ActiveMissions => _activeMissions;
        public IMission<T> SpecialMission => specialMission;
        public event Action<List<IMission<T>>> OnActiveMissionsChanged;
        public event Action<IMission<T>> OnMissionRewardClaimed;
        public event Action OnMissionPoolChanged;
        #endregion

        #region Constructor
        public MissionManager()
        {
            //Debug.Log("[Mission System] MissionManager initialized.");
        }
        #endregion

        #region Methods
        public void Initialize(List<IMission<T>> missions)
        {
            _allMissions.AddRange(missions);
            foreach (var mission in _allMissions)
            {
                if (!_trackers.ContainsKey(mission.Id))
                {
                    _trackers[mission.Id] = new MissionTracker<T>(mission);
                    RefreshCompletedMissions(mission);

                    //Debug.Log($"[Mission System] Tracker initialized for mission {mission.Id}");
                }
            }
            //Debug.Log($"[Mission System] {missions.Count} missions initialized.");
        }

        private void RefreshCompletedMissions(IMission<T> mission)
        {
            if (!mission.IsCompleted)
            {
                if (CompareProgress(mission.CurrentProgress, mission.TargetValue))
                {
                    UpdateProgress(mission.Id, mission.TargetValue);
                }
            }
        }

        public void SetActivePool(List<string> missionPool)
        {
            activeMissionPool = _allMissions.Where(m => missionPool.Contains(m.Id) && !m.IsSpecialMission).ToList();
            specialMission = _allMissions.Find(x => missionPool.Contains(x.Id) && x.IsSpecialMission == true);
            //Debug.Log($"[Mission System] Active mission pool set with {activeMissionPool.Count} missions.");
            OnMissionPoolChanged?.Invoke();
        }

        public void AssignActiveMissions(int missionAssignCount = 3)
        {
            if(DidClaimAllMissions())
            {
                var signalManager = ServiceLocator.GetService<ISignalManager>();
                signalManager.SendSignal(new OpenGameOverUISignal());

                var analytics = SaveSystemHelper.Analytics.Data;
                if (analytics.isGameEnded)    // early return without triggering analytics
                    return;

                analytics.isGameEnded = true; // set to true and then trigger analytics
                TriggerGameCompleteAnalytics();
                Save();
            }

            var newMissions = activeMissionPool.Where(m => !m.IsClaimed
                && !_activeMissions.Exists(am => am.Id == m.Id)
                && !m.IsSpecialMission).Take(missionAssignCount).ToList();

            if (newMissions.Count > 0)
            {
                _activeMissions.AddRange(newMissions);
            }

            _activeMissions.RemoveAll(mission => mission.IsClaimed);

            OnActiveMissionsChanged?.Invoke(_activeMissions);
        }

        private void TriggerGameCompleteAnalytics()
        {
            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.SngGameComplete, AnalyticsProviders.Singular);
        }

        protected async void Save()
        {

        }

        public void UpdateProgress(string missionId, T amount)
        {
            if (string.IsNullOrEmpty(missionId))
            {
                Debug.LogWarning("[Mission System] Mission ID is null or empty.");
                return;
            }

            if (_trackers.TryGetValue(missionId, out var tracker))
            {
                tracker.TrackProgress(amount);
            }
        }

        public void ClaimReward(string missionId, bool autoClaim = false)
        {
            var mission = _allMissions.FirstOrDefault(m => m.Id == missionId);
            if (mission != null)
            {
                mission.ClaimReward();

                if (!autoClaim)
                {
                    //Debug.Log($"[Mission System] Reward claimed for mission {missionId}.");
                    OnMissionRewardClaimed?.Invoke(mission);

                    _activeMissions.Remove(mission);
                    AssignActiveMissions();
                }
            }
            else
            {
                Debug.LogWarning($"[Mission System] Mission with ID {missionId} not found.");
            }
        }

        public int GetTotalClaimedMissionsInActivePool()
        {
            var claimedCount = activeMissionPool.Where(m => m.IsClaimed).Count();
            claimedCount += (specialMission?.IsClaimed ?? false) ? 1 : 0;
            //Debug.Log($"[Mission System] Total claimed missions in active pool: {claimedCount}");
            return claimedCount;
        }


        public int GetTotalMissionsInActivePool()
        {
            var missionCount = activeMissionPool.Count;
            // Include special mission in count if it exists
            if (specialMission != null)
            {
                missionCount += 1;
            }
            //Debug.Log($"[Mission System] Total missions in active pool: {missionCount}");
            return missionCount;
        }

        public int GetTotalUnClaimedMissionsInActivePool()
        {
            var unclaimedCount = activeMissionPool.Count(m => !m.IsClaimed);
            // Include special mission in count if it exists and isn't claimed
            if (specialMission != null && !specialMission.IsClaimed)
            {
                unclaimedCount += 1;
            }
            //Debug.Log($"[Mission System] Total unclaimed missions in active pool: {unclaimedCount}");
            return unclaimedCount;
        }

        public bool DidClaimAllMissionFromCurrentPool()
        {
            var regularMissionsClaimed = activeMissionPool.All(m => m.IsClaimed);
            var specialMissionClaimed = specialMission == null || specialMission.IsClaimed;

            var allClaimed = regularMissionsClaimed && specialMissionClaimed;
            //Debug.Log($"[Mission System] All missions claimed from current pool: {allClaimed}");
            return allClaimed;
        }

        public bool DidClaimAllMissionFromCurrentPoolWithoutSpecialMission()
        {
            var regularMissionsClaimed = activeMissionPool.All(m => m.IsClaimed);
            return regularMissionsClaimed;
        }

        public bool IsMissionIDClaimed(string missionID)
        {
            var mission = _allMissions.Find(m => m.Id == missionID);

            if (mission == null)
            {
                Debug.LogError("Mission Not Found");
                return false;
            }

            return mission.IsClaimed;
        }

        public int TotalNumberOfMissionClaimed()
        {
            var isAllMissionClaimed = _allMissions.Count(m => m.IsClaimed);
            return isAllMissionClaimed;
        }

        public bool DidClaimAllMissions()
        {
            var isAllMissionClaimed = _allMissions.All(m => m.IsClaimed);
            return isAllMissionClaimed;
        }

        public void ForceCompleteSpecificMission(IMission<T> mission)
        {
            mission.ForceComplete();
            Debug.Log($"[Mission System] Mission {mission.Id} force-completed.");
        }

        public void ForceCompleteAndClaimAllMissionsInCurrentPool()
        {
            foreach (var mission in activeMissionPool)
            {
                if (!mission.IsCompleted)
                {
                    mission.ForceComplete();
                    //Debug.Log($"[Mission System] Mission {mission.Id} force-completed.");
                }

                if (!mission.IsClaimed)
                {
                    ClaimReward(mission.Id);
                }
            }

            if (specialMission != null)
            {
                if (!specialMission.IsCompleted)
                {
                    specialMission.ForceComplete();
                    //Debug.Log($"[Mission System] Special mission {specialMission.Id} force-completed.");
                }

                if (!specialMission.IsClaimed)
                {
                    ClaimReward(specialMission.Id);
                }
            }

            //Debug.Log("[Mission System] All missions in the current pool have been force-completed and claimed.");
        }

        public IMission<T> GetMission(string id)
        {
            return _allMissions.Find(x => x.Id == id);
        }

        private bool CompareProgress(T current, T target)
        {
            if (typeof(T) == typeof(int))
            {
                return Comparer<T>.Default.Compare(current, target) >= 0;
            }
            if (typeof(T) == typeof(long))
            {
                return Comparer<T>.Default.Compare(current, target) >= 0;
            }
            else if (typeof(T) == typeof(float))
            {
                return Comparer<T>.Default.Compare(current, target) >= 0;
            }
            else if (typeof(T) == typeof(string))
            {
                return current.Equals(target);
            }
            else if (typeof(T) == typeof(TimeSpan))
            {
                return Comparer<T>.Default.Compare(current, target) >= 0;
            }
            else
            {
                throw new InvalidOperationException("Unsupported comparison for the type.");
            }
        }

        internal bool IsMissionExist(string value)
        {
            return _allMissions.Any(x => x.Id == value);
        }

        #endregion
    }
}
