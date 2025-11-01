using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nukebox.Games.Mission.ScriptableObjects
{
    [CreateAssetMenu(fileName = "MissionButtonMappingConfig", menuName = "ScriptableObjects/Mission/ButtonMappingConfig")]
    public class MissionButtonMappingConfigSO : ScriptableObject
    {
        #region Variables
        [Header("Button ID Mappings")]
        [SerializeField] private List<ButtonIdMapping> buttonMappings = new List<ButtonIdMapping>();

        [Header("Default Button IDs")]
        [SerializeField] private string defaultCapacityButtonId = "CapacityUpgradeButton";
        [SerializeField] private string defaultServeTimeButtonId = "ServeTimeUpgradeButton";
        [SerializeField] private string defaultVolunteerButtonId = "VolunteerUpgradeButton";
        [SerializeField] private string defaultSpecialItemButtonId = "SpecialItemUpgradeButton";

        [Header("Booster Button IDs")]
        [SerializeField] private string aartiButtonId = "AartiBoosterButton";
        [SerializeField] private string vipDarshanButtonId = "VipDarshanBoosterButton";
        [SerializeField] private string bhajanButtonId = "BhajanBoosterButton";
        #endregion

        #region Methods
        public string GetButtonId(FacilityTypes facilityType, int facilityInstance, MissionButtonType buttonType)
        {
            // First try to find specific mapping
            var mapping = buttonMappings.FirstOrDefault(m =>
                m.facilityType == facilityType &&
                m.facilityInstance == facilityInstance &&
                m.buttonType == buttonType);

            if (mapping != null && !string.IsNullOrEmpty(mapping.buttonId))
            {
                return mapping.buttonId;
            }

            // Fall back to default button IDs
            return buttonType switch
            {
                MissionButtonType.CapacityBuyButton => defaultCapacityButtonId,
                MissionButtonType.ServeTimeUpgradeButton => defaultServeTimeButtonId,
                MissionButtonType.BhaktsBuyButton => defaultVolunteerButtonId,
                MissionButtonType.SpecialItemUpgradeButton => defaultSpecialItemButtonId,
                MissionButtonType.AartiBoosterButton => aartiButtonId,
                MissionButtonType.VipDarshanBoosterButton => vipDarshanButtonId,
                MissionButtonType.BhajanBoosterButton => bhajanButtonId,
                _ => string.Empty
            };
        }

        // Helper method to add mappings at runtime or in editor
        public void AddMapping(FacilityTypes facilityType, int facilityInstance, MissionButtonType buttonType, string buttonId)
        {
            var existing = buttonMappings.FirstOrDefault(m =>
                m.facilityType == facilityType &&
                m.facilityInstance == facilityInstance &&
                m.buttonType == buttonType);

            if (existing != null)
            {
                existing.buttonId = buttonId;
            }
            else
            {
                buttonMappings.Add(new ButtonIdMapping
                {
                    facilityType = facilityType,
                    facilityInstance = facilityInstance,
                    buttonType = buttonType,
                    buttonId = buttonId
                });
            }
        }
        #endregion
    }

    public enum MissionButtonType
    {
        UnlockFacility,
        CapacityBuyButton,
        ServeTimeUpgradeButton,
        BhaktsBuyButton,
        SpecialItemUpgradeButton,
        AartiBoosterButton,
        VipDarshanBoosterButton,
        BhajanBoosterButton,
        Unknown,
        DonationLevelButton,
        DonationCapacity
    }

    [System.Serializable]
    public class ButtonIdMapping
    {
        public FacilityTypes facilityType;
        public int facilityInstance; // 0 = A, 1 = B, 2 = C
        public MissionButtonType buttonType;
        public string buttonId;
    }
}
