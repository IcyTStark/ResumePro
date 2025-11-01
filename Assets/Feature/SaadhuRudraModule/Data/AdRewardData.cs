using UnityEngine;

namespace Nukebox.Games.Feature.SaadhuRudraModule.Data
{
    [System.Serializable]
    public class AdRewardData
    {
        [Tooltip("Amount of reward (coins, percentage, etc.)")]
        public float Amount;

        [Tooltip("Duration of effect (for temporary boosts)")]
        public float Duration;

        [Tooltip("Additional data as key-value pairs")]
        public AdRewardParameter[] Parameters;
    }
}
