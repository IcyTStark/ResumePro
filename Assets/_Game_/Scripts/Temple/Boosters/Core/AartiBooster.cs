public class AartiBooster : BoosterBase
{
    private readonly AartiConfigSO aartiConfig;
    private readonly IPunyaGenerator punyaGenerator;
    private readonly IBoosterEffect punyaBoostEffect;

    public AartiBooster(AartiConfigSO config, IPunyaGenerator punyaGenerator, IGameTimeProvider timeProvider)
        : base("Aarti", config, timeProvider)
    {
        this.aartiConfig = config;
        this.punyaGenerator = punyaGenerator;
        this.punyaBoostEffect = new PunyaBoostEffect(aartiConfig.PunyaMultiplier, punyaGenerator);
    }

    protected override void ApplyBoosterEffects()
    {
        punyaBoostEffect.ApplyEffect();
    }

    protected override void RemoveBoosterEffects()
    {
        punyaBoostEffect.RemoveEffect();
    }
}
