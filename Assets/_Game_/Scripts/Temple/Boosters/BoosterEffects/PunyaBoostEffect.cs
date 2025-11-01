using System;

public class PunyaBoostEffect : IBoosterEffect
{
    private readonly float multiplier;
    private readonly IPunyaGenerator punyaGenerator;
    private static int _activeEffectCount = 0; 

    public PunyaBoostEffect(float multiplier, IPunyaGenerator punyaGenerator)
    {
        this.multiplier = multiplier;
        this.punyaGenerator = punyaGenerator;
    }

    public void ApplyEffect()
    {
        if (_activeEffectCount == 0)
        {
            punyaGenerator.SetMultiplier(multiplier);
        }
        _activeEffectCount++;
        //punyaGenerator.SetMultiplier(multiplier);
    }

    public void RemoveEffect()
    {
        _activeEffectCount--;

        if (_activeEffectCount <= 0)
        {
            _activeEffectCount = 0; // Safety check
            punyaGenerator.ResetMultiplier();
        }
        //punyaGenerator.ResetMultiplier();
    }
}
