using System;
using Nukebox.Games.Mission.ScriptableObjects;
using Nukebox.Games.MissionSystem.Interfaces;
using Nukebox.Games.MissionSystem.Trackers;

public class ExampleSimpleMission<T> : BaseMission<T> where T : IComparable<T>
{
    public ExampleSimpleMission(string group, string id, string name,string titleLocalizationKey, string specialMissionTitle, string description, string successDescription, bool isSpecialMission, long rewardAmount, T target,
        IMissionProgressHandler progressHandler, MissionButtonType missionButtonType)
        : base(group,id, name, titleLocalizationKey, specialMissionTitle, description, successDescription, isSpecialMission, rewardAmount, target, progressHandler, missionButtonType)
    {
    }
}