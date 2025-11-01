using System;

namespace Nukebox.Games.Ads.Core.Tracking
{
    [System.Serializable]
    public class AdAvailabilityChangedSignal
    {
        public string placementId;
        public bool isAvailable;
        public DateTime timestamp;

        public AdAvailabilityChangedSignal(string placementId, bool isAvailable)
        {
            this.placementId = placementId;
            this.isAvailable = isAvailable;
            this.timestamp = DateTime.Now;
        }
    }
}