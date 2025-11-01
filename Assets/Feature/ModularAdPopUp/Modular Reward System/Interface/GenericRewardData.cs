using UnityEngine;

[System.Serializable]
public class GenericRewardData
{
    [Header("Reward Configuration")]
    public RewardType rewardType;
    public string rewardName;

    public string iconPath;

    public int amount;
}