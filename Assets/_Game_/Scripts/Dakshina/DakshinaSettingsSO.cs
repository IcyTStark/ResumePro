using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.Dakshina
{
    [CreateAssetMenu(fileName = "DakshinaSettingsSO", menuName = "Nukebox/Dakshina/Dakshina Settings")]
    public class DakshinaSettingsSO : FirebaseAsset
    {
        [Header("Feature Controls")]
        [Tooltip("If true, disables the Dakshina popup entirely.")]
        public bool killSwitch = false;

        [Header("Unlock Divinity Condition")]
        [Tooltip("Minimum Divinity Level required to unlock Divinity feature.")]
        public int requiredDivinityLevel = 1;

        /// <summary>
        /// Returns true if the feature is available for given player divinity level.
        /// </summary>
        public bool IsFeatureUnlocked(int playerDivinityLevel)
        {
            if (killSwitch)
                return false;

            return playerDivinityLevel >= requiredDivinityLevel;
        }
    }
}
