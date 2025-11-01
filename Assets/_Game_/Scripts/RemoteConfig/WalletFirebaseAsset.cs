using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.RemoteConfig
{
    [CreateAssetMenu(fileName = "WalletFirebaseAsset", menuName = "Firebase/WalletConfig")]
    public class WalletFirebaseAsset : FirebaseAsset
    {
        #region Variables
        [Header("Wallet Config")]
        [SerializeField] private long startingWallet = 1000;

        public long StartingWallet => startingWallet;
        #endregion

        #region Contructor
        public WalletFirebaseAsset()
        {

        }
        #endregion

        #region Methods
        #endregion
    }
}
