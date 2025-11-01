using UnityEngine;

namespace Nukebox.Games.Feature.Satsang.Firebase
{
    public class SatsangDataController: Singleton<SatsangDataController>
    {
        [SerializeField] private SatsangRemoteConfig satsangRemoteConfig;

        public bool IsEnabled => satsangRemoteConfig.IsEnabled;
        public string SongsCatalogURL => satsangRemoteConfig.SongsCatalogURL;
    }
}
