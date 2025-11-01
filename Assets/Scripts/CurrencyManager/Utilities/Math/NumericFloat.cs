using Nukebox.Games.CurrencyManager.Interfaces;

namespace Nukebox.Games.CurrencyManager.Utilities.Math
{
    public readonly struct NumericFloat : INumeric<NumericFloat>
    {
        public float Value { get; }
        public NumericFloat(float value) => Value = value;

        public NumericFloat Add(NumericFloat other) => new NumericFloat(Value + other.Value);
        public NumericFloat Subtract(NumericFloat other) => new NumericFloat(Value - other.Value);
        public bool IsGreaterThanOrEqual(NumericFloat other) => Value >= other.Value;

        public static implicit operator float(NumericFloat n) => n.Value;
        public static implicit operator NumericFloat(float n) => new(n);
    }

}
