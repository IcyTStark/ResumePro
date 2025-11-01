using Nukebox.Games.Mission.Interface;
using Nukebox.Games.Mission.ScriptableObjects;
using Nukebox.Games.MissionSystem;
using Nukebox.Games.MissionSystem.Data;
using Nukebox.Games.MissionSystem.Interfaces;

namespace Nukebox.Games.Mission.Manager
{
    public class MissionButtonMapper : IMissionButtonMapper
    {
        #region Variables
        private readonly MissionButtonMappingConfigSO _config;
        private readonly FacilityPlacementManager _facilityPlacementManager;
        #endregion

        #region Contructor
        public MissionButtonMapper(MissionButtonMappingConfigSO config)
        {
            _config = config;
            _facilityPlacementManager = UnityEngine.Object.FindFirstObjectByType<FacilityPlacementManager>();
        }

        #endregion

        #region Methods
        public string GetButtonIdForMission(IMission<long> mission)
        {
            var missionConfig = GameMissionListener.Instance.MissionConfig;
            var missionData = missionConfig.Missions.Find(m => m.Id == mission.Id);

            if (missionData == null) return string.Empty;

            // Parse facility information
            FacilityTypes facilityType = default;
            int facilityInstance = 0;

            if (!string.IsNullOrEmpty(missionData.facilityType))
            {
                System.Enum.TryParse(missionData.facilityType, out facilityType);
                facilityInstance = missionData.facilityInstance;
            }

            // Determine button type from mission
            var buttonType = DetermineButtonType(mission, missionData);

            // Handle unlock facility missions - find unlock button
            if (buttonType == MissionButtonType.UnlockFacility)
            {
                return GetUnlockButtonId(facilityType, facilityInstance);
            }

            // Get button ID from config
            return _config.GetButtonId(facilityType, facilityInstance, buttonType);
        }

        private MissionButtonType DetermineButtonType(IMission<long> mission, MissionData missionData)
        {
            var name = mission.Name.ToLower();
            var description = mission.Description.ToLower();

            // Check for booster missions
            if (name.Contains("aarti")) return MissionButtonType.AartiBoosterButton;
            if (name.Contains("vip darshan")) return MissionButtonType.VipDarshanBoosterButton;
            if (name.Contains("bhajan")) return MissionButtonType.BhajanBoosterButton;

            // Check for upgrade missions
            if (name.Contains("capacity") || description.Contains("capacity"))
                return MissionButtonType.CapacityBuyButton;

            if (name.Contains("serve time") || name.Contains("servetime") || name.Contains("speed"))
                return MissionButtonType.ServeTimeUpgradeButton;

            if (name.Contains("volunteer") || name.Contains("bhakt") || name.Contains("worker"))
                return MissionButtonType.BhaktsBuyButton;

            if (name.Contains("prasad") || name.Contains("flower") || name.Contains("food") || name.Contains("special"))
                return MissionButtonType.SpecialItemUpgradeButton;

            // Check if it's an unlock mission
            if (name.Contains("unlock") || name.Contains("build") || name.Contains("place"))
                return MissionButtonType.UnlockFacility;

            return MissionButtonType.Unknown;
        }

        private string GetUnlockButtonId(FacilityTypes facilityType, int facilityInstance)
        {
            // Create a standard ID for unlock buttons
            var instanceLetter = facilityInstance switch
            {
                0 => "A",
                1 => "B",
                2 => "C",
                _ => "A"
            };

            return $"Unlock{facilityType}{instanceLetter}Button";
        }
        #endregion
    }
}
