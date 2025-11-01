using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.ScriptableClasses.Config
{
    [CreateAssetMenu(fileName = "OfflinePopulationConfig", menuName = "ScriptableObjects/Parameters/OfflinePopulationConfig")]
    public class OfflinePopulationConfig : FirebaseAsset
    {
        #region Variables
        [Header("Offline Population Settings")]
        [SerializeField] private bool enableOfflinePopulation = true;
        public bool EnableOfflinePopulation => enableOfflinePopulation;

        [SerializeField] private float minimumOfflineTimeForPopulation = 300f; // 5 minutes
        public float MinimumOfflineTimeForPopulation => minimumOfflineTimeForPopulation;

        [SerializeField] private float maxOfflineTimeToConsider = 86400f; // 24 hours
        public float MaxOfflineTimeToConsider => maxOfflineTimeToConsider;

        [Header("Population Calculation")]
        [SerializeField] private int maxDevoteesToPopulate = 20;
        public int MaxDevoteesToPopulate => maxDevoteesToPopulate;

        [SerializeField] private float populationMultiplier = 0.8f; // Percentage of normal spawn rate
        public float PopulationMultiplier => populationMultiplier;

        [Header("Journey Stage Distribution")]
        [SerializeField]
        private JourneyStageWeight[] journeyStageWeights = new JourneyStageWeight[]
        {
        new JourneyStageWeight { stageName = "Just Starting", facilitiesCompleted = 0, weight = 25f },
        new JourneyStageWeight { stageName = "Early Journey", facilitiesCompleted = 1, weight = 20f },
        new JourneyStageWeight { stageName = "Mid Journey", facilitiesCompleted = 2, weight = 15f },
        new JourneyStageWeight { stageName = "At Temple", facilitiesCompleted = 3, weight = 15f },
        new JourneyStageWeight { stageName = "Post Temple", facilitiesCompleted = 4, weight = 10f },
        new JourneyStageWeight { stageName = "Late Journey", facilitiesCompleted = 5, weight = 10f },
        new JourneyStageWeight { stageName = "Almost Done", facilitiesCompleted = 6, weight = 5f }
        };
        public JourneyStageWeight[] JourneyStageWeights => journeyStageWeights;

        [Header("State Distribution")]
        [SerializeField]
        private StateDistribution stateDistribution = new StateDistribution
        {
            walkingPercentage = 60f,
            processingPercentage = 25f,
            waitingPercentage = 15f
        };
        public StateDistribution StateDistribution => stateDistribution;

        [Header("Facility Capacity Usage")]
        [SerializeField] private float facilityCapacityUsagePercentage = 70f; // How much of facility capacity to use
        public float FacilityCapacityUsagePercentage => facilityCapacityUsagePercentage;
        #endregion

        #region Methods
        #endregion
    }
}
