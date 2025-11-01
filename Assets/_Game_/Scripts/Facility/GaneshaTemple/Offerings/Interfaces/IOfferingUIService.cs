namespace Nukebox.Games.Facility.GaneshaTemple.Offerings
{
    public interface IOfferingUIService
    {
        void UpdateOfferingDisplay(OfferingUIElement element, OfferingState state);
        void ShowMessage(string message);
        void PlaySuccessEffect();
        void PlayErrorEffect();
    }
}
