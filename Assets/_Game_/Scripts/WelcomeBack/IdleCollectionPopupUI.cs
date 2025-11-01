using System;
using System.Collections;
using Nukebox.Games.Ads;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.CurrencyManager.Utilities;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;
using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games.Feature.PendingRewardsSystem;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore.Manager;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Mission.Manager;
using Nukebox.Games.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.WelcomeBack
{
    public class IdleCollectionPopupUI : MonoBehaviour, IAndroidBackButtonReceiver
    {
        private const string PopupName = "Offline";
        #region Variables
        [SerializeField] private TMP_Text rewardText;
        [SerializeField] private TMP_Text totalTimeText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private Button claimButton;
        [SerializeField] private Button watchAdButton;

        [SerializeField] private TextMeshProUGUI earnLocaText;

        [SerializeField] private int adMultiplier = 4;


        [SerializeField] private Button disabledAdWatchButton;
        [SerializeField] private GameObject toolTip;

        private long punyaEarned;
        private EconomyConfig offlineCollectionData;
        private Coroutine tooltipCoroutine;
        private TimeSpan totalTimeOff;

        private bool isRewardClaimed;
        private PendingRewardsManager pendingRewardsManager;
        #endregion

        #region Methods
        private void Awake()
        {
            BackButtonDispatcher.Instance.AddReceiver(this);

            pendingRewardsManager = ServiceLocator.GetService<PendingRewardsManager>();

            offlineCollectionData = FirebaseAssetManager.Instance.GetFirebaseAsset<EconomyConfig>();
            claimButton.onClick.AddListener(OnClaimClicked);
            watchAdButton.onClick.AddListener(OnWatchAdClicked);
            disabledAdWatchButton.onClick.AddListener(OnClickDisabledAdButton);
        }

        private void OnEnable()
        {
            isRewardClaimed = false;

            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.UIPopup, AnalyticsProviders.Firebase,
                new AnalyticsParameter(AnalyticsParameterNames.Popup, PopupName));
            LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += OnLanguageChange;

            UpdateUI();
            UpdateAdUI();
            var signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager.SendSignal<HideHandTap>(null);
        }

        private void OnDisable()
        {
            LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= OnLanguageChange;
        }

        private void OnLanguageChange()
        {
            var offlineDesciptionText = LocalizationManager.Instance.Service.Get("Offline_Saadhu1", descriptionText);
            offlineDesciptionText = SafeFormatter.TryFormat(offlineDesciptionText, $@"<font=""English"">{AFKTimeTracker.GetAFKDuration().ToTimerFormat(withoutColons: true)}</font>");
            descriptionText.text = offlineDesciptionText;

            // Update the earn text
            var earnText = LocalizationManager.Instance.Service.Get("Offline_ad", earnLocaText);
            earnText = SafeFormatter.TryFormat(earnText, adMultiplier);
            earnLocaText.text = $@"{earnText}";
        }

        private void OnDestroy()
        {
            if(BackButtonDispatcher.Instance)
                BackButtonDispatcher.Instance.RemoveReceiver(this);

            claimButton?.onClick.RemoveListener(OnClaimClicked);
            watchAdButton?.onClick.RemoveListener(OnWatchAdClicked);
            disabledAdWatchButton?.onClick.RemoveListener(OnClickDisabledAdButton);
        }

        private void UpdateAdUI(int attemptCount = 0)
        {
            bool isAdReady = AdsManager.Instance.IsAdReady(AdsPlacement.Offline4x);

            // Update UI based on ad readiness
            disabledAdWatchButton.gameObject.SetActive(!isAdReady);
            watchAdButton.gameObject.SetActive(isAdReady);
            // If ad is ready, we're done
            if (isAdReady)
                return;

            if (attemptCount < 15)
            {
                AdsManager.Instance.LoadAd(AdsPlacement.Offline4x);
                StartCoroutine(UpdateAdUIAfterDelay(attemptCount + 1));
            }
        }

        private IEnumerator UpdateAdUIAfterDelay(int nextAttemptCount)
        {
            yield return YieldInstructionPool.WaitForSecondsPooled(1f);
            UpdateAdUI(nextAttemptCount);
        }

        private void UpdateUI()
        {
            punyaEarned = offlineCollectionData.ReturnIdleAdReward();
            var cost = new MantissaExponent(punyaEarned, 0);
            string amount = NumberFormatter.Format(cost, NumberFormatMode.Indian);
            rewardText.text = amount;
            totalTimeOff = AFKTimeTracker.GetAFKDuration();
            if(totalTimeText)
            totalTimeText.text = totalTimeOff.ToTimerFormat();

            var offlineDesciptionText = LocalizationManager.Instance.Service.Get("Offline_Saadhu1", descriptionText);
            offlineDesciptionText = SafeFormatter.TryFormat(offlineDesciptionText, $@"<font=""English"">{AFKTimeTracker.GetAFKDuration().ToTimerFormat(withoutColons: true)}</font>");

            descriptionText.text = offlineDesciptionText;

            var earnText = LocalizationManager.Instance.Service.Get("Offline_ad", earnLocaText);
            earnText = SafeFormatter.TryFormat(earnText, adMultiplier);
            earnLocaText.text = $@"{earnText}";
            AFKTimeTracker.SaveCurrentTime();

            SavePunyaEarned();
        }

        private void SavePunyaEarned()
        {
            if(!isRewardClaimed)
                pendingRewardsManager.AddPendingReward(punyaEarned);
        }

        private void OnClaimClicked()
        {
            var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            feedbackManager.PlayAudioClip("Punya");

            GivePunya(punyaEarned);
            SendFirebaseAnalytics(totalTimeOff.TotalMinutes, punyaEarned.ToString(), hasWatchedAd: false);
            gameObject.SetActive(false);
        }

        private void OnClickDisabledAdButton()
        {
            if (tooltipCoroutine == null)
            {
                tooltipCoroutine = StartCoroutine(ToggleTooltipRoutine(1.25f));
            }
        }

        private IEnumerator ToggleTooltipRoutine(float interval)
        {
            toolTip.SetActive(true);
            yield return YieldInstructionPool.WaitForSecondsPooled(interval);
            toolTip.SetActive(false);
            tooltipCoroutine = null;
        }

        private void OnWatchAdClicked()
        {
            AdsManager.Instance.ShowAd(AdsPlacement.Offline4x, (success, result) =>
            {
                if (success)
                {
                    var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
                    feedbackManager.PlayAudioClip("Punya");

                    MantissaExponent punyaAmount = new(punyaEarned, 0);

                    MantissaExponent multipliedAmount = punyaAmount.Multiply(adMultiplier);

                    GivePunya(multipliedAmount);

                    AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.AdWatch, AnalyticsProviders.Firebase,
                        new AnalyticsParameter(AnalyticsParameterNames.Placement, AdsPlacement.Offline4x),
                        new AnalyticsParameter(AnalyticsParameterNames.RewardGained, multipliedAmount.ToString()));

                    SendFirebaseAnalytics(totalTimeOff.TotalMinutes, multipliedAmount.ToString(), hasWatchedAd: true);
                    gameObject.SetActive(false);
                }
            });
        }

        private void OnCloseClicked()
        {
            GivePunya(punyaEarned);
            CloseUI();
        }

        private void CloseUI()
        {
            gameObject.SetActive(false);
        }

        private void GivePunya(long amount)
        {
            var signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager.SendSignal(new ShowTrailEvent
            {
                callback = () =>
                 {
                     Debug.Log($"Punya Given: {amount}");
                     EconomyManager.Instance.AddCurrency(CurrencyType.punya, amount);

                     isRewardClaimed = true;
                     pendingRewardsManager.ClearPendingRewards();
                 }
            });
        }

        private void GivePunya(MantissaExponent amount)
        {
            Debug.Log($"Punya Given: {amount}");
            EconomyManager.Instance.AddCurrency(CurrencyType.punya, amount);

            isRewardClaimed = true;
            pendingRewardsManager.ClearPendingRewards();
        }

        private void SendFirebaseAnalytics(double offTime, string punyaEarned, bool hasWatchedAd)
        {
            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.IdleCollection, AnalyticsProviders.Firebase,
                new AnalyticsParameter(AnalyticsParameterNames.Offtime, offTime),
                new AnalyticsParameter(AnalyticsParameterNames.PunyaEarned, punyaEarned),
                new AnalyticsParameter(AnalyticsParameterNames.FourXClaimed, hasWatchedAd));
        }

        public void OnBackKeyPressed()
        {
            CloseUI();
        }

        #endregion
    }
}
