using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[CreateAssetMenu(fileName = "AdsRewards", menuName = "ScriptableObjects/Parameters/AdsRewards")]
public class AdPopUpConfig : FirebaseAsset
{
    [Header("Timer Config: ")]
    [SerializeField] private int countDownTimer = 7;
    public int CountDownTimer => countDownTimer;

    [Header("Interstitial Rewards: ")]
    [SerializeField] private GenericRewardData interstitialRewardData;
    public GenericRewardData InterstitialRewardData => interstitialRewardData;

    [Header("Rewarded Rewards: ")]
    [SerializeField] private List<GenericRewardData> rewardedRewardsData;
    public IReadOnlyList<GenericRewardData> RewardedRewardDatas => rewardedRewardsData;
}