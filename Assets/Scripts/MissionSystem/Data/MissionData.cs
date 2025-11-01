using System;
using NaughtyAttributes;
using Nukebox.Games.Mission.ScriptableObjects;
using Nukebox.Games.MissionSystem.Enum;
using UnityEngine;

namespace Nukebox.Games.MissionSystem.Data
{
    [Serializable]
    public class MissionData
    {
        #region Variables
        public string Id;
        public string GroupName;
        public string Name;
        public string SpecialMissionTitle;
        [TextArea]
        public string Description;
        [TextArea]
        public string SuccessDescription;
        public MissionDataType Type;
        public string TargetValue;
        public bool isMissionSpecial = false;
        public int rewardAmount;
        public string titleLocalizationKey;
        public string facilityType;
        public int facilityInstance = 0;
        public MissionButtonType missionButtonType;
        #endregion

        #region Methods
        #endregion
    }
}
