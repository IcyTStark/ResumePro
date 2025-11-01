// CurrencySaveData.cs
using Newtonsoft.Json;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using UnityEngine;

[System.Serializable]
public class CurrencySaveData
{
    [Header("Initialization")]
    [JsonProperty]
    public bool isInitialized = false;

    [Header("Punya Currency (MantissaExponent)")]
    [JsonProperty]
    public double punyaMantissa = 0.0;

    [JsonProperty]
    public int punyaExponent = 0;

    [Header("Offering Currency (Long)")]
    [JsonProperty]
    public long offering = 0;


    public MantissaExponent GetPunya()
    {
        return new MantissaExponent(punyaMantissa, punyaExponent);
    }

    public void SetPunya(MantissaExponent amount)
    {
        punyaMantissa = amount.Mantissa;
        punyaExponent = amount.Exponent;
    }

    public long GetOffering()
    {
        return offering;
    }

    public void SetOffering(long amount)
    {
        offering = amount;
    }

    // Helper method to convert long to MantissaExponent for system compatibility
    public MantissaExponent GetOfferingAsMantissaExponent()
    {
        return new MantissaExponent(offering, 0);
    }

    // Helper method to set offering from MantissaExponent
    public void SetOfferingFromMantissaExponent(MantissaExponent amount)
    {
        // Convert MantissaExponent back to long
        // This assumes the offering values won't exceed long.MaxValue
        offering = (long)amount.ToDouble();
    }
}