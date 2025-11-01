using Nukebox.Games.Ads.Core.Enum;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nukebox.Games.Ads.Core.Model.ScriptableObjects
{
    [CreateAssetMenu(fileName = "New Ad Placement", menuName = "Ads/Ad Placement Data")]
    public class AdPlacementDataSO : ScriptableObject
    {
        #region Variables
        [Header("Placement Settings")]
        [Tooltip("Internal identifier for this ad placement")]
        public string placementId;

        [Tooltip("The type of ad this placement will show")]
        public AdType adType;

        [Header("Provider Settings")]
        [Tooltip("Provider-specific ad unit IDs")]
        public List<ProviderAdUnitMapping> providerAdUnitMappings = new List<ProviderAdUnitMapping>();

        [Header("Behavior")]
        [Tooltip("Automatically load this ad when AdsManager initializes")]
        public bool autoLoad = true;

        [Tooltip("Automatically reload this ad after it's shown")]
        public bool autoReload = true;

        [Header("Rewarded Ad Settings")]
        [Tooltip("Only applies to Rewarded ads")]
        public RewardData rewardData;
        #endregion

        #region Methods
        [Serializable]
        public class ProviderAdUnitMapping
        {
            public AdProvider provider;
            public string adUnitId;
        }

        [Serializable]
        public class RewardData
        {
            public string rewardType;
            public int rewardAmount;
        }

        public string GetAdUnitId(AdProvider provider)
        {
            foreach (var mapping in providerAdUnitMappings)
            {
                if (mapping.provider == provider)
                {
                    return mapping.adUnitId;
                }
            }

            Debug.LogWarning($"No ad unit ID found for provider {provider} in placement {placementId}");
            return string.Empty;
        }
        #endregion
    }
}
