using System;
using Nukebox.Games.Ads.Core.Model;
using Nukebox.Games.Ads.Core.Model.ScriptableObjects;

namespace Nukebox.Games.Ads.Core.Interfaces
{
    public interface IAdProvider
    {
        void Initialize(Action<bool> onComplete = null);
        void LoadAd(AdPlacementDataSO placementData, Action<bool> onComplete = null);
        void ShowAd(AdPlacementDataSO placementData, Action<AdResult> onComplete = null);
        bool IsAdReady(AdPlacementDataSO placementData);
        void DestroyAd(AdPlacementDataSO placementData);

        void OnApplicationPause(bool isPaused);
    }
}
