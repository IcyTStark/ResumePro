using Nukebox.Games.Ads.Core.Model.ScriptableObjects;

namespace Nukebox.Games.Ads.Core.Model
{
    public class AdResult
    {
        #region Variables
        public bool Success { get; set; }
        public string Error { get; set; }
        public object RewardData { get; set; }
        public AdPlacementDataSO PlacementData { get; set; }
        #endregion

        #region Contructor
        public AdResult(bool success, AdPlacementDataSO placementData, string error = null, object rewardData = null)
        {
            Success = success;
            PlacementData = placementData;
            Error = error;
            RewardData = rewardData;
        }
        #endregion

        #region Methods
        #endregion
    }
}
