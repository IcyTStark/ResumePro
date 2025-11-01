using Nukebox.Games.CurrencyManager.Interfaces;

namespace Nukebox.Games.CurrencyManager.Utilities.Math
{
    public static class NumericHelper
    {
        #region Methods
        public static T Add<T>(T a, T b) where T : INumeric<T>
        {
            return a.Add(b);
        }

        public static T Subtract<T>(T a, T b) where T : INumeric<T> => a.Subtract(b);
        public static bool IsGreaterThanOrEqual<T>(T a, T b) where T : INumeric<T> => a.IsGreaterThanOrEqual(b);
        #endregion
    }
}
