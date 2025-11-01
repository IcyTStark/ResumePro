using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.Addressable
{
    [CreateAssetMenu(fileName = "AddressableFirebaseConfig", menuName = "Firebase/AddressableFirebaseConfig", order = 1)]
    public class AddressableFirebaseConfig : FirebaseAsset
    {
        [SerializeField] private string bundleVersion;
        public string BundleVersion => bundleVersion;
    }
}
