using System;
using Nukebox.Games.CurrencyManager.Interfaces;

namespace Nukebox.Games.CurrencyManager.Utilities.Math
{
    public struct MantissaExponent : INumeric<MantissaExponent>, IEquatable<MantissaExponent>
    {
        #region Variables
        public double Mantissa;
        public int Exponent;
        #endregion

        #region Contructor
        public MantissaExponent(double mantissa, int exponent)
        {
            if (mantissa == 0)
            {
                Mantissa = 0;
                Exponent = 0;
                return;
            }

            Normalize(ref mantissa, ref exponent);
            Mantissa = mantissa;
            Exponent = exponent;
        }
        #endregion

        #region Methods
        public static MantissaExponent FromDouble(double value)
        {
            if (value == 0) return new MantissaExponent(0, 0);
            int exponent = (int)System.Math.Floor(System.Math.Log10(System.Math.Abs(value)));
            double mantissa = value / System.Math.Pow(10, exponent);
            return new MantissaExponent(mantissa, exponent);
        }

        public double ToDouble() => Mantissa * System.Math.Pow(10, Exponent);

        public MantissaExponent Add(MantissaExponent other)
        {
            if (Mantissa == 0) return other;
            if (other.Mantissa == 0) return this;

            if (Exponent > other.Exponent + 15) return this;
            if (other.Exponent > Exponent + 15) return other;

            int maxExp = System.Math.Max(Exponent, other.Exponent);
            double thisAdjusted = Mantissa * System.Math.Pow(10, Exponent - maxExp);
            double otherAdjusted = other.Mantissa * System.Math.Pow(10, other.Exponent - maxExp);
            double resultMantissa = thisAdjusted + otherAdjusted;

            return new MantissaExponent(resultMantissa, maxExp);
        }

        public MantissaExponent Subtract(MantissaExponent other)
        {
            if (Mantissa == 0) return new MantissaExponent(-other.Mantissa, other.Exponent);
            if (other.Mantissa == 0) return this;

            int maxExp = System.Math.Max(Exponent, other.Exponent);
            double thisAdjusted = Mantissa * System.Math.Pow(10, Exponent - maxExp);
            double otherAdjusted = other.Mantissa * System.Math.Pow(10, other.Exponent - maxExp);
            double resultMantissa = thisAdjusted - otherAdjusted;

            return new MantissaExponent(resultMantissa, maxExp);
        }

        public bool IsGreaterThanOrEqual(MantissaExponent other)
        {
            if (Exponent > other.Exponent) return true;
            if (Exponent < other.Exponent) return false;
            return Mantissa >= other.Mantissa;
        }

        public override string ToString()
        {
            return $"{Mantissa:F2}e{Exponent}";
        }

        public bool Equals(MantissaExponent other)
        {
            return Mantissa == other.Mantissa && Exponent == other.Exponent;
        }

        public override bool Equals(object obj)
        {
            return obj is MantissaExponent other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Mantissa, Exponent);
        }

        private static void Normalize(ref double mantissa, ref int exponent)
        {
            while (System.Math.Abs(mantissa) >= 10)
            {
                mantissa /= 10;
                exponent++;
            }

            while (System.Math.Abs(mantissa) < 1 && mantissa != 0)
            {
                mantissa *= 10;
                exponent--;
            }
        }

        public MantissaExponent Multiply(float multiplier)
        {
            // Scale the mantissa by the multiplier
            double newMantissa = Mantissa * multiplier;

            // Normalize to adjust the exponent if needed
            int newExponent = Exponent;

            // If the mantissa exceeds 1 or drops below 1, adjust the exponent
            while (System.Math.Abs(newMantissa) >= 10)
            {
                newMantissa /= 10;
                newExponent++;
            }

            while (System.Math.Abs(newMantissa) < 1 && newMantissa != 0)
            {
                newMantissa *= 10;
                newExponent--;
            }

            // Return the new normalized MantissaExponent
            return new MantissaExponent(newMantissa, newExponent);
        }

        #endregion
    }
}
