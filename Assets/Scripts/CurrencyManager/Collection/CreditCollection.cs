using System;
using System.Collections.Generic;
using Nukebox.Games.CurrencyManager.Interfaces;
using Nukebox.Games.CurrencyManager.Utilities.Math;

namespace Nukebox.Games.CurrencyManager.Collection
{
    public class CreditCollection<TId, TValue> : ICreditableCollection<TId, TValue> where TValue : INumeric<TValue>
    {
        #region Variables
        private readonly Dictionary<TId, TValue> _credits = new();

        public TId Id { get; private set; }
        public TValue Amount { get; private set; }

        public event Action<TId, TValue> OnValueChangedEvent;
        #endregion

        #region Contructor
        public CreditCollection(TId id, TValue initialAmount)
        {
            Id = id;
            Amount = initialAmount;
            _credits[id] = initialAmount;
        }
        #endregion

        #region Methods
        public void Add(TValue amount)
        {
            Amount = NumericHelper.Add(Amount,amount);
            _credits[Id] = Amount;
            OnValueChangedEvent?.Invoke(Id, Amount);
        }

        public bool Spend(TValue amount)
        {
            if (NumericHelper.IsGreaterThanOrEqual(Amount, amount))
            {
                Amount = NumericHelper.Subtract(Amount, amount);
                _credits[Id] = Amount;
                OnValueChangedEvent?.Invoke(Id, Amount);
                return true;
            }
            return false;
        }

        public TValue GetAmount(TId id)
        {
            return _credits.ContainsKey(id) ? _credits[id] : default;
        }
        #endregion
    }
}
