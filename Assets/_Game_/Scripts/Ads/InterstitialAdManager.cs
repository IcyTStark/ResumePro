using System;
using System.Collections;
using Nukebox.Games.Aarathi;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.Ads.Core.Model.ScriptableObjects;
using Nukebox.Games.Ads.Providers;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.ComeBackAarthi;
using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.IAP;
using Nukebox.Games.SevaId;
using UnityEngine;
using UnityEngine.SceneManagement;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Ads
{
    public class InterstitialAdManager : Singleton<InterstitialAdManager>
    {
        #region Variables
        [Header("Configuration")]
        [SerializeField] private InterstitialAdConfig adConfig;

        [SerializeField] private AdPlacementDataSO adPlacementDataSO;

        private float totalPlaytimeSeconds = 0f;
        private float currentSessionPlaytimeSeconds = 0f;
        private bool isUnlocked = false;
        public bool hasShownFirstInterstitial = false;
        private ISignalManager signalManager;

        private bool IsDivinityRequirementMet => SaveSystemHelper.GameData.Data.divinityLevel >= adConfig.DivinityLevelRequired;
        private bool IsPayer => /*UnityIAPAdapter.hasReceipt &&*/ SaveSystemHelper.GameData.Data.totalPurchaseDone >= 1;
        private bool hasPlayedRewardedAdRecently = false;
        private bool isPlaytimeTrackerRunning = false;

        private float rewardedAdCooldownTime = 30f; // 30 seconds cooldown
        private float lastRewardedAdTime = -1f;
        #endregion

        #region Methods
        private void Start()
        {
            signalManager = ServiceLocator.GetService<ISignalManager>();

            signalManager?.AddListener<ResetInterstitialAdsTimer>(ResetTime);
            signalManager?.AddListener<OnPurchaseSuccessful>(OnPurchaseComplete);

            LoadPlaytime();
            StartCoroutine(PlaytimeTracker());
        }

        private void OnDestroy()
        {
            signalManager?.RemoveListener<ResetInterstitialAdsTimer>(ResetTime);
            signalManager?.RemoveListener<OnPurchaseSuccessful>(OnPurchaseComplete);
        }


        private void OnPurchaseComplete(OnPurchaseSuccessful purchaseData)
        {
            Debug.Log("[InterstitialAdManager] Purchase completed - stopping interstitial ads");
            // Force stop the playtime tracker since user is now a payer
            isPlaytimeTrackerRunning = false;

           
        }

        private void ResetTime(ResetInterstitialAdsTimer timer)
        {
            hasPlayedRewardedAdRecently = true;
            currentSessionPlaytimeSeconds = 0f;
            Debug.Log("[InterstitialAdManager] Interstitial timer reset.");
        }

        private IEnumerator PlaytimeTracker()
        {
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "GameScene");
            isPlaytimeTrackerRunning = true;
            while (isPlaytimeTrackerRunning)
            {
                yield return null;

                if (IsPayer)
                {
                    Debug.Log("[InterstitialAdManager] User is now a payer - stopping interstitial ads");
                    isPlaytimeTrackerRunning = false;
                    break;
                }

                totalPlaytimeSeconds += Time.deltaTime;
                currentSessionPlaytimeSeconds += Time.deltaTime;

                CheckUnlockCondition();

                if (isUnlocked && currentSessionPlaytimeSeconds >= adConfig.AdFrequency)
                {
                    ShowInterstitialPopUp();
                    currentSessionPlaytimeSeconds = 0f;
                }
            }
            Debug.Log("[InterstitialAdManager] Playtime tracker stopped");
        }

        private void CheckUnlockCondition()
        {
            if (!isUnlocked)
            {
                if (IsDivinityRequirementMet && totalPlaytimeSeconds >= adConfig.MinPlaytimeRequired && SceneManager.GetActiveScene().name == "GameScene")
                {
                    isUnlocked = true;
                    Debug.Log("Interstitial Ads Unlocked!");
                }
            }
        }

        private void ShowInterstitialPopUp()
        {
            Debug.Log("Showing Interstitial Ad...");

            // Double-check payer status before showing ad
            if (IsPayer)
            {
                Debug.Log("[InterstitialAdManager] User is a payer - skipping interstitial ad");
                isPlaytimeTrackerRunning = false;
                return;
            }

            Debug.Log("Showing Interstitial Ad...");

            if (!AdsManager.Instance.IsAdReady("interstitial"))
                return;

            signalManager.SendSignal(new AdCountdownLaunchSignal
            {
                callback = OpenInterstitialAd
            });
        }

        private void OpenInterstitialAd()
        {
            // Final check before actually showing the ad
            if (IsPayer)
            {
                Debug.Log("[InterstitialAdManager] User is a payer - aborting interstitial ad");
                return;
            }

            if (GenericAartiScreenController.DoingAarti)
                return;

            if (ComeBackAarthiScreen.Instance != null && ComeBackAarthiScreen.Instance.IsComeBackAarthiPlaying)
                return;

            var sevaId = FindFirstObjectByType<SevaIdManager>();
            if (sevaId != null && sevaId.IsLoginActive)
            {
                Debug.Log("[InterstitialAdManager] SevaId login active - skipping interstitial ad");
                return;
            }

            //if (hasPlayedRewardedAdRecently)
            //{
            //    Debug.Log("[InterstitialAdManager] Rewarded ad was played recently. Resetting interstitial timer.");
            //    currentSessionPlaytimeSeconds = 0f;
            //    hasPlayedRewardedAdRecently = false;
            //    return;
            //}

            AdsManager.Instance.ShowAd(adPlacementDataSO.placementId, OnShownInterstitialAd);
        }

        private void OnShownInterstitialAd(bool status, object data)
        {
            if (!status)
                return;

            Debug.LogError("[ModularAdPopUp] Interstitial shown");

            signalManager.SendSignal(new OnInterstitialAdsShownSignal()); //Throw signal 

            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.AdWatch, AnalyticsProviders.Firebase,
                new AnalyticsParameter(AnalyticsParameterNames.Placement, AdsPlacement.Interstitial));

            if (!hasShownFirstInterstitial)
            {
                hasShownFirstInterstitial = true;
                StartCoroutine(ShowRemoveAdsPopupAfterDelay());
            }
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause)
                SavePlaytime();
        }

        protected override void OnApplicationQuit()
        {
            base.OnApplicationQuit();
            SavePlaytime();
        }

        private void SavePlaytime()
        {
            PlayerPrefs.SetFloat("TotalPlaytimeSeconds", totalPlaytimeSeconds);
            PlayerPrefs.Save();
        }

        private void LoadPlaytime()
        {
            totalPlaytimeSeconds = PlayerPrefs.GetFloat("TotalPlaytimeSeconds", 0f);
        }

        private IEnumerator ShowRemoveAdsPopupAfterDelay()
        {
            yield return YieldInstructionPool.WaitForSecondsPooled(adConfig.RemoveAdsPopupDelay);
            // Check if user is still not a payer before showing the popup
            if (!IsPayer)
            {
                var signalManager = ServiceLocator.GetService<ISignalManager>();
                signalManager?.SendSignal<ShowRemoveAdsIAP>();
            }
            else
            {
                Debug.Log("[InterstitialAdManager] User is now a payer - skipping remove ads popup");
            }
        }

        // Public method to check current payer status
        public bool IsUserPayer()
        {
            return IsPayer;
        }

        // Public method to force stop interstitial ads (useful for testing or manual triggers)
        public void StopInterstitialAds()
        {
            isPlaytimeTrackerRunning = false;
            Debug.Log("[InterstitialAdManager] Interstitial ads manually stopped");
        }
        #endregion
    }
}
