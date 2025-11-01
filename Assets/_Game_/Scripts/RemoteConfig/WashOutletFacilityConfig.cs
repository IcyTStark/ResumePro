using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.RemoteConfig
{
    [CreateAssetMenu(fileName = "WashOutletFacilityConfig", menuName = "Firebase/Facilities/WashOutletFacility", order = 1)]
    public class WashOutletFacilityConfig : FirebaseAsset
    {
        #region Variables
        [Header("Wash Outlet Properties")]
        [SerializeField] private int[] noOfTaps = new int[4] { 2, 0, 0, 0 }; 
        [SerializeField] private float cleanseTime = 1f; 
        [SerializeField] private int[] capacityUpgrades = new int[4] { 10, 0, 0, 0 };
        [SerializeField] private int[] punyaUpgradeCost = new int[3] { 0, 0, 0 };
        [SerializeField] private int divinityRequiredForDuplicate = 0;

        public int GetNoOfTaps(int upgradeLevel) => GetUpgradeValue(noOfTaps, upgradeLevel);
        public int GetCapacity(int upgradeLevel) => GetUpgradeValue(capacityUpgrades, upgradeLevel);
        public int GetPunyaCost(int upgradeLevel) => GetUpgradeValue(punyaUpgradeCost, upgradeLevel - 1);
        public float CleanseTime => cleanseTime;
        public int DivinityRequiredForDuplicate => divinityRequiredForDuplicate;
        #endregion

        #region Methods
        private int GetUpgradeValue(int[] array, int level)
        {
            return (level >= 0 && level < array.Length) ? array[level] : array[0];
        }
        #endregion
    }
}
