using System;
using System.Collections.Generic;

using Nukebox.Games.Ads.Core.Enum;
using Nukebox.Games.Ads.Core.Interfaces;
using Nukebox.Games.Ads.Core.Model.ScriptableObjects;
using Nukebox.Games.Ads.Providers;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.GameSaveSystem.Data;

using UnityEngine;

namespace Nukebox.Games.Ads.Core {
	public class AdsManager : MonoBehaviour {
		const string TAG = "[AD Manager] -";
		#region Variables
		private static AdsManager _instance;
		public static AdsManager Instance {
			get {
				if (_instance == null) {
					_instance = FindFirstObjectByType<AdsManager>();
					if (_instance == null) {
						GameObject go = new GameObject("AdsManager");
						_instance = go.AddComponent<AdsManager>();
						DontDestroyOnLoad(go);
					}
				}
				return _instance;
			}
		}

		[Header("Configuration")]
		[SerializeField] private AdProvider activeProvider = AdProvider.None;
		[SerializeField] private List<AdPlacementDataSO> adPlacements = new List<AdPlacementDataSO>();

		[Header("Events")]
		public AdEvents globalAdEvents = new AdEvents();

		// Dictionary to store placement data by ID for quick access
		private Dictionary<string, AdPlacementDataSO> _placementMap = new Dictionary<string, AdPlacementDataSO>();

		// Dictionary to store placement-specific events
		private Dictionary<string, AdEvents> _placementEvents = new Dictionary<string, AdEvents>();

		// The active ad provider implementation
		private IAdProvider _adProvider;

		// Initialization state
		private bool _isInitialized = false;
		private bool _isAdRunning;
		[SerializeField] private bool testing;

		public bool IsInitialized =>
#if UNITY_EDITOR
			true;
#else
            _isInitialized;
#endif

		// Banner tracking
		private string _activeBannerPlacement = null;

		[SerializeField] private bool isAdAvailableEditor = false;

		private bool IsPayer {
			get {
				int totalPurchaseDone = SaveSystemHelper.GameData.Data.totalPurchaseDone;
				// bool hasReceipt = UnityIAPAdapter.hasReceipt;
				return /*hasReceipt &&*/ totalPurchaseDone > 0;
			}
		}

		#endregion

		#region Methods
		private void Awake() {
			if (_instance != null && _instance != this) {
				Destroy(gameObject);
				return;
			}

			_instance = this;
			DontDestroyOnLoad(gameObject);

			// Initialize placement maps
			InitializePlacementMaps();
		}

		private void Start() {
			// Initialize the selected ad provider
			InitializeAdProvider();
		}

		private void OnDestroy() {
			if (_isInitialized && _adProvider != null) {
				foreach (var placement in adPlacements) {
					_adProvider.DestroyAd(placement);
				}
			}
		}

		private void InitializePlacementMaps() {
			_placementMap.Clear();
			_placementEvents.Clear();

			foreach (var placement in adPlacements) {
				if (string.IsNullOrEmpty(placement.placementId)) {
					Debug.LogError($"{TAG} Ad placement {placement.name} has no placement ID!");
					continue;
				}

				if (_placementMap.ContainsKey(placement.placementId)) {
					Debug.LogError($"{TAG} Duplicate ad placement ID: {placement.placementId}");
					continue;
				}

				_placementMap.Add(placement.placementId, placement);
				_placementEvents.Add(placement.placementId, new AdEvents());
			}
		}

		private void InitializeAdProvider() {
			Debug.Log("{TAG} InitializeAdProvider: " + activeProvider);
			switch (activeProvider) {
#if IronSourceProvider
				case AdProvider.IronSource:
					_adProvider = new IronSourceProvider(testing);
					break;
#endif

#if MaxAppLovinProvider
				case AdProvider.AppLovin:
					_adProvider = new MaxAppLovinProvider(testing);
					break;
#endif
				case AdProvider.None:
					Debug.LogWarning($"{TAG} No ad provider selected. Ads will not function.");
					_isInitialized = false;
					return;

				default:
					Debug.LogError($"{TAG} {activeProvider} is unknown or not configured");
					_isInitialized = false;
					return;
			}

			_adProvider.Initialize(OnProviderInitialized);
		}

		private void OnProviderInitialized(bool success) {
			_isInitialized = success;

			if (success) {
				Debug.Log($"{TAG} Ad provider {activeProvider} initialized successfully");

				bool interstitialLoaded = false;
				bool rewardedLoaded = false;
				bool bannerLoaded = false;

				// Auto-load ads marked for auto-loading
				foreach (var placement in adPlacements) {
					if (placement.autoLoad) {
						if (placement.adType == AdType.Interstitial && !interstitialLoaded) {
							LoadAd(placement.placementId);
							interstitialLoaded = true;
						} else if (placement.adType == AdType.Rewarded && !rewardedLoaded) {
							LoadAd(placement.placementId);
							rewardedLoaded = true;
						} else if (placement.adType == AdType.Banner && !bannerLoaded) {
							LoadAd(placement.placementId);
							bannerLoaded = true;
						}

						if (interstitialLoaded && rewardedLoaded && bannerLoaded)
							break;
					}
				}
			} else {
				Debug.LogError($"{TAG} Failed to initialize ad provider {activeProvider}");
			}
		}
		#region Public API

		/// <summary>
		/// Loads an ad for the specified placement ID
		/// </summary>
		public void LoadAd(string placementId) {
			if (!IsInitialized) {
				Debug.LogWarning("{TAG} AdsManager not initialized. Cannot load ad.");
				return;
			}

			if (!_placementMap.TryGetValue(placementId, out AdPlacementDataSO placementData)) {
				Debug.LogError($"{TAG} Unknown ad placement ID: {placementId}");
				return;
			}

			_adProvider.LoadAd(placementData, (success) => {
				if (success) {
					// Trigger the ad loaded events
					_placementEvents[placementId].OnAdLoaded?.Invoke(placementData);
					globalAdEvents.OnAdLoaded?.Invoke(placementData);
					if (placementData.adType == AdType.Banner) {
						if (IsPayer) {
							HideBanner();
						}
						_activeBannerPlacement = placementId;
					}
				} else {
					// Trigger the ad failed to load events
					string errorMsg = "Failed to load ad";
					_placementEvents[placementId].OnAdFailedToLoad?.Invoke(placementData, errorMsg);
					globalAdEvents.OnAdFailedToLoad?.Invoke(placementData, errorMsg);
				}
			});
		}

		/// <summary>
		/// Shows an ad for the specified placement ID
		/// </summary>
		public void ShowAd(string placementId, Action<bool, object> onComplete = null) {
#if UNITY_EDITOR
			onComplete?.Invoke(true, null);
			return;
#endif

			if (DebugMenu.testingAds) {
				onComplete?.Invoke(true, null);
				return;
			}

			if (DebugGameModifiers.testingAds) {
				onComplete?.Invoke(true, null);
				return;
			}

			if (!IsInitialized) {
				Debug.LogWarning($"{TAG} AdsManager not initialized. Cannot show ad.");
				if (onComplete != null) onComplete.Invoke(false, null);
				return;
			}

			if (!_placementMap.TryGetValue(placementId, out AdPlacementDataSO placementData)) {
				Debug.LogError($"{TAG} Unknown ad placement ID: {placementId}");
				if (onComplete != null) onComplete.Invoke(false, null);
				return;
			}

			if (placementData.adType == AdType.Banner && IsPayer) {
				Debug.LogError($"Payer status: {IsPayer}");
				if (onComplete != null) onComplete.Invoke(false, null);
				return;
			}


			if (placementData.adType != AdType.Banner && !_adProvider.IsAdReady(placementData)) {
				Debug.LogWarning($"{TAG} Ad not ready for placement: {placementId}. Attempting to load it first.");
				LoadAd(placementId);
				if (onComplete != null) onComplete.Invoke(false, null);
				return;
			}

			if (placementData.adType != AdType.Banner && _isAdRunning) {
				if (onComplete != null) onComplete.Invoke(false, null);
				Debug.Log($"{TAG} {activeProvider} _isAdRunning: {_isAdRunning} ");
				return;
			}

			// Only set _isAdRunning to true for interstitial and rewarded ads
			if (placementData.adType != AdType.Banner) {
				_isAdRunning = true;
			} else {
				// Keep track of the active banner placement
				_activeBannerPlacement = placementId;
			}

			Debug.Log($"{TAG} {activeProvider} Showing ad: {placementData.placementId} ");

			_adProvider.ShowAd(placementData, (result) => {
				AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.AdWatch, AnalyticsProviders.Singular);

				if (result.Success) {
					_isAdRunning = false;
					// Trigger the ad shown events
					_placementEvents[placementId].OnAdShown?.Invoke(placementData);
					globalAdEvents.OnAdShown?.Invoke(placementData);

					// Trigger rewarded events if this is a rewarded ad and there's reward data
					if (placementData.adType == AdType.Rewarded && result.RewardData != null) {
						_placementEvents[placementId].OnAdRewarded?.Invoke(placementData, result.RewardData);
						globalAdEvents.OnAdRewarded?.Invoke(placementData, result.RewardData);

						_placementEvents[placementId].OnAdCompleted?.Invoke(placementData);
						globalAdEvents.OnAdCompleted?.Invoke(placementData);
					}

					// Auto-reload if configured
					if (placementData.autoReload) {
						LoadAd(placementId);
					}

					// Invoke the completion callback
					if (onComplete != null) onComplete.Invoke(true, result.RewardData);
				} else {
					if (placementData.adType != AdType.Banner)
						_isAdRunning = false;

					if (placementData.adType == AdType.Banner) {
						_activeBannerPlacement = null;
					}

					// Trigger the ad failed to show events
					_placementEvents[placementId].OnAdFailedToShow?.Invoke(placementData, result.Error);
					globalAdEvents.OnAdFailedToShow?.Invoke(placementData, result.Error);

					// Invoke the completion callback
					if (onComplete != null) onComplete.Invoke(false, null);
				}
			});
		}

		public void HideBanner() {
			if (!IsInitialized) {
				return;
			}

			if (_adProvider is IronSourceProvider ironSourceProvider) {
				ironSourceProvider.HideBanner();
				_activeBannerPlacement = null;
			}
		}

		/// <summary>
		/// Pauses auto-refresh for banner ads
		/// </summary>
		public void PauseBannerAutoRefresh() {
			if (!IsInitialized || string.IsNullOrEmpty(_activeBannerPlacement)) {
				return;
			}

			if (_adProvider is IronSourceProvider ironSourceProvider) {
				ironSourceProvider.PauseBannerAutoRefresh();
			}
		}

		public void ResumeBannerAutoRefresh() {
			if (!IsInitialized || string.IsNullOrEmpty(_activeBannerPlacement)) {
				return;
			}

			if (_adProvider is IronSourceProvider ironSourceProvider) {
				ironSourceProvider.ResumeBannerAutoRefresh();
			}
		}

		/// <summary>
		/// Checks if a banner is currently visible
		/// </summary>
		public bool IsBannerVisible() {
			if (!IsInitialized) {
				return false;
			}

			if (_adProvider is IronSourceProvider ironSourceProvider) {
				return ironSourceProvider.IsBannerVisible();
			}

			return false;
		}

		/// <summary>
		/// Checks if an ad is ready to be shown for the specified placement ID
		/// </summary>
		public bool IsAdReady(string placementId) {
#if UNITY_EDITOR
			return isAdAvailableEditor;
#endif
			if (!IsInitialized) {
				return false;
			}

			if (!_placementMap.TryGetValue(placementId, out AdPlacementDataSO placementData)) {
				Debug.LogError($"{TAG} Unknown ad placement ID: {placementId}");
				return false;
			}

			bool isAdReady = _adProvider.IsAdReady(placementData);

			// Debug.Log($"{TAG} [Ads] IsAdReady for placement : {placementId} ? => {isAdReady}");
			return isAdReady;
		}

		/// <summary>
		/// Subscribes to events for a specific ad placement
		/// </summary>
		public AdEvents GetPlacementEvents(string placementId) {
			if (!_placementEvents.TryGetValue(placementId, out AdEvents events)) {
				Debug.LogError($"{TAG} Unknown ad placement ID: {placementId}");
				return null;
			}

			return events;
		}

		private void OnApplicationPause(bool isPaused) {
			// Forward the pause event to the active ad provider
			if (_isInitialized && _adProvider != null) {
				_adProvider.OnApplicationPause(isPaused);
			}
		}

		public void OpenTestSuit() {
#if IronSourceProvider

			if (!IsInitialized) {
				Debug.Log($"{TAG} Wait for IS initialization");
				return;
			}

			IronSource.Agent.launchTestSuite();
#endif
		}
		#endregion

		#endregion
	}
}
