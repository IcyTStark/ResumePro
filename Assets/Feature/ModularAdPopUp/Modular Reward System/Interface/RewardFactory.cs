using System;

public static class RewardFactory
{
    public static IReward CreateReward(GenericRewardData rewardData)
    {
        return rewardData.rewardType switch
        {
            RewardType.Punya => new PunyaReward(rewardData),
            RewardType.DoubleMultiplier => new DoubleRewardMultiplier(rewardData),
            // Extend as needed
            _ => throw new ArgumentOutOfRangeException()
        };
    }
}