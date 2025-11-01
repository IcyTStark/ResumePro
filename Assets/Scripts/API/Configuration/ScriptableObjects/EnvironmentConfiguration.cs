using Nukebox.Games.API.Core.Models.Enums;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.API.Configuration.ScriptableObjects
{
    [CreateAssetMenu(fileName = "EnvironmentConfig", menuName = "SevaId/Environment Configuration")]
    public class EnvironmentConfiguration : FirebaseAsset
    {
        #region Variables
        [Header("Environment Settings")]
        [SerializeField] private ApiEnvironment currentEnvironment = ApiEnvironment.SIT;

        [Header("Environment URLs")]
        [SerializeField] private string developmentUrl = "https://nbsaff-dev.reciproci.com";
        [SerializeField] private string sitUrl = "https://nbsaff-sit.reciproci.com";
        [SerializeField] private string uatUrl = "https://nbsaff-uat.reciproci.com";
        [SerializeField] private string productionUrl = "https://api.reciproci.com";

        [Header("Environment-Specific Settings")]
        [SerializeField] private bool enableDebugLogging = true;
        [SerializeField] private bool enableMockResponses = false;
        [SerializeField] private bool trueCallerKillSwitch = false;
        [SerializeField] private int timeoutMultiplier = 1;
        [SerializeField] private int maxRetryAttempts = 3;

        public ApiEnvironment CurrentEnvironment => currentEnvironment;
        public bool EnableDebugLogging => enableDebugLogging;
        public bool EnableMockResponses => enableMockResponses;
        public bool TrueCallerKillSwitch => trueCallerKillSwitch;
        #endregion

        #region Methods
        public string GetBaseUrl()
        {
            return currentEnvironment switch
            {
                ApiEnvironment.Development => developmentUrl,
                ApiEnvironment.SIT => sitUrl,
                ApiEnvironment.UAT => uatUrl,
                ApiEnvironment.Production => productionUrl,
                _ => sitUrl // Default to SIT
            };
        }

        public float GetRequestTimeout()
        {
            float baseTimeout = 30f;
            return baseTimeout * timeoutMultiplier;
        }

        public int GetMaxRetryAttempts()
        {
            return maxRetryAttempts;
        }
        #endregion
    }
}
