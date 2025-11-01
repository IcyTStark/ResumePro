public class PrayerTimeReductionEffect : IBoosterEffect
{
    private readonly float timeReductionPercentage;
    private readonly IDevoteePrayerManager prayerManager;

    public PrayerTimeReductionEffect(float timeReductionPercentage, IDevoteePrayerManager prayerManager)
    {
        this.timeReductionPercentage = timeReductionPercentage;
        this.prayerManager = prayerManager;
    }

    public void ApplyEffect()
    {
        prayerManager.SetPrayerTimeMultiplier(1f - (timeReductionPercentage / 100f));
    }

    public void RemoveEffect()
    {
        prayerManager.ResetPrayerTimeMultiplier();
    }
}