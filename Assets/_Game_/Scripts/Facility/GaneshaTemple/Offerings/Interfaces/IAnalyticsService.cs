using System.Collections.Generic;

namespace Nukebox.Games.Facility.GaneshaTemple.Offerings
{
    public interface IAnalyticsService
    {
        void LogOfferingConsumed(string offeringId, string method, Dictionary<string, object> parameters = null);
        void LogAdWatched(string placement, Dictionary<string, object> parameters = null);
        void LogPurchaseFailed(string productId, string reason);
    }
}
