using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.IAP
{
    [CreateAssetMenu(fileName = "IAPFeatureCatalog", menuName = "IAP/Feature Catalog", order = 2)]
    public class IAPFeatureCatalogSO : FirebaseAsset
    {
        #region Variables
        public IAPFeatureSO[] features;
        #endregion

        #region Methods
        #endregion
    }
}
