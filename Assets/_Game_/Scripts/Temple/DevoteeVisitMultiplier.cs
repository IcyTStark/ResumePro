public class DevoteeVisitMultiplier : IDevoteePrayerManager
{
    public float devoteeVisitTimeReductionMultiplier = 1.0f;

    private float defaultVisitTimeMultiplier = 1.0f;

    public float GetPrayerTimeMultiplier()
    {
        return devoteeVisitTimeReductionMultiplier;
    }

    public void ResetPrayerTimeMultiplier()
    {
        devoteeVisitTimeReductionMultiplier = defaultVisitTimeMultiplier;
    }

    public void SetPrayerTimeMultiplier(float multiplier)
    {
        devoteeVisitTimeReductionMultiplier = multiplier;
    }
}