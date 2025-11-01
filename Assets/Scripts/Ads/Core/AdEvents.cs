using Nukebox.Games.Ads.Core.Model.ScriptableObjects;
using System;
using UnityEngine.Events;

namespace Nukebox.Games.Ads.Core
{
    [Serializable]
    public class AdEvents
    {
        #region Variables
        // Basic events
        public UnityEvent<AdPlacementDataSO> OnAdLoaded = new UnityEvent<AdPlacementDataSO>();
        public UnityEvent<AdPlacementDataSO, string> OnAdFailedToLoad = new UnityEvent<AdPlacementDataSO, string>();
        public UnityEvent<AdPlacementDataSO> OnAdShown = new UnityEvent<AdPlacementDataSO>();
        public UnityEvent<AdPlacementDataSO, string> OnAdFailedToShow = new UnityEvent<AdPlacementDataSO, string>();
        public UnityEvent<AdPlacementDataSO> OnAdClosed = new UnityEvent<AdPlacementDataSO>();
        public UnityEvent<AdPlacementDataSO> OnAdClicked = new UnityEvent<AdPlacementDataSO>();

        // Rewarded ad specific events
        public UnityEvent<AdPlacementDataSO, object> OnAdRewarded = new UnityEvent<AdPlacementDataSO, object>();
        public UnityEvent<AdPlacementDataSO> OnAdCompleted = new UnityEvent<AdPlacementDataSO>();
        #endregion
   }
}
