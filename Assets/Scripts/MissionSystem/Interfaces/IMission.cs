using System;
using Nukebox.Games.Mission.ScriptableObjects;

namespace Nukebox.Games.MissionSystem.Interfaces
{
    public interface IMission<T> where T : IComparable<T>
    {
        string Id { get; }
        string Name { get; }
        string SpecialMissionTitle { get; }
        string Description { get; }
        string SuccessDescription { get; }
        T TargetValue { get; }
        T CurrentProgress { get; }
        bool IsSpecialMission { get; }
        bool IsCompleted { get; }
        bool IsClaimed { get; }
        long RewardAmount { get; }
        string ProgressGroup { get; }
        string TitleLocalizationKey { get; }
        void ForceComplete();
        MissionButtonType MissionButtonType { get; }
        void AddProgress(T amount);
        void Complete();
        void ClaimReward();

        event Action<IMission<T>> OnMissionCompleted;
        event Action<IMission<T>> OnMissionProgressed;
        event Action<IMission<T>> OnMissionClaimed;
    }
}
