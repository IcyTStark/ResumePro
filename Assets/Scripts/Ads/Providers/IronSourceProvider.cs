using System;
using Firebase.Analytics;
using Nukebox.Games.Ads.Core.Enum;
using Nukebox.Games.Ads.Core.Interfaces;
using Nukebox.Games.Ads.Core.Model;
using Nukebox.Games.Ads.Core.Model.ScriptableObjects;
using Nukebox.Games.GameSaveSystem.Data;
using Singular;
#if IronSourceProvider
using Unity.Services.LevelPlay;
#endif
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Ads.Providers {
	public class IronSourceProvider : IAdProvider {
		#region Variables
		private bool _isInitialized = false;
		private const string TAG = "IronSourceProvider";

#if !UNITY_IOS
		private readonly string interstitialAdUnitId = "xb60iue0x93i0p71";
		private readonly string rewardedAdUnitId = "ws0j8skd29xhzt3t";
		private readonly string bannerAdUnitId = "7kiksufguuxtckg8";
#else
        private readonly string interstitialAdUnitId = "s1mph8ll57jc5jfx";
        private readonly string rewardedAdUnitId = "0u4vjrpdd8u4jdzf";
        private readonly string bannerAdUnitId = "h35tit4cnvs49tyu";
#endif

		private Action<bool> _initCallback;
		private Action<bool> _rewardedAdLoadedCallback;
		private Action<bool> _interstitialAdLoadedCallback;
		private Action<bool> _bannerAdLoadedCallback;

#if IronSourceProvider

		private LevelPlayInterstitialAd interstitialAd;
		private LevelPlayRewardedAd rewardedAd;
		private LevelPlayBannerAd bannerAd;
#endif
		private Action<AdResult> _adShowResultEvent;
		private AdPlacementDataSO _placementData;
		private bool _isBannerVisible = false;
		private ISignalManager signalManager;

		public static bool bannerAdsLoaded;

		public static Action OnMainMenuInitializeBannerAds;

		private bool _rewardEarned = false;
		#endregion

		#region Contructor
		public IronSourceProvider(bool isTesting) {
			signalManager = ServiceLocator.GetService<ISignalManager>();
#if IronSourceProvider
			if (isTesting)
				IronSource.Agent.setMetaData("is_test_suite", "enable");
#endif
		}
		#endregion

		#region Methods
		public void Initialize(Action<bool> onComplete = null) {
			try {
				_initCallback = onComplete;
#if IronSourceProvider

				LevelPlay.OnInitSuccess += SdkInitializationCompletedEvent;
				LevelPlay.OnInitFailed += SdkInitializationFailedEvent;
#if UNITY_IOS
                string appKey = "2367dac7d";
                string userId = SystemInfo.deviceUniqueIdentifier;
#else
				string appKey = "21dc08455";
				string userId = SystemInfo.deviceUniqueIdentifier;
#endif
				IronSource.Agent.shouldTrackNetworkState(true);

				// Initialize LevelPlay
				var adFormats = new[] { com.unity3d.mediation.LevelPlayAdFormat.REWARDED, com.unity3d.mediation.LevelPlayAdFormat.INTERSTITIAL,
				com.unity3d.mediation.LevelPlayAdFormat.BANNER };
				LevelPlay.Init(appKey, userId, adFormats);
#endif
			} catch (Exception ex) {
				Debug.LogError($"{TAG}: Failed to initialize IronSource SDK: {ex.Message}");
				onComplete?.Invoke(false);
			}
		}

		#region Init callback handlers
#if IronSourceProvider

		void SdkInitializationCompletedEvent(LevelPlayConfiguration config) {
			IronSource.Agent.validateIntegration();

			Debug.Log("unity-script: I got SdkInitializationCompletedEvent with config: " + config);

			_isInitialized = true;
			Debug.Log($"{TAG}: IronSource SDK initialized successfully");

			// Set up any additional event handlers after initialization
			SetupIronSourceEvents();

			_initCallback?.Invoke(true);
		}

		void SdkInitializationFailedEvent(LevelPlayInitError error) {
			Debug.Log("unity-script: I got SdkInitializationFailedEvent with error: " + error);
		}
#endif
		#endregion

#if IronSourceProvider

		private void SetupIronSourceEvents() {

			IronSourceEvents.onImpressionDataReadyEvent += ImpressionDataReadyEvent;

			rewardedAd = new LevelPlayRewardedAd(rewardedAdUnitId);

			//Add AdInfo Rewarded Video Events
			rewardedAd.OnAdLoaded += OnAdLoaded;
			rewardedAd.OnAdLoadFailed += OnAdLoadFailed;
			rewardedAd.OnAdDisplayed += OnAdDisplayed;
			rewardedAd.OnAdDisplayFailed += OnAdDisplayFailed;
			rewardedAd.OnAdRewarded += OnAdRewarded;
			rewardedAd.OnAdClosed += OnAdClosed;
			rewardedAd.OnAdClicked += OnAdClicked;
			rewardedAd.OnAdInfoChanged += OnAdInfoChanged;

			interstitialAd = new LevelPlayInterstitialAd(interstitialAdUnitId);

			interstitialAd.OnAdLoaded += InterstitialOnAdLoadedEvent;
			interstitialAd.OnAdLoadFailed += InterstitialOnAdLoadFailedEvent;
			interstitialAd.OnAdDisplayed += InterstitialOnAdDisplayedEvent;
			interstitialAd.OnAdDisplayFailed += InterstitialOnAdDisplayFailedEvent;
			interstitialAd.OnAdClicked += InterstitialOnAdClickedEvent;
			interstitialAd.OnAdClosed += InterstitialOnAdClosedEvent;
			interstitialAd.OnAdInfoChanged += InterstitialOnAdInfoChangedEvent;
			Debug.Log("[Banner] Initializing Events");
			//  OnMainMenuInitializeBannerAds += InitializeBannerAds;

			InitializeBannerAds();
		}

		private void InitializeBannerAds() {
			Debug.Log("[Banner] InitializeBannerAds");
			//OnMainMenuInitializeBannerAds -= InitializeBannerAds;

			LevelPlayAdSize size = UnityEngine.Random.value > 0.5f
				? LevelPlayAdSize.BANNER
				: LevelPlayAdSize.LARGE;

			float densityScale = Screen.dpi / 160f; // 160 is the baseline DPI
			if (densityScale <= 0) densityScale = 1; // Fallback if DPI is not reported correctly

			var customWidth = Mathf.RoundToInt(Screen.width / densityScale);

			// Create the banner object and set the ad unit id
			bannerAd = new LevelPlayBannerAd(bannerAdUnitId, com.unity3d.mediation.LevelPlayAdSize.CreateCustomBannerSize(customWidth, 40),
				com.unity3d.mediation.LevelPlayBannerPosition.TopCenter, placementName: "banner", displayOnLoad: false, respectSafeArea: false);

			// Add Banner ad events
			bannerAd.OnAdLoaded += BannerOnAdLoadedEvent;
			bannerAd.OnAdLoadFailed += BannerOnAdLoadFailedEvent;
			bannerAd.OnAdDisplayed += BannerOnAdDisplayedEvent;
			bannerAd.OnAdDisplayFailed += BannerOnAdDisplayFailedEvent;
			bannerAd.OnAdClicked += BannerOnAdClickedEvent;
			bannerAd.OnAdCollapsed += BannerOnAdCollapsedEvent;
			bannerAd.OnAdLeftApplication += BannerOnAdLeftApplicationEvent;
			bannerAd.OnAdExpanded += BannerOnAdExpandedEvent;
			bannerAd.LoadAd();
		}
#endif

		public void LoadAd(AdPlacementDataSO placementData, Action<bool> onComplete = null) {
			if (!_isInitialized) {
				Debug.LogError($"{TAG}: IronSource SDK not initialized");
				onComplete?.Invoke(false);
				return;
			}

			string placementId = placementData.placementId;

			try {
#if IronSourceProvider

				switch (placementData.adType) {
					case AdType.Interstitial:
						LoadInterstitial(placementData, onComplete);
						break;
					case AdType.Rewarded:
						onComplete?.Invoke(true);
						LoadRewarded(placementData, onComplete);
						break;
					case AdType.Banner:
						LoadBanner(placementData, onComplete);
						break;
					default:
						Debug.LogError($"{TAG}: Unsupported ad type: {placementData.adType}");
						onComplete?.Invoke(false);
						break;
				}
#endif
			} catch (Exception ex) {
				Debug.LogError($"{TAG}: Error loading ad: {ex.Message}");
				onComplete?.Invoke(false);
			}
		}
#if IronSourceProvider

		private void LoadInterstitial(AdPlacementDataSO placementData, Action<bool> onComplete) {
			_interstitialAdLoadedCallback = onComplete;
			interstitialAd.LoadAd();
		}

		private void LoadRewarded(AdPlacementDataSO placementData, Action<bool> onComplete) {
			_rewardedAdLoadedCallback = onComplete;
			rewardedAd.LoadAd();
		}

		private void LoadBanner(AdPlacementDataSO placementData, Action<bool> onComplete) {
			_bannerAdLoadedCallback = onComplete;
			bannerAd.LoadAd();
		}
#endif
		public void ShowAd(AdPlacementDataSO placementData, Action<AdResult> onComplete = null) {
			if (!_isInitialized) {
				onComplete?.Invoke(new AdResult(false, placementData, "IronSource SDK not initialized"));
				return;
			}

			if (!IsAdReady(placementData)) {
				onComplete?.Invoke(new AdResult(false, placementData, "Ad not ready to show"));
				return;
			}

			_adShowResultEvent = onComplete;
			_placementData = placementData;

			try {
#if IronSourceProvider

				switch (placementData.adType) {
					case AdType.Interstitial:
						if (interstitialAd.IsAdReady()) {
							interstitialAd.ShowAd(placementData.placementId);
						}
						break;

					case AdType.Rewarded:
						if (rewardedAd.IsAdReady()) {
							rewardedAd.ShowAd(placementData.placementId);
							SaveSystemHelper.Analytics.ModifyData(d => d.totalAdsPlayed++);
						}
						break;

					case AdType.Banner:
						bannerAd.ShowAd();
						_isBannerVisible = true;
						break;

					default:
						onComplete?.Invoke(new AdResult(false, placementData, "Unsupported ad type"));
						break;
				}
#endif
			} catch (Exception ex) {
				Debug.LogError($"{TAG}: Error showing ad: {ex.Message}");
				onComplete?.Invoke(new AdResult(false, placementData, ex.Message));
			}
		}

		public void HideBanner() {
			if (!_isInitialized) {
				Debug.Log($"{TAG}: isInited : {_isInitialized} , isBannerVisible : {_isBannerVisible}");
				return;
			}
#if IronSourceProvider

			try {
				bannerAd.HideAd();
				_isBannerVisible = false;
				Debug.Log($"{TAG}: Banner hidden successfully");
			} catch (Exception ex) {
				Debug.LogError($"{TAG}: Error hiding banner: {ex.Message}");
			}
#endif
		}

		public void PauseBannerAutoRefresh() {
			if (!_isInitialized) {
				return;
			}
#if IronSourceProvider

			try {
				bannerAd.PauseAutoRefresh();
				Debug.Log($"{TAG}: Banner auto refresh paused");
			} catch (Exception ex) {
				Debug.LogError($"{TAG}: Error pausing banner auto refresh: {ex.Message}");
			}
#endif
		}

		public void ResumeBannerAutoRefresh() {
			if (!_isInitialized) {
				return;
			}
#if IronSourceProvider

			try {
				bannerAd.ResumeAutoRefresh();
				Debug.Log($"{TAG}: Banner auto refresh resumed");
			} catch (Exception ex) {
				Debug.LogError($"{TAG}: Error resuming banner auto refresh: {ex.Message}");
			}
#endif
		}

		public bool IsBannerVisible() {
			return _isBannerVisible;
		}

		public bool IsAdReady(AdPlacementDataSO placementData) {
			if (!_isInitialized) {
				return false;
			}

			return placementData.adType switch {
#if IronSourceProvider

				AdType.Interstitial => interstitialAd.IsAdReady(),
				AdType.Rewarded => rewardedAd.IsAdReady(),
				AdType.Banner => bannerAd != null,
#endif
				_ => false,
			};
		}

		public void DestroyAd(AdPlacementDataSO placementData) {
			if (!_isInitialized) {
				return;
			}
#if IronSourceProvider

			switch (placementData.adType) {
				case AdType.Interstitial:
					interstitialAd?.DestroyAd();
					break;
				case AdType.Rewarded:
					rewardedAd?.DestroyAd();
					break;
				case AdType.Banner:
					if (_isBannerVisible) {
						HideBanner();
					}
					bannerAd?.DestroyAd();
					break;
			}
#endif
		}

		public void OnApplicationPause(bool isPaused) {
#if IronSourceProvider

			if (_isInitialized) {
				IronSource.Agent.onApplicationPause(isPaused);
				Debug.Log("IronSourceProvider: OnApplicationPause called with isPaused = " + isPaused);
			}
#endif
		}

		#region AdInfo Rewarded Video
#if IronSourceProvider

		void OnAdLoaded(LevelPlayAdInfo adInfo) {
			_rewardedAdLoadedCallback?.Invoke(true);
			Debug.Log($"Rewarded ad loaded with ad info {adInfo}");
		}

		void OnAdLoadFailed(LevelPlayAdError adError) {
			_rewardedAdLoadedCallback?.Invoke(false);
			ResumeSound();
			Debug.Log($"Rewarded ad failed to load with ad error {adError}");
		}

		void OnAdDisplayed(LevelPlayAdInfo adInfo) {
			Debug.Log($"Rewarded ad displayed with ad info {adInfo}");
			PauseSound();
		}

		private void ResumeSound() {
			if (FeedbackManager.Instance.IsMusicOn()) {
				var templeBoosterManager = ServiceLocator.GetService<TempleBoosterManager>();

				if (templeBoosterManager) {
					var isAartiActive = templeBoosterManager.IsAartiActive();
					if (isAartiActive)
						FeedbackManager.Instance.AudioManager.ResumeAarthi();
				}

				FeedbackManager.Instance.AudioManager.ResumeMusic();
			}

			if (FeedbackManager.Instance.IsSFXOn()) {
				FeedbackManager.Instance.AudioManager.ResumeSFX();
				FeedbackManager.Instance.AudioManager.ResumeUISound();
			}
		}

		private void PauseSound() {
			FeedbackManager.Instance.AudioManager.PauseAarthi();
			FeedbackManager.Instance.AudioManager.PauseMusic();
			FeedbackManager.Instance.AudioManager.PauseSFX();
			FeedbackManager.Instance.AudioManager.PauseUISound();
		}

		void OnAdDisplayFailed(LevelPlayAdDisplayInfoError adInfoError) {
			_adShowResultEvent?.Invoke(new AdResult(false, _placementData, adInfoError.ToString()) { });
			Debug.Log($"Rewarded ad failed to display with ad info and error {adInfoError}");
		}

		void OnAdRewarded(LevelPlayAdInfo adInfo, LevelPlayReward adReward) {
			_rewardEarned = true;

			Debug.Log($"Rewarded ad gained reward with adInfo {adInfo} and reward {adReward}");

#if UNITY_ANDROID
			_adShowResultEvent?.Invoke(new AdResult(true, _placementData) { });
			signalManager?.SendSignal<ResetInterstitialAdsTimer>(null);
#elif UNITY_IOS
            Debug.Log("iOS: Reward earned, waiting for ad close to grant");
#endif

		}

		void OnAdClicked(LevelPlayAdInfo adInfo) {
			Debug.Log($"Rewarded ad clicked with ad info {adInfo}");
		}

		void OnAdClosed(LevelPlayAdInfo adInfo) {
			Debug.Log($"Rewarded ad closed with ad info {adInfo}");
#if UNITY_IOS
            ResumeSound();

            if (_rewardEarned)
            {
                _adShowResultEvent?.Invoke(new AdResult(true, _placementData));
                signalManager?.SendSignal<ResetInterstitialAdsTimer>(null);
            }
            else
            {
                _adShowResultEvent?.Invoke(new AdResult(false, _placementData, "Ad closed without reward"));
            }
#elif UNITY_ANDROID
			ResumeSound();
			_adShowResultEvent?.Invoke(new AdResult(false, _placementData, "Ad closed without reward"));
#endif
			_rewardEarned = false; // Reset flag
		}

		void OnAdInfoChanged(LevelPlayAdInfo adInfo) {
			Debug.Log($"Rewarded ad info changed with ad info {adInfo}");
		}
#endif
		#endregion

		#region AdInfo Interstitial
#if IronSourceProvider

		void InterstitialOnAdLoadedEvent(LevelPlayAdInfo adInfo) {
			_interstitialAdLoadedCallback?.Invoke(true);
			Debug.Log("unity-script: I got InterstitialOnAdLoadedEvent With AdInfo " + adInfo);
		}

		void InterstitialOnAdLoadFailedEvent(LevelPlayAdError error) {
			_interstitialAdLoadedCallback?.Invoke(false);
			Debug.Log("unity-script: I got InterstitialOnAdLoadFailedEvent With Error " + error);
			ResumeSound();
		}

		void InterstitialOnAdDisplayedEvent(LevelPlayAdInfo adInfo) {
			Debug.Log("unity-script: I got InterstitialOnAdDisplayedEvent With AdInfo " + adInfo);
			PauseSound();
		}

		void InterstitialOnAdDisplayFailedEvent(LevelPlayAdDisplayInfoError infoError) {
			_adShowResultEvent?.Invoke(new AdResult(false, _placementData, infoError.ToString()));
			Debug.Log("unity-script: I got InterstitialOnAdDisplayFailedEvent With InfoError " + infoError);
		}

		void InterstitialOnAdClickedEvent(LevelPlayAdInfo adInfo) {
			Debug.Log("unity-script: I got InterstitialOnAdClickedEvent With AdInfo " + adInfo);
		}

		void InterstitialOnAdClosedEvent(LevelPlayAdInfo adInfo) {
			_adShowResultEvent?.Invoke(new AdResult(true, _placementData));
			Debug.Log("unity-script: I got InterstitialOnAdClosedEvent With AdInfo " + adInfo);
			ResumeSound();
		}

		void InterstitialOnAdInfoChangedEvent(LevelPlayAdInfo adInfo) {
			Debug.Log("unity-script: I got InterstitialOnAdInfoChangedEvent With AdInfo " + adInfo);
		}
#endif
		#endregion

		#region ImpressionSuccess callback handler
#if IronSourceProvider

		void ImpressionDataReadyEvent(IronSourceImpressionData impressionData) {
			Debug.Log("unity - script: I got ImpressionDataReadyEvent ToString(): " + impressionData.ToString());
			Debug.Log("unity - script: I got ImpressionDataReadyEvent allData: " + impressionData.allData);

			TriggerAdWatchAnalytics(impressionData);
		}

		private void TriggerAdWatchAnalytics(IronSourceImpressionData impressionData) {
			Debug.Log("unity-script: ImpressionDataReadyEvent impressionData = " + impressionData);
			if (impressionData != null) {
				SaveSystemHelper.Analytics.ModifyData(d => d.lifetimeAdRevenue += impressionData.revenue.Value);

				Parameter[] AdParameters = {
					new Parameter("ad_platform", "ironSource"),
					new Parameter("ad_source", impressionData.adNetwork),
					new Parameter("ad_unit_name", impressionData.adFormat),
					new Parameter("ad_format", impressionData.instanceName),
					new Parameter("currency","USD"),
					new Parameter("value", impressionData.revenue.Value),
					new Parameter("ltv",  SaveSystemHelper.Analytics.Data.lifetimeAdRevenue)
				};
				FirebaseAnalytics.LogEvent("custom_ad_impression", AdParameters);

				var revenueData = new SingularAdData("Ironsource", "USD", (double)impressionData.revenue);
				SingularSDK.AdRevenue(revenueData);
			}
		}
#endif
		#endregion

		//old api
		#region AdInfo Rewarded Video
#if IronSourceProvider

		void RewardedVideoOnAdOpenedEvent(IronSourceAdInfo adInfo) {
			Debug.Log("unity-script: I got RewardedVideoOnAdOpenedEvent With AdInfo " + adInfo);
		}

		void RewardedVideoOnAdClosedEvent(IronSourceAdInfo adInfo) {
			Debug.Log("unity-script: I got RewardedVideoOnAdClosedEvent With AdInfo " + adInfo);
			_adShowResultEvent?.Invoke(new AdResult(false, _placementData, "Ad Closed") { });
		}

		void RewardedVideoOnAdAvailable(IronSourceAdInfo adInfo) {
			Debug.Log("unity-script: I got RewardedVideoOnAdAvailable With AdInfo " + adInfo);
		}

		void RewardedVideoOnAdUnavailable() {
			Debug.Log("unity-script: I got RewardedVideoOnAdUnavailable");
		}

		void RewardedVideoOnAdShowFailedEvent(IronSourceError ironSourceError, IronSourceAdInfo adInfo) {
			Debug.Log("unity-script: I got RewardedVideoOnAdShowFailedEvent With Error" + ironSourceError + "And AdInfo " + adInfo);
			_adShowResultEvent?.Invoke(new AdResult(false, _placementData, ironSourceError.ToString()) { });
		}

		void RewardedVideoOnAdRewardedEvent(IronSourcePlacement ironSourcePlacement, IronSourceAdInfo adInfo) {
			Debug.Log("unity-script: I got RewardedVideoOnAdRewardedEvent With Placement" + ironSourcePlacement + "And AdInfo " + adInfo);
			_adShowResultEvent?.Invoke(new AdResult(true, _placementData) { });
		}

		void RewardedVideoOnAdClickedEvent(IronSourcePlacement ironSourcePlacement, IronSourceAdInfo adInfo) {
			Debug.Log("unity-script: I got RewardedVideoOnAdClickedEvent With Placement" + ironSourcePlacement + "And AdInfo " + adInfo);
		}
#endif
		#endregion

		#region AdInfo Banner
#if IronSourceProvider

		void BannerOnAdLoadedEvent(LevelPlayAdInfo adInfo) {
			_bannerAdLoadedCallback?.Invoke(true);
			bannerAdsLoaded = true;
			OnMainMenuInitializeBannerAds?.Invoke();
			Debug.Log("unity-script: I got BannerOnAdLoadedEvent With AdInfo " + adInfo);
		}

		void BannerOnAdLoadFailedEvent(LevelPlayAdError error) {
			_bannerAdLoadedCallback?.Invoke(false);
			Debug.Log("unity-script: I got BannerOnAdLoadFailedEvent With Error " + error);
		}

		void BannerOnAdClickedEvent(LevelPlayAdInfo adInfo) {
			Debug.Log("unity-script: I got BannerOnAdClickedEvent With AdInfo " + adInfo);
		}

		void BannerOnAdDisplayedEvent(LevelPlayAdInfo adInfo) {
			Debug.Log("unity-script: I got BannerOnAdDisplayedEvent With AdInfo " + adInfo);
		}

		void BannerOnAdDisplayFailedEvent(LevelPlayAdDisplayInfoError adInfoError) {
			Debug.Log("unity-script: I got BannerOnAdDisplayFailedEvent With Error " + adInfoError);
		}

		void BannerOnAdCollapsedEvent(LevelPlayAdInfo adInfo) {
			Debug.Log("unity-script: I got BannerOnAdCollapsedEvent With AdInfo " + adInfo);
		}

		void BannerOnAdLeftApplicationEvent(LevelPlayAdInfo adInfo) {
			Debug.Log("unity-script: I got BannerOnAdLeftApplicationEvent With AdInfo " + adInfo);
		}

		void BannerOnAdExpandedEvent(LevelPlayAdInfo adInfo) {
			Debug.Log("unity-script: I got BannerOnAdExpandedEvent With AdInfo " + adInfo);
		}
#endif
		#endregion
		#endregion
	}

	public class ResetInterstitialAdsTimer { }
}
