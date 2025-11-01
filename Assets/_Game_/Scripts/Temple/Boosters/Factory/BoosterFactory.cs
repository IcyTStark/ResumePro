using System;

public class BoosterFactory
{
    private readonly IPunyaGenerator punyaGenerator;
    private readonly IDevoteePrayerManager prayerManager;
    private readonly IDevoteeSpawner devoteeSpawner;
    private readonly IGameTimeProvider timeProvider;

    public BoosterFactory(IPunyaGenerator punyaGenerator, IDevoteePrayerManager prayerManager,
                         IDevoteeSpawner devoteeSpawner, IGameTimeProvider timeProvider)
    {
        this.punyaGenerator = punyaGenerator;
        this.prayerManager = prayerManager;
        this.devoteeSpawner = devoteeSpawner;
        this.timeProvider = timeProvider;
    }

    public IBooster CreateAartiBooster(AartiConfigSO config)
    {
        return new AartiBooster(config, punyaGenerator, timeProvider);
    }

    public IBooster CreateVIPDarshanBooster(VIPDarshanConfigSO config)
    {
        return new VIPDarshanBooster(config, punyaGenerator, prayerManager, timeProvider);
    }

    public IBooster CreateBhajanBooster(BhajanConfigSO config)
    {
        return new BhajanBooster(config, punyaGenerator, devoteeSpawner, timeProvider);
    }
}