namespace Nukebox.Games.Facility.GaneshaTemple.Offerings
{
    public interface IGameDataService
    {
        int GetDivinityLevel();
        int GetDivinityPoints();
        void SpendDivinityPoints(int amount);
        void IncrementPurchaseCount();
        void SaveData();
    }
}
