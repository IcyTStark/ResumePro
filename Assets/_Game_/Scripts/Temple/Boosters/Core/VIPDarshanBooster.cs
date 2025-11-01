public class VIPDarshanBooster : BoosterBase
{
    private readonly VIPDarshanConfigSO vipConfig;
    private readonly IPunyaGenerator punyaGenerator;
    private readonly IDevoteePrayerManager prayerManager;
    private readonly IBoosterEffect[] effects;

    public VIPDarshanBooster(VIPDarshanConfigSO config, IPunyaGenerator punyaGenerator,
                            IDevoteePrayerManager prayerManager, IGameTimeProvider timeProvider)
        : base("VIP Darshan", config, timeProvider)
    {
        this.vipConfig = config;
        this.punyaGenerator = punyaGenerator;
        this.prayerManager = prayerManager;

        effects = new IBoosterEffect[]
        {
            new PunyaBoostEffect(vipConfig.PunyaMultiplier, punyaGenerator),
            new PrayerTimeReductionEffect(vipConfig.PrayerTimeReductionPercentage, prayerManager)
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