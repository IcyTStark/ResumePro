using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.RemoteConfig
{
    [CreateAssetMenu(fileName = "DevoteeConfig", menuName = "Firebase/DevoteeConfig", order = 1)]
    public class DevoteeConfig : FirebaseAsset
    {
        #region Variables
        [Header("Devotee Properties")]
        [SerializeField] private FloatRange spawnRate;
        [SerializeField] private FloatRange moveSpeed;
        [SerializeField] private int punyaReward;
        [SerializeField] private float prayTime;

        public FloatRange SpawnRate => spawnRate;
        public FloatRange MoveSpeed => moveSpeed;
        public int PunyaReward => punyaReward;
        public float PrayTime => prayTime;
        #endregion

        #region Methods
        #endregion
    }
}
