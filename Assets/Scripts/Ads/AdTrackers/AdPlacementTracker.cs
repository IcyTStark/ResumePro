using UnityEngine;

namespace Nukebox.Games.Ads.Core.Tracking
{
    [System.Serializable]
    public class AdPlacementTracker
    {
        public string placementId;
        public bool lastKnownAvailability;
        public float checkInterval;
        public bool isTracking;
        public Coroutine trackingCoroutine;

        public AdPlacementTracker(string placementId, float checkInterval = 5f)
        {
            this.placementId = placementId;
            this.checkInterval = checkInterval;
            this.lastKnownAvailability = false;
            this.isTracking = false;
            this.trackingCoroutine = null;
        }
    }
}