using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Utils.ServiceLocator;
using Utils.Signals;

using UnityEngine.UI;
using Nukebox.Games.Ads;
using System;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.IAP;
using Nukebox.Games.GameSaveSystem.Data;

namespace Nukebox.Games.Ads
{
    public class ModularAdPopUpView : MonoBehaviour
    {
        [Header("Pop References: ")]
        [SerializeField] private GameObject adPopUp;

        [Header("Button References: ")]
        [SerializeField] private Button removeAdsButton;
        [SerializeField] private Button rewardedAdsButton;
        [SerializeField] private Button rewardedAdsDisabledButton;

        private ISignalManager signalManager;

        [SerializeField] private AdCountdown adCountdown;

        [SerializeField] private AdPopUpConfig adPopUpConfig;

        [Header("Interstitial Rewards: ")]
        [SerializeField] private RewardInitializer interstitialRewards;

        [Header("Rewarded Rewards: ")]
        [SerializeField] private List<RewardInitializer> rewardedRewards;

        private void Awake()
        {
            signalManager = ServiceLocator.GetService<ISignalManager>();

            if(!AdsManager.Instance.IsAdReady(AdsPlacement.HomeScreen))
                AdsManager.Instance.LoadAd(AdsPlacement.HomeScreen);
        }

        private void Start()
        {
            InitializeRewardedRewards();

            CheckAndResumeActiveRewards();
        }

        private void CheckAndResumeActiveRewards()
        {
            // Very similar to your existing reward checking pattern
            for (int i = 0; i < rewardedRewards.Count; i++)
            {
                var rewardInitializer = rewardedRewards[i];
                var currentReward = rewardInitializer.CurrentReward;

                // Check if this reward is a DoubleRewardMultiplier
                if (currentReward is DoubleRewardMultiplier doubleReward)
                {
                    if (IsDoubleMultiplierActive())
                    {
                        doubleReward.ResumeTimerIfActive();

                        break;
                    }
                }
            }
        }

        private bool IsDoubleMultiplierActive()
        {
            var saveData = SaveSystemHelper.DoubleMultiplier.Data;

            if (string.IsNullOrEmpty(saveData.endDoublePunyaTime))
                return false;

            if (DateTime.TryParse(saveData.endDoublePunyaTime, out var endTime))
            {
                return DateTime.UtcNow < endTime;
            }

            return false;
        }

        #region Listeners
        private void OnEnable()
        {
            signalManager.AddListener<AdCountdownLaunchSignal>(ShowPopUp);

            signalManager.AddListener<OnNoAdsPopUpClosedSignal>(OnReturningFromNoAdsPopUp);

            signalManager.AddListener<OnInterstitialAdsShownSignal>(HandleInterstitialShown);

            AddButtonListeners();
        }

        private void AddButtonListeners()
        {
            removeAdsButton.onClick.AddListener(TriggerNoAdsScreen);
            rewardedAdsButton.onClick.AddListener(TriggerRewardedAds);
        }

        private void OnDisable()
        {
            signalManager.RemoveListener<AdCountdownLaunchSignal>(ShowPopUp);

            signalManager.RemoveListener<OnNoAdsPopUpClosedSignal>(OnReturningFromNoAdsPopUp);

            signalManager.RemoveListener<OnInterstitialAdsShownSignal>(HandleInterstitialShown);

            RemoveButtonListeners();
        }

        private void RemoveButtonListeners()
        {
            removeAdsButton.onClick.RemoveListener(TriggerNoAdsScreen);
            rewardedAdsButton.onClick.RemoveListener(TriggerRewardedAds);
        }
        #endregion

        private void TriggerRewardedAds()
        {
            Debug.LogError("[ModularAdPopUp] Triggering Rewarded Ads");

            if (!rewardedAdsButton.gameObject.activeInHierarchy)
                return;

            AdsManager.Instance.ShowAd(AdsPlacement.HomeScreen, (success, result) =>
            {
                if (success)
                {
                    Debug.LogError("[ModularAdPopUp] Reward ads completed");

                    AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.AdWatch, AnalyticsProviders.Firebase, new AnalyticsParameter(AnalyticsParameterNames.Placement, AdsPlacement.HomeScreen));

                    List<IReward> rewardList = new();
#if UNITY_IOS
                    int count = adPopUpConfig.RewardedRewardDatas.Count;
#else
                    int count = rewardedRewards.Count;
#endif
                    for (int i = 0; i < count; i++)
                    {
                        Debug.LogError($"[ModularAdPopUp] i: {i}, Active: {rewardedRewards[i].gameObject.activeInHierarchy}");
#if UNITY_IOS
                        Debug.LogError($"[ModularAdPopUp] iOS Rewards");
#else
                        if (!rewardedRewards[i].gameObject.activeInHierarchy)
                            continue;
#endif
                        Debug.Log($"[ModularAdPopUp] Adding reward: {rewardedRewards[i].CurrentReward}");
                        rewardList.Add(rewardedRewards[i].CurrentReward);
                    }

                    ClosePopUp();

                    ApplyRewards(rewardList);
                }
            });
        }

        private void HandleInterstitialShown(OnInterstitialAdsShownSignal _)
        {
            ApplyRewards(new List<IReward> { interstitialRewards.CurrentReward });
        }

        private void TriggerNoAdsScreen()
        {
            Debug.LogError("[ModularAdPopUp] Show No Ads Screen");

            ShowRemoveAdsIAP showRemoveAdsIAP = new()
            {
                isFromInterstitalPopUpView = true
            };

            signalManager?.SendSignal(showRemoveAdsIAP);

            adCountdown.PauseCountdown();
        }

        private void OnReturningFromNoAdsPopUp(OnNoAdsPopUpClosedSignal signal)
        {
            if(!signal.isNoAdsPurchased)
            {
                adCountdown.ResumeCountdown();
            }
            else
            {
                ClosePopUp();
            }
        }

        private void ShowPopUp(AdCountdownLaunchSignal signal)
        {
            if (adPopUp.gameObject.activeInHierarchy)
                return;

            HandleRewardedAdButtons();

            DisplayInterstitialRewards();

            DisplayRewardedRewards();

            adPopUp.SetActive(true);

            adCountdown.StartCountdown(adPopUpConfig.CountDownTimer, signal.callback);
        }

        private void DisplayInterstitialRewards()
        {
            interstitialRewards.InitializeRewardTemplate(adPopUpConfig.InterstitialRewardData);
        }

        private void DisplayRewardedRewards()
        {
            ShowRequiredRewardedCount();

            InitializeRewardedRewards();
        }

        private void ShowRequiredRewardedCount()
        {
            for (int i = 0; i < adPopUpConfig.RewardedRewardDatas.Count; i++)
            {
                rewardedRewards[i].gameObject.SetActive(true);
            }
        }

        private void InitializeRewardedRewards()
        {
            for (int i = 0; i < adPopUpConfig.RewardedRewardDatas.Count; i++)
            {
                rewardedRewards[i].InitializeRewardTemplate(adPopUpConfig.RewardedRewardDatas[i]);
            }
        }

        public void ApplyRewards(List<IReward> rewards)
        {
            foreach (var reward in rewards)
            {
                reward.ApplyReward();
            }
        }

        private void HandleRewardedAdButtons()
        {
            bool isRewardedAdAvailable = AdsManager.Instance.IsAdReady(AdsPlacement.HomeScreen);

            rewardedAdsButton.gameObject.SetActive(isRewardedAdAvailable);

            rewardedAdsDisabledButton.gameObject.SetActive(!isRewardedAdAvailable);
        }

        private void ClosePopUp()
        {
            adPopUp.SetActive(false);

            Reset();
        }

        private void Reset()
        {
            for (int i = 0; i < rewardedRewards.Count; i++)
            {
                rewardedRewards[i].gameObject.SetActive(false);
            }
        }
    }
}

public class OnNoAdsPopUpClosedSignal
{
    public bool isNoAdsPurchased;
}

public class OnInterstitialAdsShownSignal
{

}