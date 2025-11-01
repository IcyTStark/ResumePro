using System;
using System.Threading.Tasks;

namespace Nukebox.Games.IAPSystem.Interfaces
{
    public interface IIAPManager
    {
        event Action<string, bool> OnPurchaseCompleted;
        event Action OnPurchaseRestoredEvent;
        event Action<string, string> OnPurchaseFailed;

        void Initialize();
        void Purchase(string productId);
        void RestorePurchases();
        string GetLocalizedPrice(string productId);
    }
}
