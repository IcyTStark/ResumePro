namespace Nukebox.Games.CurrencyManager.Interfaces
{
    public interface INumeric<T>
    {
        T Add(T other);
        T Subtract(T other);
        bool IsGreaterThanOrEqual(T other);
    }
}
