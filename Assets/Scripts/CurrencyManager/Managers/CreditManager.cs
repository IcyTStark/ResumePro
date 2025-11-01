using System.Collections.Generic;
using Nukebox.Games.CurrencyManager.Interfaces;

namespace Nukebox.Games.CurrencyManager.Managers
{
    public class CreditManager<TId, TValue> : ICreditManager<TId, TValue> where TValue : INumeric<TValue>
    {
        #region Variables
        private readonly Dictionary<TId, ICreditableCollection<TId, TValue>> _creditCollections = new();
        #endregion

        #region Contructor
        public CreditManager()
        {

        }
        #endregion

        #region Methods
        public void AddCreditCollection(ICreditableCollection<TId, TValue> creditCollection)
        {
            if (!_creditCollections.ContainsKey(creditCollection.Id))
            {
                _creditCollections[creditCollection.Id] = creditCollection;
            }
        }

        // Get a CreditCollection by ID
        public ICreditableCollection<TId, TValue> GetCreditCollection(TId id)
        {
            return _creditCollections.ContainsKey(id) ? _creditCollections[id] : null;
        }

        // Add to a specific collection
        public void AddAmount(TId id, TValue amount)
        {
            var collection = GetCreditCollection(id);
            collection?.Add(amount);
        }

        // Spend from a specific collection
        public bool SpendAmount(TId id, TValue amount)
        {
            var collection = GetCreditCollection(id);
            return collection?.Spend(amount) ?? false;
        }
        #endregion
    }
}
