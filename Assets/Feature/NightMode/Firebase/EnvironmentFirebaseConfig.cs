using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.Feature.NightMode
{
    [CreateAssetMenu(fileName = "EnvironmentFirebaseConfig", menuName = "Firebase/EnvironmentFirebaseAsset", order = 1)]
    public class EnvironmentFirebaseConfig : FirebaseAsset
    {
        [SerializeField] private bool isEnabled;
        [SerializeField] private string environmentPrefabKey;
        [SerializeField] private string facilitiesSOKey;

        public string EnvironmentPrefabKey => environmentPrefabKey;
        public string FacilitiesSOKey => facilitiesSOKey;

        public bool IsEnabled()
        {
            return isEnabled;
        }
    }
}
