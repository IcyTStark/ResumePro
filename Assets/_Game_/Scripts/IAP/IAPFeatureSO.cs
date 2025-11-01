using UnityEngine;
using UnityEngine.Purchasing;

namespace Nukebox.Games.IAP
{
    [System.Serializable]
    public class IAPFeatureSO
    {
        #region Variables
        [System.Serializable]
        public class ProductEntry
        {
            [Header("Product IDs")]
            public string androidId;
            public string iosId;

            public ProductType productType = ProductType.Consumable;

            public string GetPlatformId()
            {
#if UNITY_IOS
            return iosId;
#else
                return androidId;
#endif
            }
        }

        [Header("Feature Name (e.g., No Ads, Ganesh)")]
        public string featureName;

        [Header("Products under this feature")]
        public ProductEntry[] products;
        #endregion

        #region Methods
        #endregion
    }
}
