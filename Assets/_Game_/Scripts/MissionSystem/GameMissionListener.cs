using System;
using System.Collections.Generic;
using System.Linq;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore.Manager;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.MissionSystem.Core;
using Nukebox.Games.MissionSystem.Data;
using Nukebox.Games.MissionSystem.Enum;
using Nukebox.Games.MissionSystem.Interfaces;
using Nukebox.Games.RemoteConfig;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.MissionSystem
{
    public class GameMissionListener : MonoBehaviour
    {
        #region Variables

        private static GameMissionListener instance;
        public static GameMissionListener Instance
        {
            get
            {
                if (instance == null)
                {
                    var existingInstance = FindAnyObjectByType<GameMissionListener>();
                    if (existingInstance != null)
                    {
                        instance = existingInstance;
                    }
                    else
                    {
                        GameObject singletonObj = new GameObject(nameof(GameMissionListener));
                        instance = singletonObj.AddComponent<GameMissionListener>();
                        DontDestroyOnLoad(singletonObj);
                    }
                }
                return instance;
            }
        }

        //private MissionManager<int> _MissionManagerLong;
        //public MissionManager<int> MissionManagerLong => _MissionManagerLong ??= new MissionManager<int>();

        private MissionManager<long> _missionManagerLong;
        public MissionManager<long> MissionManagerLong => _missionManagerLong ??= new MissionManager<long>();

        private MissionConfig missionConfig;
        private ISignalManager signalManager;
        private IMissionProgressHandler _progressHandler;
        public IMissionProgressHandler ProgressHandler => _progressHandler ??= new JsonMissionProgressHandler();

        public MissionConfig MissionConfig => missionConfig;
        #endregion

        #region Methods
        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            missionConfig = FirebaseAssetManager.Instance.GetFirebaseAsset<MissionConfig>();
            signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager.AddListener<OnDataLoadedSignal>(OnDataLoaded);
            signalManager.AddListener<LoadDataAfterMigrationSignal>(LoadDataAfterMigration);
            SubscribeListener();
        }

        public bool IsANewPlayer()
        {
            return SaveSystemHelper.Preferences.Data.isFirstTimeUser;
        }

        private void OnDataLoaded(OnDataLoadedSignal signal)
        {
            if (VersionDetector.shouldControlGameLoading && !IsANewPlayer())
                return;

            Initialize();
            signalManager.RemoveListener<OnDataLoadedSignal>(OnDataLoaded);
        }

        private void LoadDataAfterMigration(LoadDataAfterMigrationSignal signal)
        {
            Debug.LogError($"[VersionChecker] Signal Received");

            Initialize();
            signalManager.RemoveListener<LoadDataAfterMigrationSignal>(LoadDataAfterMigration);
        }

        private void SubscribeListener()
        {
            MissionEvents.OnMissionProgress += UpdateProgress;
            signalManager.AddListener<OnTempleUpgradeAnimationCompleteSignal>(UpdateNextMissions);

            signalManager?.AddListener<OnDivinityLevelIncreased>(UpdateNextMissions);
        }

        private void UpdateNextMissions(OnTempleUpgradeAnimationCompleteSignal signal)
        {
            var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
            CompletePreviousMissions(divinityLevel);

            var actionMissionPool = missionConfig.GetDivinityMissionData();
            //MissionManagerLong.SetActivePool(actionMissionPool.missionIds);
            MissionManagerLong.SetActivePool(actionMissionPool.missionIds);

            // MissionManagerLong.AssignActiveMissions();
            MissionManagerLong.AssignActiveMissions();
        }

        private void CompletePreviousMissions(int currentDivinity)
        {
            var missionConfig = MissionConfig;
            var missionManager = MissionManagerLong;

            // Get all missions from divinity 0 to current
            for (int divinity = 0; divinity < currentDivinity; divinity++)
            {
                var divinityData = missionConfig.divinityMissionMapping.Find(d => d.divinityLevel == divinity);

                if (divinityData != null)
                {
                    foreach (var missionId in divinityData.missionIds)
                    {
                        var mission = missionManager.GetMission(missionId);

                        if (mission != null && !mission.IsClaimed)
                        {
                            // Complete and claim the mission
                            if (!mission.IsCompleted)
                                mission.ForceComplete();

                            missionManager.ClaimReward(missionId, autoClaim: true);
                        }
                    }
                }
            }
        }

        private void UpdateNextMissions(OnDivinityLevelIncreased signal)
        {
            // var actionMissionPool = missionConfig.GetDivinityMissionData();
            // //MissionManagerLong.SetActivePool(actionMissionPool.missionIds);
            // MissionManagerLong.SetActivePool(actionMissionPool.missionIds);

            //// MissionManagerLong.AssignActiveMissions();
            // MissionManagerLong.AssignActiveMissions();
        }

        private void Initialize()
        {
            var groupedMissions = missionConfig.Missions
            .GroupBy(mission => mission.Type)
            .ToDictionary(group => group.Key, group => group.ToList());

            var missionsLong = CreateMissions<long>(groupedMissions[MissionDataType.Int], ProgressHandler);
            //  MissionManagerLong.Initialize(missionsInt);
            MissionManagerLong.Initialize(missionsLong);

            var actionMissionPool = missionConfig.GetDivinityMissionData();
            // MissionManagerLong.SetActivePool(actionMissionPool.missionIds);
            MissionManagerLong.SetActivePool(actionMissionPool.missionIds);

            //  MissionManagerLong.AssignActiveMissions();
            MissionManagerLong.AssignActiveMissions();
        }

        private void OnDisable()
        {


        }

        private void OnDestroy()
        {
            MissionEvents.OnMissionProgress -= UpdateProgress;
            //MissionManagerLong.OnActiveMissionsChanged -= OnActiveMissionChangedMethod;
            signalManager?.RemoveListener<OnDivinityLevelIncreased>(UpdateNextMissions);
            signalManager.RemoveListener<OnTempleUpgradeAnimationCompleteSignal>(UpdateNextMissions);
        }

        private void UpdateProgress(string id, object progress)
        {
            if (progress is int intValue)
            {
                MissionManagerLong.UpdateProgress(id, (long)intValue);
            }
            else if (progress is long longValue)
            {
                MissionManagerLong.UpdateProgress(id, longValue);
            }
            else
            {
                Debug.LogError($"Unsupported progress type: {progress.GetType()}");
            }
        }

        private List<IMission<T>> CreateMissions<T>(List<MissionData> missions, IMissionProgressHandler progressHandler) where T : IComparable<T>
        {
            List<IMission<T>> missionList = new List<IMission<T>>();

            foreach (var item in missions)
            {
                object target = ConvertTargetValue(item.TargetValue, typeof(T));

                if (target != null)
                    missionList.Add(new ExampleSimpleMission<T>(item.GroupName, item.Id, item.Name, item.titleLocalizationKey, item.SpecialMissionTitle, item.Description, item.SuccessDescription, item.isMissionSpecial, item.rewardAmount, (T)target, progressHandler, item.missionButtonType));
                else
                    Debug.LogError($"Failed to parse target value for mission {item.Name} of type {typeof(T)}");
            }

            return missionList;
        }

        private object ConvertTargetValue(string targetValue, Type targetType)
        {
            try
            {
                if (targetType == typeof(long))
                    return long.Parse(targetValue);
                if (targetType == typeof(int))
                    return int.Parse(targetValue);
                if (targetType == typeof(float))
                    return float.Parse(targetValue);
                if (targetType == typeof(TimeSpan))
                    return TimeSpan.Parse(targetValue);
                if (targetType == typeof(string))
                    return targetValue;
            }
            catch (Exception e)
            {
                Debug.LogError($"Error parsing target value: {e.Message}");
            }

            return null;
        }
        #endregion
    }
}

public class LoadDataAfterMigrationSignal
{

}
