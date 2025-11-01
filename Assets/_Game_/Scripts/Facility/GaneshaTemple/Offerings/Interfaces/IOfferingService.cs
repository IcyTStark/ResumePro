using System.Collections.Generic;

namespace Nukebox.Games.Facility.GaneshaTemple.Offerings
{
    public interface IOfferingService
    {
        bool IsOfferingUnlocked(string offeringId, int currentDivinityLevel);
        OfferingData GetOfferingData(string offeringId);
        void ConsumeOffering(string offeringId);
        public void UpdateConfig(List<OfferingData> offeringConfigs);
    }
}
