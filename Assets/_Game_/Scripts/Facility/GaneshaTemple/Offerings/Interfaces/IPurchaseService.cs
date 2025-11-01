using System;

namespace Nukebox.Games.Facility.GaneshaTemple.Offerings
{
    public interface IPurchaseService
    {
        void PurchaseOffering(string skuId, Action<bool, string> onComplete);
    }
}
