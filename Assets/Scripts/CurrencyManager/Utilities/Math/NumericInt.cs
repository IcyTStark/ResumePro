using Nukebox.Games.CurrencyManager.Interfaces;

namespace Nukebox.Games.CurrencyManager.Utilities.Math
{
    public readonly struct NumericInt : INumeric<NumericInt>
    {
        public int Value { get; }
        public NumericInt(int value) => Value = value;

        public NumericInt Add(NumericInt other) => new NumericInt(Value + other.Value);
        public NumericInt Subtract(NumericInt other) => new NumericInt(Value - other.Value);
        public bool IsGreaterThanOrEqual(NumericInt other) => Value >= other.Value;

        public static implicit operator int(NumericInt n) => n.Value;
        public static implicit operator NumericInt(int n) => new NumericInt(n);
    }

}
