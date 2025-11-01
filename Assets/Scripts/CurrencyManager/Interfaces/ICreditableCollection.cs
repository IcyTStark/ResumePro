using System;

namespace Nukebox.Games.CurrencyManager.Interfaces
{
    public interface ICreditableCollection<TId, TValue> : IIdentifiable<TId>
    {
        TValue Amount { get; }
        void Add(TValue amount);
        bool Spend(TValue amount);
        event Action<TId, TValue> OnValueChangedEvent;
    }
}
