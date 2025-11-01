using UnityEngine;
using UnityEngine.Events;
using Nukebox.Games.Ads.Core.Tracking;
using Nukebox.Games.CustomYieldInstructions;

namespace Nukebox.Games.Ads.Core.Components
{
    /// <summary>
    /// Simple component that can be attached to GameObjects to easily track ad availability
    /// Configure everything in the Inspector without writing code
    /// </summary>
    public class SimpleAdAvailabilityTracker : Singleton<SimpleAdAvailabilityTracker>
    {
        [System.Serializable]
        public class PlacementToTrack
        {
            [Header("Placement Configuration")]
            public string placementId;
            [Range(1f, 60f)]
            public float checkInterval = 5f;
            public bool startTrackingOnAwake = true;

            [Header("Events for This Placement")]
            public UnityEvent OnAdBecameAvailable;
            public UnityEvent OnAdBecameUnavailable;
        }

        [Header("Placements to Track")]
        [SerializeField] private PlacementToTrack[] placementsToTrack;

        [Header("Global Events (All Placements)")]
        [SerializeField] private UnityEvent<string> OnAnyAdBecameAvailable;
        [SerializeField] private UnityEvent<string> OnAnyAdBecameUnavailable;

        [Header("Settings")]
        [SerializeField] private bool waitForAdsManagerInit = true;
        [SerializeField] private bool enableDebugLogs = true;

        private void Start()
        {
#if UNITY_EDITOR
                StartTracking();
                return;
#endif
            if (waitForAdsManagerInit)
            {
                StartCoroutine(WaitForInitAndStart());
            }
            else
            {
                StartTracking();
            }
        }

        private void OnEnable()
        {
            // Subscribe to the global availability change event
            AdAvailabilityTracker.OnAdAvailabilityChangedStatic += OnAvailabilityChanged;
        }

        private void OnDisable()
        {
            // Unsubscribe from events
            AdAvailabilityTracker.OnAdAvailabilityChangedStatic -= OnAvailabilityChanged;
        }

        private void OnDestroy()
        {
            // Stop tracking all our placements
            foreach (var placement in placementsToTrack)
            {
                if (!string.IsNullOrEmpty(placement.placementId))
                {
                    AdAvailabilityTracker.Instance?.StopTracking(placement.placementId);
                }
            }
        }

        /// <summary>
        /// Wait for AdsManager initialization before starting tracking
        /// </summary>
        private System.Collections.IEnumerator WaitForInitAndStart()
        {
            while (!AdsManager.Instance.IsInitialized)
            {
                yield return YieldInstructionPool.WaitForSecondsPooled(0.5f);
            }

            StartTracking();
        }

        /// <summary>
        /// Start tracking all configured placements
        /// </summary>
        private void StartTracking()
        {
            foreach (var placement in placementsToTrack)
            {
                if (string.IsNullOrEmpty(placement.placementId))
                {
                    LogWarning("Skipping placement with empty ID");
                    continue;
                }

                if (placement.startTrackingOnAwake)
                {
                    AdAvailabilityTracker.Instance.StartTracking(placement.placementId, placement.checkInterval);
                    Log($"Started tracking placement: {placement.placementId}");
                }
            }
        }

        /// <summary>
        /// Handle availability changes for all tracked placements
        /// </summary>
        private void OnAvailabilityChanged(AdAvailabilityChangedSignal args)
        {
            // Find the placement configuration for this placement ID
            PlacementToTrack targetPlacement = null;
            foreach (var placement in placementsToTrack)
            {
                if (placement.placementId == args.placementId)
                {
                    targetPlacement = placement;
                    break;
                }
            }

            if (targetPlacement == null)
                return; // This availability change is not for our tracked placements

            Log($"Availability changed for {args.placementId}: {args.isAvailable}");

            // Fire placement-specific events
            if (args.isAvailable)
            {
                targetPlacement.OnAdBecameAvailable?.Invoke();
                OnAnyAdBecameAvailable?.Invoke(args.placementId);
            }
            else
            {
                targetPlacement.OnAdBecameUnavailable?.Invoke();
                OnAnyAdBecameUnavailable?.Invoke(args.placementId);
            }
        }

        #region Public Methods (Can be called from UI or other scripts)

        /// <summary>
        /// Start tracking a specific placement by ID
        /// </summary>
        public void StartTrackingPlacement(string placementId)
        {
            var placement = GetPlacementConfig(placementId);
            if (placement != null)
            {
                AdAvailabilityTracker.Instance.StartTracking(placementId, placement.checkInterval);
                Log($"Started tracking placement: {placementId}");
            }
        }

        /// <summary>
        /// Stop tracking a specific placement by ID
        /// </summary>
        public void StopTrackingPlacement(string placementId)
        {
            AdAvailabilityTracker.Instance.StopTracking(placementId);
            Log($"Stopped tracking placement: {placementId}");
        }

        /// <summary>
        /// Start tracking all configured placements
        /// </summary>
        public void StartTrackingAll()
        {
            StartTracking();
        }

        /// <summary>
        /// Stop tracking all placements
        /// </summary>
        public void StopTrackingAll()
        {
            foreach (var placement in placementsToTrack)
            {
                if (!string.IsNullOrEmpty(placement.placementId))
                {
                    AdAvailabilityTracker.Instance.StopTracking(placement.placementId);
                }
            }
            Log("Stopped tracking all placements");
        }

        /// <summary>
        /// Force check availability for all tracked placements
        /// </summary>
        public void ForceCheckAll()
        {
            AdAvailabilityTracker.Instance.ForceCheckAll();
            Log("Forced availability check for all placements");
        }

        /// <summary>
        /// Check if a specific placement is available (last known state)
        /// </summary>
        public bool IsPlacementAvailable(string placementId)
        {
            return AdAvailabilityTracker.Instance.GetLastKnownAvailability(placementId);
        }

        /// <summary>
        /// Get the current availability status of all tracked placements
        /// </summary>
        public void LogAvailabilityStatus()
        {
            Log("=== Current Availability Status ===");
            foreach (var placement in placementsToTrack)
            {
                if (!string.IsNullOrEmpty(placement.placementId))
                {
                    bool isAvailable = IsPlacementAvailable(placement.placementId);
                    bool isTracking = AdAvailabilityTracker.Instance.IsTracking(placement.placementId);
                    Log($"{placement.placementId}: {(isAvailable ? "Available" : "Not Available")} (Tracking: {isTracking})");
                }
            }
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Get placement configuration by ID
        /// </summary>
        private PlacementToTrack GetPlacementConfig(string placementId)
        {
            foreach (var placement in placementsToTrack)
            {
                if (placement.placementId == placementId)
                {
                    return placement;
                }
            }
            return null;
        }

        /// <summary>
        /// Log message if debug logging is enabled
        /// </summary>
        private void Log(string message)
        {
            if (enableDebugLogs)
            {
                Debug.Log($"[SimpleAdAvailabilityTracker] {message}");
            }
        }

        /// <summary>
        /// Log warning message
        /// </summary>
        private void LogWarning(string message)
        {
            Debug.LogWarning($"[SimpleAdAvailabilityTracker] {message}");
        }

        #endregion

        #region Editor-Only Methods

#if UNITY_EDITOR
        /// <summary>
        /// Validate the configuration in the editor
        /// </summary>
        private void OnValidate()
        {
            // Check for duplicate placement IDs
            for (int i = 0; i < placementsToTrack.Length; i++)
            {
                for (int j = i + 1; j < placementsToTrack.Length; j++)
                {
                    if (!string.IsNullOrEmpty(placementsToTrack[i].placementId) && 
                        placementsToTrack[i].placementId == placementsToTrack[j].placementId)
                    {
                        Debug.LogWarning($"Duplicate placement ID found: {placementsToTrack[i].placementId}");
                    }
                }
            }

            // Ensure check intervals are reasonable
            foreach (var placement in placementsToTrack)
            {
                if (placement.checkInterval < 1f)
                {
                    placement.checkInterval = 1f;
                }
            }
        }

        /// <summary>
        /// Add context menu items for easy testing in editor
        /// </summary>
        [UnityEngine.ContextMenu("Start Tracking All")]
        private void ContextStartTrackingAll()
        {
            if (Application.isPlaying)
            {
                StartTrackingAll();
            }
        }

        [UnityEngine.ContextMenu("Stop Tracking All")]
        private void ContextStopTrackingAll()
        {
            if (Application.isPlaying)
            {
                StopTrackingAll();
            }
        }

        [UnityEngine.ContextMenu("Log Availability Status")]
        private void ContextLogStatus()
        {
            if (Application.isPlaying)
            {
                LogAvailabilityStatus();
            }
        }
#endif

        #endregion
    }
}