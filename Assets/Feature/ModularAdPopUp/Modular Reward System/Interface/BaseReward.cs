using UnityEngine;

public abstract class BaseReward : IReward
{
    protected GenericRewardData rewardData;

    public BaseReward(GenericRewardData data)
    {
        rewardData = data;
    }

    public string RewardName => rewardData.rewardName;
    public Sprite RewardIcon => GetIconByPath();
    public int Amount => rewardData.amount;

    public abstract void ApplyReward();

    public Sprite GetIconByPath()
    {
        return Resources.Load<Sprite>(rewardData.iconPath);
    }
}