
public class PunyaMultiplier : IPunyaGenerator
{
    public float punyaMultiplier = 1.0f;

    private float defaultMultiplier = 1.0f;

    public float GetMultiplier()
    {
        return punyaMultiplier;
    }

    public void ResetMultiplier()
    {
        punyaMultiplier = defaultMultiplier;
    }

    public void SetMultiplier(float multiplier)
    {
        punyaMultiplier = multiplier;
    }
}