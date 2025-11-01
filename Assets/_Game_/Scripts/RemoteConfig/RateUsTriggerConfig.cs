using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.RemoteConfig
{
    [CreateAssetMenu(fileName = "RateUsTriggerConfig", menuName = "Firebase/RateUsTriggerFirebaseAsset", order = 1)]
    public class RateUsTriggerConfig : FirebaseAsset
    {
        [SerializeField] private bool isEnabled;
        [SerializeField] private List<int> triggerDivinityValues = new();

        public bool IsEnabled => isEnabled;
        public List<int> TriggerDivinityValue => triggerDivinityValues;
    }
}
