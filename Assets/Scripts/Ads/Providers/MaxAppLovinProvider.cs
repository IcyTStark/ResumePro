using System;
using Firebase.Analytics;
using Nukebox.Games.Ads.Core.Enum;
using Nukebox.Games.Ads.Core.Interfaces;
using Nukebox.Games.Ads.Core.Model;
using Nukebox.Games.Ads.Core.Model.ScriptableObjects;
using Nukebox.Games.GameSaveSystem.Data;
using Singular;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Ads.Providers {
	public class MaxAppLovinProvider : IAdProvider {
		#region Variables
		private bool _isInitialized = false;
		private const string TAG = "MaxAppLovinProvider";

		private readonly string interstitialAdUnitId = "c611037555da886b";
		private readonly string rewardedAdUnitId = "60098b3df3a148f0";

		private Action<bool> _initCallback;
		private Action<bool> _rewardedAdLoadedCallback;
		private Action<bool> _interstitialAdLoadedCallback;

		private Action<AdResult> _adShowResultEvent;
		private AdPlacementDataSO _placementData;

		private ISignalManager signalManager;
		#endregion

		#region Constructor
		public MaxAppLovinProvider(bool isTesting) {
			signalManager = ServiceLocator.GetService<ISignalManager>();
		}
		#endregion

		#region Methods
		public void Initialize(Action<bool> onComplete = null) {
			try {
				_initCallback = onComplete;
#if MaxAppLovinProvider
				Debug.Log($"{TAG}: OnSdkInitializedEvent");
				MaxSdkCallbacks.OnSdkInitializedEvent += OnSdkInitialized;

				MaxSdk.SetVerboseLogging(true);
				MaxSdk.SetUserId(SystemInfo.deviceUniqueIdentifier);
				MaxSdk.InitializeSdk();

				IronSourceAdQuality.Initialize("2367dac7d");

				Debug.Log($"{TAG}: InitializeSdk");
#else
                Debug.LogWarning($"{TAG}: MaxAppLovinProvider is not enabled. Define MaxAppLovinProvider in scripting define symbols.");
                onComplete?.Invoke(false);
#endif
			} catch (Exception ex) {
				Debug.LogError($"{TAG}: Failed to initialize MAX SDK: {ex.Message}");
				onComplete?.Invoke(false);
			}
		}

		#region Init callback handlers
#if MaxAppLovinProvider
		private void OnSdkInitialized(MaxSdkBase.SdkConfiguration sdkConfiguration) {
			_isInitialized = true;
			Debug.Log($"{TAG}: MAX SDK initialized successfully");

			SetupMaxEvents();

			_initCallback?.Invoke(true);
		}

		private void SetupMaxEvents() {
			// Interstitial Ad Events
			MaxSdkCallbacks.Interstitial.OnAdLoadedEvent += OnInterstitialLoadedEvent;
			MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent += OnInterstitialLoadFailedEvent;
			MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent += OnInterstitialDisplayedEvent;
			MaxSdkCallbacks.Interstitial.OnAdClickedEvent += OnInterstitialClickedEvent;
			MaxSdkCallbacks.Interstitial.OnAdHiddenEvent += OnInterstitialHiddenEvent;
			MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += OnInterstitialAdFailedToDisplayEvent;

			// Rewarded Ad Events
			MaxSdkCallbacks.Rewarded.OnAdLoadedEvent += OnRewardedAdLoadedEvent;
			MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent += OnRewardedAdLoadFailedEvent;
			MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent += OnRewardedAdDisplayedEvent;
			MaxSdkCallbacks.Rewarded.OnAdClickedEvent += OnRewardedAdClickedEvent;
			MaxSdkCallbacks.Rewarded.OnAdHiddenEvent += OnRewardedAdHiddenEvent;
			MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent += OnRewardedAdFailedToDisplayEvent;
			MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += OnRewardedAdReceivedRewardEvent;

			// Revenue tracking - Attach callbacks based on the ad format(s) you are using
			MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent += OnAdRevenuePaidEvent;
			MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent += OnAdRevenuePaidEvent;
		}
#endif

		public void LoadAd(AdPlacementDataSO placementData, Action<bool> onComplete = null) {
			if (!_isInitialized) {
				Debug.LogError($"{TAG}: MAX SDK not initialized");
				onComplete?.Invoke(false);
				return;
			}

			try {
#if MaxAppLovinProvider
				switch (placementData.adType) {
					case AdType.Interstitial:
						LoadInterstitial(placementData, onComplete);
						break;
					case AdType.Rewarded:
						LoadRewarded(placementData, onComplete);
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

#if MaxAppLovinProvider
		private void LoadInterstitial(AdPlacementDataSO placementData, Action<bool> onComplete) {
			_interstitialAdLoadedCallback = onComplete;
            _ = StaticCoroutineScheduler.StaticCoroutineScheduler.Schedule(() => RetryInterstitialLoad(), 3f);
            //MaxSdk.LoadInterstitial(interstitialAdUnitId);
        }

        private void LoadRewarded(AdPlacementDataSO placementData, Action<bool> onComplete) {
			_rewardedAdLoadedCallback = onComplete;
            _ = StaticCoroutineScheduler.StaticCoroutineScheduler.Schedule(() => RetryRewardedLoad(), 3f);
            //MaxSdk.LoadRewardedAd(rewardedAdUnitId);
        }
#endif

        public void ShowAd(AdPlacementDataSO placementData, Action<AdResult> onComplete = null) {
			if (!_isInitialized) {
				onComplete?.Invoke(new AdResult(false, placementData, "MAX SDK not initialized"));
				return;
			}

			if (!IsAdReady(placementData)) {
				onComplete?.Invoke(new AdResult(false, placementData, "Ad not ready to show"));
				return;
			}

			_adShowResultEvent = onComplete;
			_placementData = placementData;

			try {
#if MaxAppLovinProvider
				switch (placementData.adType) {
					case AdType.Interstitial:
						if (MaxSdk.IsInterstitialReady(interstitialAdUnitId)) {
							MaxSdk.ShowInterstitial(interstitialAdUnitId, placementData.placementId);
						}
						break;

					case AdType.Rewarded:
						if (MaxSdk.IsRewardedAdReady(rewardedAdUnitId)) {
							MaxSdk.ShowRewardedAd(rewardedAdUnitId, placementData.placementId);
							SaveSystemHelper.Analytics.ModifyData(d => d.totalAdsPlayed++);
						}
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

		public bool IsAdReady(AdPlacementDataSO placementData) {
			if (!_isInitialized) {
				return false;
			}

			return placementData.adType switch {
#if MaxAppLovinProvider
				AdType.Interstitial => MaxSdk.IsInterstitialReady(interstitialAdUnitId),
				AdType.Rewarded => MaxSdk.IsRewardedAdReady(rewardedAdUnitId),
#endif
				_ => false,
			};
		}

		public void DestroyAd(AdPlacementDataSO placementData) {
			if (!_isInitialized) {
				return;
			}
		}

		public void OnApplicationPause(bool isPaused) {
			// MAX SDK handles application pause automatically
			Debug.Log($"{TAG}: OnApplicationPause called with isPaused = {isPaused}");
		}

		#region Interstitial Ad Events
#if MaxAppLovinProvider
		private void OnInterstitialLoadedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo) {
			_interstitialAdLoadedCallback?.Invoke(true);
			Debug.Log($"{TAG}: Interstitial loaded");

			// Load next ad
			// MaxSdk.LoadInterstitial(interstitialAdUnitId);
		}

		private void OnInterstitialLoadFailedEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo) {
			_interstitialAdLoadedCallback?.Invoke(false);
			Debug.Log($"{TAG}: Interstitial failed to load with error: {errorInfo}");

			// Retry loading
			_ = StaticCoroutineScheduler.StaticCoroutineScheduler.Schedule(() => RetryInterstitialLoad(), 3f);
		}

		private void OnInterstitialDisplayedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo) {
			Debug.Log($"{TAG}: Interstitial displayed");
		}

		private void OnInterstitialAdFailedToDisplayEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo, MaxSdkBase.AdInfo adInfo) {
			_adShowResultEvent?.Invoke(new AdResult(false, _placementData, errorInfo.Message));
			Debug.Log($"{TAG}: Interstitial failed to display with error: {errorInfo}");

			// Load next ad
			MaxSdk.LoadInterstitial(interstitialAdUnitId);
		}

		private void OnInterstitialClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo) {
			Debug.Log($"{TAG}: Interstitial clicked");
		}

		private void OnInterstitialHiddenEvent(string adUnitId, MaxSdkBase.AdInfo adInfo) {
			_adShowResultEvent?.Invoke(new AdResult(true, _placementData));
			Debug.Log($"{TAG}: Interstitial hidden");

			// Load next ad
			MaxSdk.LoadInterstitial(interstitialAdUnitId);
		}

		private void RetryInterstitialLoad() {
			MaxSdk.LoadInterstitial(interstitialAdUnitId);
		}
#endif
		#endregion

		#region Rewarded Ad Events
#if MaxAppLovinProvider
		private void OnRewardedAdLoadedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo) {
			_rewardedAdLoadedCallback?.Invoke(true);
			Debug.Log($"{TAG}: Rewarded ad loaded");

			// Load next ad
			// MaxSdk.LoadRewardedAd(rewardedAdUnitId);
		}

		private void OnRewardedAdLoadFailedEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo) {
			_rewardedAdLoadedCallback?.Invoke(false);
			Debug.Log($"{TAG}: Rewarded ad failed to load with error: {errorInfo}");

			// Retry loading
			_ = StaticCoroutineScheduler.StaticCoroutineScheduler.Schedule(() => RetryRewardedLoad(), 3f);
		}

		private void OnRewardedAdDisplayedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo) {
			Debug.Log($"{TAG}: Rewarded ad displayed");
		}

		private void OnRewardedAdFailedToDisplayEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo, MaxSdkBase.AdInfo adInfo) {
			_adShowResultEvent?.Invoke(new AdResult(false, _placementData, errorInfo.Message));
			Debug.Log($"{TAG}: Rewarded ad failed to display with error: {errorInfo}");

			// Load next ad
			MaxSdk.LoadRewardedAd(rewardedAdUnitId);
		}

		private void OnRewardedAdClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo) {
			Debug.Log($"{TAG}: Rewarded ad clicked");
		}

		private void OnRewardedAdHiddenEvent(string adUnitId, MaxSdkBase.AdInfo adInfo) {
			Debug.Log($"{TAG}: Rewarded ad hidden");
			// Load next ad
			MaxSdk.LoadRewardedAd(rewardedAdUnitId);
		}

		private void OnRewardedAdReceivedRewardEvent(string adUnitId, MaxSdk.Reward reward, MaxSdkBase.AdInfo adInfo) {
			_adShowResultEvent?.Invoke(new AdResult(true, _placementData));
			signalManager?.SendSignal<ResetInterstitialAdsTimer>(null);
			Debug.Log($"{TAG}: Rewarded ad rewarded user with reward: {reward}");
		}

		private void RetryRewardedLoad() {
			MaxSdk.LoadRewardedAd(rewardedAdUnitId);
		}
#endif
		#endregion

		#region Revenue Tracking
#if MaxAppLovinProvider
		private void OnAdRevenuePaidEvent(string adUnitId, MaxSdkBase.AdInfo adInfo) {
			Debug.Log($"{TAG}: Revenue paid event for ad unit: {adUnitId}");
			TriggerAdWatchAnalytics(adInfo);
		}

		private void TriggerAdWatchAnalytics(MaxSdkBase.AdInfo adInfo) {
			Debug.Log($"{TAG}: Revenue data = {adInfo}");

			if (adInfo != null) {
				double revenue = adInfo.Revenue;

				// Miscellaneous data
				string countryCode = MaxSdk.GetSdkConfiguration().CountryCode; // "US" for the United States, etc
				string networkName = adInfo.NetworkName; // Display name of the network that showed the ad
				string adUnitIdentifier = adInfo.AdUnitIdentifier; // The MAX Ad Unit ID
				string placement = adInfo.Placement; // The placement this ad's postbacks are tied to
				string networkPlacement = adInfo.NetworkPlacement; // The placement ID from the network that showed the ad

				SaveSystemHelper.Analytics.ModifyData(d => d.lifetimeAdRevenue += revenue);

				Parameter[] adParameters = {
					new Parameter("ad_platform", "AppLovin MAX"),
					new Parameter("ad_source", networkName),
					new Parameter("ad_unit_name", adInfo.AdFormat),
					new Parameter("ad_format", adUnitIdentifier),
					new Parameter("placement", placement),
					new Parameter("network_placement", networkPlacement),
					new Parameter("country_code", countryCode),
					new Parameter("currency", "USD"),
					new Parameter("value", revenue),
					new Parameter("ltv", SaveSystemHelper.Analytics.Data.lifetimeAdRevenue)
				};
				FirebaseAnalytics.LogEvent("custom_ad_impression", adParameters);

				var revenueData = new SingularAdData("AppLovin", "USD", revenue);
				SingularSDK.AdRevenue(revenueData);
			}
		}
#endif
		#endregion
		#endregion
		#endregion
	}
}
