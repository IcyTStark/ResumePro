using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.RemoteConfig
{
    [CreateAssetMenu(fileName = "ShoeLockerConfig", menuName = "Firebase/Facilities/ShoeLocker", order = 1)]
    public class ShoeLockerConfig:FirebaseAsset
    {
        #region Variables
        [Header("Shoe Locker Properties")]
        [SerializeField] private int[] punyaEarned = new int[4] { 0, 0, 0, 0 };
        [SerializeField] private int[] lockerSpace = new int[4] { 0, 0, 0, 0 };
        [SerializeField] private float[] serveTime = new float[4] { 0f, 0f, 0f, 0f };
        [SerializeField] private int[] numberOfBhakts = new int[4] { 0, 0, 0, 0 };
        [SerializeField] private float cleanseTime = 0f;
        [SerializeField] private int[] bhaktHireCost = new int[4] { 0, 0, 0, 0 };
        [SerializeField] private int[] capacity = new int[4] { 0, 0, 0, 0 };
        [SerializeField] private int[] punyaUpgradeCost = new int[3] { 0, 0, 0 };
        [SerializeField] private int divinityRequiredForDuplicate = 0;

        public int GetPunyaEarned(int upgradeLevel) => GetUpgradeValue(punyaEarned, upgradeLevel);
        public int GetLockerSpace(int upgradeLevel) => GetUpgradeValue(lockerSpace, upgradeLevel);
        public float GetServeTime(int upgradeLevel) => GetUpgradeValue(serveTime, upgradeLevel);
        public int GetNumberOfBhakts(int upgradeLevel) => GetUpgradeValue(numberOfBhakts, upgradeLevel);
        public float CleanseTime => cleanseTime;
        public int GetBhaktHireCost(int upgradeLevel) => GetUpgradeValue(bhaktHireCost, upgradeLevel);
        public int GetCapacity(int upgradeLevel) => GetUpgradeValue(capacity, upgradeLevel);
        public int GetPunyaCost(int upgradeLevel) => GetUpgradeValue(punyaUpgradeCost, upgradeLevel - 1);
        public int DivinityRequiredForDuplicate => divinityRequiredForDuplicate;
        #endregion

        #region Methods
        private T GetUpgradeValue<T>(T[] array, int level)
        {
            return (level >= 0 && level < array.Length) ? array[level] : array[0];
        }
        #endregion
    }
}
