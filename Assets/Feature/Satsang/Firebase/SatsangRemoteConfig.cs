using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.Feature.Satsang.Firebase
{
    [CreateAssetMenu(fileName = "SatsangConfig", menuName = "ScriptableObjects/Parameters/SatsangConfig")]
    public class SatsangRemoteConfig : FirebaseAsset
    {
        [SerializeField] private bool isEnabled;
        [SerializeField] private string songsCatalogURL;

        public bool IsEnabled => isEnabled;
        public string SongsCatalogURL => songsCatalogURL;
    }
}
