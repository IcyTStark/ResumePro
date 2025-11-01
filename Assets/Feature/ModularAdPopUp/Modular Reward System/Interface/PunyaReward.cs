using System;
using Nukebox.Games;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;
using Nukebox.Games.Feature.PendingRewardsSystem;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

public class PunyaReward : IReward
{
    private readonly GenericRewardData _data;

    public PunyaReward(GenericRewardData genericRewardData)
    {
        _data = genericRewardData ?? throw new ArgumentNullException(nameof(genericRewardData));

        var pendingRewardsManager = ServiceLocator.GetService<PendingRewardsManager>();
        pendingRewardsManager.AddPendingReward(_data.amount);
    }

    public void ApplyReward()
    {
        var signalManager = ServiceLocator.GetService<ISignalManager>();

        signalManager.SendSignal(new ShowTrailEvent
        {
            callback = () =>
            {
                EconomyManager.Instance.AddCurrency(CurrencyType.punya, _data.amount);

                var pendingRewardsManager = ServiceLocator.GetService<PendingRewardsManager>();
                pendingRewardsManager.ClearPendingRewards();
            }
        });
    }
}
