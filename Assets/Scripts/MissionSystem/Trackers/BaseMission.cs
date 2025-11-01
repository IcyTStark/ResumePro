using System;
using System.Collections.Generic;
using Nukebox.Games.Mission.ScriptableObjects;
using Nukebox.Games.MissionSystem.Interfaces;
using UnityEngine; // For logging

namespace Nukebox.Games.MissionSystem.Trackers
{
    public abstract class BaseMission<T> : IMission<T> where T : IComparable<T>
    {
        #region Variables
        public string Id { get; protected set; }
        public string Name { get; protected set; }
        public string Description { get; protected set; }
        public T TargetValue { get; protected set; }
        public T CurrentProgress { get; protected set; }
        public bool IsCompleted => CompareProgress(CurrentProgress, TargetValue);

        public bool IsSpecialMission { get; private set; }
        public bool IsClaimed { get; private set; }

        public long RewardAmount { get; protected set; }

        public string SpecialMissionTitle { get; protected set; }

        public string SuccessDescription { get; protected set; }

        public string ProgressGroup { get; protected set; }

        public string TitleLocalizationKey { get; protected set; }

        public MissionButtonType MissionButtonType { get; protected set; }

        public event Action<IMission<T>> OnMissionCompleted;
        public event Action<IMission<T>> OnMissionProgressed;
        public event Action<IMission<T>> OnMissionClaimed;

        private readonly IMissionProgressHandler _progressHandler;
        #endregion

        #region Constructor
        protected BaseMission(string group, string id, string name,string titleLocalizationKey, string specialMissionTitle, string description, string successDescription, bool isSpecialMission, long rewardAmount, T target,
            IMissionProgressHandler progressHandler, MissionButtonType missionButtonType)
        {
            ProgressGroup = group;
            Id = id;
            Name = name;
            SpecialMissionTitle = specialMissionTitle;
            Description = description;
            SuccessDescription = successDescription;
            TargetValue = target;
            _progressHandler = progressHandler;
            IsSpecialMission = isSpecialMission;
            TitleLocalizationKey = titleLocalizationKey;
            RewardAmount = rewardAmount;
            MissionButtonType = missionButtonType;

            CurrentProgress = _progressHandler.LoadMissionProgress<T>(Id);
            IsClaimed = _progressHandler.GetMissionClaimStatus($"{Id}_claimed");
           // //Debug.Log($"[Mission System] Mission '{Name}' initialized. Current Progress: {CurrentProgress}, Target: {TargetValue}, Claimed: {IsClaimed}");
        }
        #endregion

        #region Methods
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

        public virtual void AddProgress(T amount)
        {
            if (IsCompleted)
            {
           //     //Debug.Log($"[Mission System] Mission '{Name}' is already completed. Progress cannot be added.");
                return;
            }

            CurrentProgress = AddCurrentProgress(CurrentProgress, amount);

            // Save progress using injected handler
            _progressHandler.SaveMissionProgress(Id, CurrentProgress);
            OnMissionProgressed?.Invoke(this);

            if (CompareProgress(CurrentProgress, TargetValue))
            {
                OnMissionCompleted?.Invoke(this);
            }
        }

        public void ForceComplete()
        {
            if (IsCompleted)
            {
                return;
            }

            CurrentProgress = TargetValue;

            _progressHandler.SaveMissionProgress(Id, CurrentProgress);

            OnMissionProgressed?.Invoke(this);

            if (CompareProgress(CurrentProgress, TargetValue))
            {
                OnMissionCompleted?.Invoke(this);
            }
        }

        private T AddCurrentProgress(T current, T amount)
        {
            if (typeof(T) == typeof(int))
            {
                return (T)(object)((int)(object)current + (int)(object)amount);
            }
            else if (typeof(T) == typeof(float))
            {
                return (T)(object)((float)(object)current + (float)(object)amount);
            }
            else if (typeof(T) == typeof(string))
            {
                return (T)(object)((string)(object)current + (string)(object)amount);
            }
            else if (typeof(T) == typeof(TimeSpan))
            {
                return (T)(object)((TimeSpan)(object)current + (TimeSpan)(object)amount);
            }
            else if (typeof(T) == typeof(long))
            {
                return (T)(object)((long)(object)current + (long)(object)amount);
            }
            else
            {
                throw new InvalidOperationException("Unsupported addition for the type.");
            }
        }


        public virtual void Complete()
        {
           // //Debug.Log($"[Mission System] Mission '{Name}' manually completed.");
            OnMissionCompleted?.Invoke(this);
        }

        public void ClaimReward()
        {
            if (!IsCompleted || IsClaimed)
            {
                //Debug.LogWarning($"[Mission System] Mission '{Name}' cannot be claimed. IsCompleted: {IsCompleted}, IsClaimed: {IsClaimed}");
                return;
            }

            IsClaimed = true;

            _progressHandler.SaveMissionClaimStatus(Id, IsClaimed);

         //   //Debug.Log($"[Mission System] Mission '{Name}' reward claimed.");

            OnMissionClaimed?.Invoke(this);
        }
        #endregion
    }
}