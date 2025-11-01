using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.RemoteConfig
{
    [CreateAssetMenu(fileName = "FlowerShopConfig", menuName = "Firebase/Facilities/FlowerShop", order = 1)]
    public class FlowerShopConfig : FirebaseAsset
    {
        #region Variables
        [Header("🌸 Flower Shop Properties")]
        [SerializeField] private int[] punyaEarned = new int[4] { 0, 0, 0, 0 }; // 🔥 Punya Earned
        [SerializeField] private float[] serveTime = new float[4] { 0f, 0f, 0f, 0f }; // ⏳ Serve Time
        [SerializeField] private int[] numberOfBhakts = new int[4] { 0, 0, 0, 0 }; // 🙏 No. of Bhakts
        [SerializeField] private float cleanseTime = 0f; // 🚿 Cleanse Time
        [SerializeField] private int[] bhaktHireCost = new int[4] { 0, 0, 0, 0 }; // 💰 Bhakt Hire Cost
        [SerializeField] private int[] capacity = new int[4] { 0, 0, 0, 0 }; // 🎒 Capacity
        [SerializeField] private int[] punyaUpgradeCost = new int[3] { 0, 0, 0 }; // 🔥 Punya Upgrade Cost
        [SerializeField] private int divinityRequiredForDuplicate = 0; // ✨ Divinity Required for Duplicate

        public int GetPunyaEarned(int upgradeLevel) => GetUpgradeValue(punyaEarned, upgradeLevel);
        public float GetServeTime(int upgradeLevel) => GetUpgradeValue(serveTime, upgradeLevel);
        public int GetNumberOfBhakts(int upgradeLevel) => GetUpgradeValue(numberOfBhakts, upgradeLevel);
        public float GetCleanseTime() => cleanseTime;
        public int GetBhaktHireCost(int upgradeLevel) => GetUpgradeValue(bhaktHireCost, upgradeLevel);
        public int GetCapacity(int upgradeLevel) => GetUpgradeValue(capacity, upgradeLevel);
        public int GetPunyaCost(int upgradeLevel) => GetUpgradeValue(punyaUpgradeCost, upgradeLevel - 1);
        public int GetDivinityRequiredForDuplicate() => divinityRequiredForDuplicate;
        #endregion

        #region Methods
        private T GetUpgradeValue<T>(T[] array, int level)
        {
            return (level >= 0 && level < array.Length) ? array[level] : array[0];
        }
        #endregion
    }
}
