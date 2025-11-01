using System;

namespace Nukebox.Games.IAPSystem.Interfaces
{
    public interface IBillingAdapter
    {
        void Initialize(Action<bool> callback);
        void Purchase(string productId, Action<bool, string> callback);
        void RestorePurchases(Action<bool> callback);
        string GetLocalizedPrice(string productId);
    }
}
