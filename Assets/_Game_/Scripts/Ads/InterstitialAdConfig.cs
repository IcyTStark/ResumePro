using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.Ads
{
    [CreateAssetMenu(fileName = "InterstitialAdConfig", menuName = "Game/Ad Configuration", order = 1)]
    public class InterstitialAdConfig : FirebaseAsset
    {
        #region Variables
        [Header("Ad Display Configuration")]
        [Tooltip("Show ad every X seconds of gameplay")]
        [SerializeField] private float adFrequency = 60f; // 1 minute

        [Tooltip("Minimum total playtime (in seconds) before ads can show")]
        [SerializeField] private float minPlaytimeRequired = 300f; // 5 minutes

        [Tooltip("Minimum divinity level required before ads can show")]
        [SerializeField] private int divinityLevelRequired = 1;

        [Tooltip("Delay before showing Remove Ads popup after first ad (in seconds)")]
        [SerializeField] private float removeAdsPopupDelay = 1.0f;

        public float AdFrequency => adFrequency;
        public float MinPlaytimeRequired => minPlaytimeRequired;
        public int DivinityLevelRequired => divinityLevelRequired;
        public float RemoveAdsPopupDelay => removeAdsPopupDelay;
        #endregion
    }
}
