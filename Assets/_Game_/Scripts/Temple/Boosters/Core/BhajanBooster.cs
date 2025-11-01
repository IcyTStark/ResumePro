public class BhajanBooster : BoosterBase
{
    private readonly BhajanConfigSO bhajanConfig;
    private readonly IPunyaGenerator punyaGenerator;
    private readonly IDevoteeSpawner devoteeSpawner;
    private readonly IBoosterEffect[] effects;

    public BhajanBooster(BhajanConfigSO config, IPunyaGenerator punyaGenerator,
                       IDevoteeSpawner devoteeSpawner, IGameTimeProvider timeProvider)
        : base("Bhajan", config, timeProvider)
    {
        this.bhajanConfig = config;
        this.punyaGenerator = punyaGenerator;
        this.devoteeSpawner = devoteeSpawner;

        effects = new IBoosterEffect[]
        {
            new PunyaBoostEffect(bhajanConfig.PunyaMultiplier, punyaGenerator),
            new DevoteeSpawnEffect(1f - (bhajanConfig.DevoteeSpawnIntervalReductionPercentage / 100f), devoteeSpawner)
        };
    }

    protected override void ApplyBoosterEffects()
    {
        foreach (var effect in effects)
        {
            effect.ApplyEffect();
        }
    }

    protected override void RemoveBoosterEffects()
    {
        foreach (var effect in effects)
        {
            effect.RemoveEffect();
        }
    }
}
