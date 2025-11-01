public class DevoteeSpawnEffect : IBoosterEffect
{
    private readonly float spawnRateMultiplier;
    private readonly IDevoteeSpawner devoteeSpawner;

    public DevoteeSpawnEffect(float spawnRateMultiplier, IDevoteeSpawner devoteeSpawner)
    {
        this.spawnRateMultiplier = spawnRateMultiplier;
        this.devoteeSpawner = devoteeSpawner;
    }

    public void ApplyEffect()
    {
        devoteeSpawner.SetSpawnRateMultiplier(spawnRateMultiplier);
    }

    public void RemoveEffect()
    {
        devoteeSpawner.ResetSpawnRateMultiplier();
    }
}
