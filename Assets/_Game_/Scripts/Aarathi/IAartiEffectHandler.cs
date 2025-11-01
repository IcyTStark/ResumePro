namespace Nukebox.Games.Aarathi
{
    public interface IAartiEffectHandler
    {
        public void OnBoosterActivated(OnBoosterActivatedSignal signal);

        public void OnBoosterDeactivated(OnBoosterDeactivatedSignal signal);

        public void OnBoosterResumed(OnBoosterResumedSignal signal);

        public void StartEffect();

        public void EndEffect();
    }
}
