namespace Nukebox.Games.CurrencyManager.Interfaces
{
    public interface ICreditManager<TId, TValue> where TValue: INumeric<TValue>
    {
        void AddCreditCollection(ICreditableCollection<TId, TValue> creditCollection);
        ICreditableCollection<TId, TValue> GetCreditCollection(TId id);
        void AddAmount(TId id, TValue amount);
        bool SpendAmount(TId id, TValue amount);
    }

}
