using System;

namespace Nukebox.Games.Facility.GaneshaTemple.Offerings
{
    public interface IAdService
    {
        void ShowRewardedAd(string placement, Action<bool> onComplete);
        bool IsRewardedAdAvailable(string placement); // Add this method
    }
}
