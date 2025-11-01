using UnityEngine;

namespace Nukebox.Games.Feature.SaadhuRudraModule.Data
{
    [CreateAssetMenu(fileName = "SaadhuRudraConfig", menuName = "Game/Saadhu Rudra Config")]
    public class SaadhuRudraConfigSO : ScriptableObject
    {
        [SerializeField] private AartiConfigSO aartiConfig;
        public AartiConfigSO AartiConfigSO => aartiConfig;

        [SerializeField] private VIPDarshanConfigSO vipDarshanConfig;
        public VIPDarshanConfigSO VipDarshanConfigSO => vipDarshanConfig;

        [SerializeField] private BhajanConfigSO bhajanConfig;
        public BhajanConfigSO BhajanConfigSO => bhajanConfig;

        #region Variables
        [Header("Rudra's Aarti Configuration")]
        public MiracleConfig rudrasAartiConfig = new MiracleConfig
        {
            effectPercentage = 50f,
            miracleNameKey = "rudras_aarti",
            miracleDescKey = "rudras_aarti_desc"
        };

        [Header("Bhakt Aakarshan Configuration")]
        public MiracleConfig bhakAkarshanConfig = new MiracleConfig
        {
            effectPercentage = 50f,
            miracleNameKey = "bhakt_aakarshan",
            miracleDescKey = "bhakt_aakarshan_desc"
        };

        [Header("Seva Shakti Configuration")]
        public MiracleConfig sevaShaktiConfig = new MiracleConfig
        {
            effectPercentage = 50f,
            miracleNameKey = "seva_shakti",
            miracleDescKey = "seva_shakti_desc"
        };

        [Header("UI Configuration")]
        [SerializeField] private UIConfig uiConfig = new UIConfig();

        public UIConfig GetUIConfig() => uiConfig;
    }

    [System.Serializable]
    public class MiracleConfig
    {
        [Header("Effect Settings")]
        [Tooltip("Effect percentage (e.g., 50 = 50% increase)")]
        [Range(0f, 200f)]
        public float effectPercentage = 50f;

        [Header("UI Settings")]
        [Tooltip("Main icon displayed for this miracle")]
        public Sprite miracleIcon;

        [Tooltip("Multiplier icon (e.g., x2, x3 indicator)")]
        public Sprite multiplierIcon;

        [Tooltip("Localization key for miracle name")]
        public string miracleNameKey = "";

        [Tooltip("Localization key for miracle description")]
        public string miracleDescKey = "";

        [Header("Visual Effects")]
        [Tooltip("Particle effect prefab to play when miracle activates")]
        public GameObject activationVFX;

        [Tooltip("Screen edge glow color when miracle is active")]
        public Color edgeGlowColor = Color.white;
        #endregion

        #region Methods
        #endregion
    }
}
