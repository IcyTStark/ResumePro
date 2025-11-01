public class DevoteeSpawnMultiplier : IDevoteeSpawner
{
    public float devoteeSpawnRateMultiplier = 1.0f;

    private float defaultSpawnRateMultiplier = 1.0f;

    public float GetSpawnRateMultiplier()
    {
        return devoteeSpawnRateMultiplier;
    }

    public void ResetSpawnRateMultiplier()
    {
        devoteeSpawnRateMultiplier = defaultSpawnRateMultiplier;
    }

    public void SetSpawnRateMultiplier(float multiplier)
    {
        devoteeSpawnRateMultiplier = multiplier;
    }
}