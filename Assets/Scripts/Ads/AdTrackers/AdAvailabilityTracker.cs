using System;
using System.Collections;
using System.Collections.Generic;
using Nukebox.Games.CustomYieldInstructions;
using UnityEngine;

namespace Nukebox.Games.Ads.Core.Tracking {
	public class AdAvailabilityTracker : Singleton<AdAvailabilityTracker> {
		[Header("Configuration")]
		[SerializeField] private float defaultCheckInterval = 5f;
		[SerializeField] private bool enableLogging = true;

		public static event Action<AdAvailabilityChangedSignal> OnAdAvailabilityChangedStatic;
		private Dictionary<string, AdPlacementTracker> _trackedPlacements = new Dictionary<string, AdPlacementTracker>();

		private AdsManager _adsManager;

		private void Start() {
			_adsManager = AdsManager.Instance;
		}

		private void OnDestroy() {
			StopAllTracking();
		}

		public void StartTracking(string placementId, float checkInterval = 0f) {
			if (string.IsNullOrEmpty(placementId)) {
				LogError("[AdTracker] Cannot start tracking: placementId is null or empty");
				return;
			}

			if (checkInterval <= 0f)
				checkInterval = defaultCheckInterval;

			if (_trackedPlacements.ContainsKey(placementId))
				StopTracking(placementId);

			AdPlacementTracker tracker = new AdPlacementTracker(placementId, checkInterval);
			_trackedPlacements[placementId] = tracker;

			tracker.isTracking = true;
			tracker.trackingCoroutine = StartCoroutine(TrackAvailabilityCoroutine(tracker));

			Log($"[AdTracker] Started tracking ad availability for placement: {placementId} (check interval: {checkInterval}s)");
		}

		public void StopTracking(string placementId) {
			if (_trackedPlacements.TryGetValue(placementId, out AdPlacementTracker tracker)) {
				if (tracker.trackingCoroutine != null)
					StopCoroutine(tracker.trackingCoroutine);

				tracker.isTracking = false;
				_ = _trackedPlacements.Remove(placementId);

				Log($"[AdTracker] Stopped tracking ad availability for placement: {placementId}");
			}
		}

		public void StopAllTracking() {
			foreach (var tracker in _trackedPlacements.Values) {
				if (tracker.trackingCoroutine != null) {
					StopCoroutine(tracker.trackingCoroutine);
				}
			}

			_trackedPlacements.Clear();
			Log("[AdTracker] Stopped tracking all ad placements");
		}

		public bool IsTracking(string placementId) {
			return _trackedPlacements.ContainsKey(placementId) && _trackedPlacements[placementId].isTracking;
		}

		public bool GetLastKnownAvailability(string placementId) {
			if (_trackedPlacements.TryGetValue(placementId, out AdPlacementTracker tracker)) {
				return tracker.lastKnownAvailability;
			}
			return false;
		}

		public void UpdateCheckInterval(string placementId, float newInterval) {
			if (_trackedPlacements.TryGetValue(placementId, out AdPlacementTracker tracker)) {
				tracker.checkInterval = newInterval;
				Log($"Updated check interval for placement {placementId} to {newInterval}s");
			}
		}

		public string[] GetTrackedPlacements() {
			string[] placements = new string[_trackedPlacements.Count];
			_trackedPlacements.Keys.CopyTo(placements, 0);
			return placements;
		}

		/// <summary>
		/// Forces an immediate availability check for a specific placement
		/// </summary>
		/// <param name="placementId">The placement ID to check</param>
		public void ForceCheck(string placementId) {
			if (_trackedPlacements.TryGetValue(placementId, out AdPlacementTracker tracker)) {
				CheckAndNotifyAvailabilityChange(tracker);
			}
		}

		/// <summary>
		/// Forces an immediate availability check for all tracked placements
		/// </summary>
		public void ForceCheckAll() {
			foreach (var tracker in _trackedPlacements.Values) {
				CheckAndNotifyAvailabilityChange(tracker);
			}
		}

		private IEnumerator TrackAvailabilityCoroutine(AdPlacementTracker tracker) {
			CheckAndNotifyAvailabilityChange(tracker);

			while (tracker.isTracking) {
				yield return YieldInstructionPool.WaitForSecondsPooled(tracker.checkInterval);

				if (_adsManager == null) {
					_adsManager = AdsManager.Instance;
					if (_adsManager == null) {
						LogError("AdsManager instance not found. Stopping tracking.");
						StopTracking(tracker.placementId);
						yield break;
					}
				}

				CheckAndNotifyAvailabilityChange(tracker);
			}
		}

		private void CheckAndNotifyAvailabilityChange(AdPlacementTracker tracker) {
			if (_adsManager == null || !_adsManager.IsInitialized) {
				Log("Ads Manager is null or not initialized");
				return;
			}
			// Log($"CheckAndNotifyAvailabilityChange : {tracker.placementId}");

			bool currentAvailability = _adsManager.IsAdReady(tracker.placementId);

			// Check if availability changed
			if (currentAvailability != tracker.lastKnownAvailability) {
				tracker.lastKnownAvailability = currentAvailability;

				// Create event args
				AdAvailabilityChangedSignal eventArgs = new AdAvailabilityChangedSignal(
					tracker.placementId,
					currentAvailability
				);

				// Fire events
				OnAdAvailabilityChangedStatic?.Invoke(eventArgs);

				Log($"Ad availability changed for placement '{tracker.placementId}': {(currentAvailability ? "Available" : "Not Available")}");
			}
		}

		private void Log(string message) {
			if (enableLogging) {
				UnityEngine.Debug.Log($"[AdAvailabilityTracker] {message}");
			}
		}

		private void LogError(string message) {
			Debug.LogError($"[AdAvailabilityTracker] {message}");
		}
	}
}
