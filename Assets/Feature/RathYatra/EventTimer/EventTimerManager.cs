using System;
using System.Threading.Tasks;
using Nukebox.Games.Core;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.EventSystem.Time;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Utils;
using UnityEngine;
using UnityEngine.UIElements;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.View.Time
{
    public class EventTimerManager : Singleton<EventTimerManager>
    {
        #region Variables
        [Header("Timer Configuration")]
        [SerializeField] private EventTimerConfig eventTimerConfig;
        [SerializeField] private bool autoStartOnAwake = true;
        [SerializeField] private bool debugMode = false;

        [Header("Event Callbacks")]
        [SerializeField] private bool enableEventCallbacks = true;

        // Components
        private EventTimer eventTimer;

        // Properties
        public EventTimer Timer => eventTimer;
        public bool IsEventActive => eventTimer != null && eventTimer.IsGlobalEventActive;
        public bool HasUserStarted => eventTimer != null && eventTimer.HasUserStarted;
        public bool IsUserTimerActive => eventTimer != null && eventTimer.IsUserTimerActive;
        public bool IsEventExpired => eventTimer != null && eventTimer.IsEventExpired;
        public TimeSpan TimeRemaining => eventTimer?.EffectiveTimeRemaining ?? TimeSpan.Zero;
        public bool IsForceCompleted => eventTimer?.IsForceCompleted ?? false;
        public string FormattedTimeRemaining => eventTimer?.GetFormattedTimeRemaining() ?? "Event Ended";

        // Events for external systems to subscribe to
        public static event Action<EventTimerManager> OnEventManagerReady;
        public static event Action<EventTimerManager> OnEventStarted;
        public static event Action<EventTimerManager> OnEventEnded;
        public static event Action<EventTimerManager> OnUserParticipationStarted;
        public static event Action<EventTimerManager> OnUserParticipationEnded;
        public static event Action<EventTimerManager> OnTimerExpired;
        public static event Action<EventTimerManager, TimeSpan> OnTimerUpdated;
        #endregion

        #region Methods
        #region Unity Lifecycle

        protected override void Awake()
        {
            base.Awake();
            InitializeEventTimer();
        }

        private void Start()
        {
            ValidateConfiguration();

            if (autoStartOnAwake && eventTimer != null)
            {
                eventTimer.StartTimer();
            }

            // Notify that manager is ready
            OnEventManagerReady?.Invoke(this);

            if (debugMode)
            {
                LogCurrentStatus();
            }
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }
        #endregion

        #region Initialization

        private void InitializeEventTimer()
        {
            // Create or get EventTimer component
            eventTimer = GetComponent<EventTimer>();

            if (eventTimer == null)
            {
                eventTimer = gameObject.AddComponent<EventTimer>();
            }
            // Set configuration if provided
            if (eventTimerConfig != null)
            {
                SetTimerConfiguration(eventTimerConfig);
            }

            // Subscribe to timer events
            if (enableEventCallbacks)
            {
                SubscribeToEvents();
            }
        }

        private void SetTimerConfiguration(EventTimerConfig config)
        {
            // Use reflection to set the private timerConfig field
            var configField = typeof(EventTimer).GetField("timerConfig",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            if (configField != null)
            {
                configField.SetValue(eventTimer, config);

                if (debugMode)
                {
                    Debug.Log($"Timer configuration set: {config.name}");
                }
            }
            else
            {
                Debug.LogError("Failed to set timer configuration - field not found");
            }
        }

        private void SubscribeToEvents()
        {
            if (eventTimer == null) return;

            eventTimer.OnGlobalEventStarted += OnGlobalEventStarted;
            eventTimer.OnGlobalEventEnded += OnGlobalEventEnded;
            eventTimer.OnUserTimerStarted += OnUserTimerStarted;
            eventTimer.OnUserTimerEnded += OnUserTimerEnded;
            eventTimer.OnEventExpired += OnEventTimerExpired;
            eventTimer.OnTimeUpdated += OnEventTimeUpdated;
        }

        private void UnsubscribeFromEvents()
        {
            if (eventTimer == null) return;

            eventTimer.OnGlobalEventStarted -= OnGlobalEventStarted;
            eventTimer.OnGlobalEventEnded -= OnGlobalEventEnded;
            eventTimer.OnUserTimerStarted -= OnUserTimerStarted;
            eventTimer.OnUserTimerEnded -= OnUserTimerEnded;
            eventTimer.OnEventExpired -= OnEventTimerExpired;
            eventTimer.OnTimeUpdated -= OnEventTimeUpdated;
        }

        private void ValidateConfiguration()
        {
            if (eventTimerConfig == null)
            {
                Debug.LogWarning("EventTimerManager: No timer configuration assigned!");
                return;
            }

            if (!eventTimerConfig.IsValid())
            {
                Debug.LogError("EventTimerManager: Timer configuration is invalid!");
            }
        }

        #endregion

        #region Event Handlers

        private void OnGlobalEventStarted(EventTimer timer)
        {
            if (debugMode)
            {
                Debug.Log($"[EventTimerManager] Global event started at {EventTimeUtils.GetCurrentIST():yyyy-MM-dd HH:mm:ss} IST");
            }

            OnEventStarted?.Invoke(this);
        }

        private void OnGlobalEventEnded(EventTimer timer)
        {
            if (debugMode)
            {
                Debug.Log($"[EventTimerManager] Global event ended at {EventTimeUtils.GetCurrentIST():yyyy-MM-dd HH:mm:ss} IST");
            }

            OnEventEnded?.Invoke(this);

            var signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager.SendSignal(new OpenRathYatraPopUpSignal());
        }

        private void OnUserTimerStarted(EventTimer timer)
        {
            if (debugMode)
            {
                Debug.Log($"[EventTimerManager] User participation started. Time remaining: {timer.GetFormattedTimeRemaining()}");
            }

            OnUserParticipationStarted?.Invoke(this);
        }

        private void OnUserTimerEnded(EventTimer timer)
        {
            var _ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            if (_ftueManager.IsSequenceCompleted("sequence25"))
                return;

            if (debugMode)
            {
                Debug.Log("[EventTimerManager] User participation ended");
            }

            OnUserParticipationEnded?.Invoke(this);

            var rathyatraConfig = Resources.Load<RathyatraConfig>("RathyatraConfig");
            var currentOffering = EconomyManager.Instance.GetOfferingAmount();
            var maxOffering = rathyatraConfig.EventTargetValue;
            if (currentOffering < maxOffering)
                PlayFtueAsync();
        }

        private async Task PlayFtueAsync()
        {
            var signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager.SendSignal(new OnRathIntroductionSignal());

            var _ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            await _ftueManager.StartSequenceAsync("sequence25");
        }

        private void OnEventTimerExpired(EventTimer timer)
        {
            if (debugMode)
            {
                Debug.Log("[EventTimerManager] Event timer expired");
            }

            OnTimerExpired?.Invoke(this);
        }

        private void OnEventTimeUpdated(EventTimer timer, TimeSpan timeRemaining)
        {
            // Forward the time update to subscribers
            OnTimerUpdated?.Invoke(this, timeRemaining);

            // Optional: Log time warnings
            if (debugMode && timeRemaining.TotalMinutes <= 10 && timeRemaining.TotalMinutes > 9)
            {
                Debug.LogWarning($"[EventTimerManager] ⚠️ Only {timeRemaining.TotalMinutes:F0} minutes remaining!");
            }
        }

        #endregion

        #region Public Interface

        /// <summary>
        /// Starts the event timer
        /// </summary>
        public void StartTimer()
        {
            if (eventTimer != null)
            {
                eventTimer.StartTimer();

                if (debugMode)
                {
                    Debug.Log("[EventTimerManager] Timer started manually");
                }
            }
        }

        /// <summary>
        /// Stops the event timer
        /// </summary>
        public void StopTimer()
        {
            if (eventTimer != null)
            {
                eventTimer.StopTimer();

                if (debugMode)
                {
                    Debug.Log("[EventTimerManager] Timer stopped manually");
                }
            }
        }

        /// <summary>
        /// Starts user participation (if event is active)
        /// </summary>
        public bool TryStartUserParticipation()
        {
            if (eventTimer == null) return false;

            if (!IsEventActive)
            {
                if (debugMode)
                    Debug.LogWarning("[EventTimerManager] Cannot start user participation - event not active");
                return false;
            }

            if (HasUserStarted)
            {
                if (debugMode)
                    Debug.LogWarning("[EventTimerManager] User participation already started");
                return false;
            }

            eventTimer.StartUserParticipation();
            return true;
        }

        /// <summary>
        /// Gets detailed timer information
        /// </summary>
        public EventTimerInfo GetTimerInfo()
        {
            return eventTimer?.GetTimerInfo() ?? new EventTimerInfo();
        }

        /// <summary>
        /// Gets formatted time remaining with detailed breakdown
        /// </summary>
        public string GetDetailedTimeRemaining()
        {
            var eventEndedMessage = LocalizationManager.Instance.Service.Get("timerConfig.ExpiredMessage");
            return eventTimer?.GetDetailedTimeRemaining() ?? eventEndedMessage;
        }

        /// <summary>
        /// Checks if the timer is in a specific state
        /// </summary>
        public bool IsInState(TimerState state)
        {
            return GetCurrentState() == state;
        }

        /// <summary>
        /// Gets the current timer state
        /// </summary>
        public TimerState GetCurrentState()
        {
            if (eventTimer == null)
                return TimerState.Uninitialized;

            if (!IsEventActive)
                return TimerState.EventInactive;

            if (IsEventExpired)
                return TimerState.Expired;

            if (!HasUserStarted)
                return TimerState.WaitingForUser;

            if (IsUserTimerActive)
                return TimerState.UserActive;

            return TimerState.UserEnded;
        }

        #endregion

        #region Configuration Management

        /// <summary>
        /// Updates the timer configuration at runtime
        /// </summary>
        public void UpdateConfiguration(EventTimerConfig newConfig)
        {
            if (newConfig == null)
            {
                Debug.LogError("[EventTimerManager] Cannot update with null configuration");
                return;
            }

            eventTimerConfig = newConfig;
            SetTimerConfiguration(newConfig);

            if (debugMode)
            {
                Debug.Log($"[EventTimerManager] Configuration updated: {newConfig.name}");
            }
        }

        /// <summary>
        /// Creates a test configuration for development
        /// </summary>
        public void CreateTestConfiguration(TimeSpan eventDuration, TimeSpan userDuration)
        {
            var testConfig = EventTimerValidator.CreateTestConfig(eventDuration, userDuration);
            UpdateConfiguration(testConfig);

            if (debugMode)
            {
                Debug.Log($"[EventTimerManager] Test configuration created - Event: {eventDuration}, User: {userDuration}");
            }
        }

        #endregion

        #region Utility Methods

        /// <summary>
        /// Logs current timer status for debugging
        /// </summary>
        public void LogCurrentStatus()
        {
            if (eventTimer == null)
            {
                Debug.Log("[EventTimerManager] Timer not initialized");
                return;
            }

            var info = GetTimerInfo();
            var state = GetCurrentState();

            Debug.Log($"[EventTimerManager] Status Report:");
            Debug.Log($"  State: {state}");
            Debug.Log($"  Global Active: {info.IsGlobalActive}");
            Debug.Log($"  User Started: {info.HasUserStarted}");
            Debug.Log($"  User Active: {info.IsUserActive}");
            Debug.Log($"  Expired: {info.IsExpired}");
            Debug.Log($"  Time Remaining: {FormattedTimeRemaining}");
            Debug.Log($"  Current IST: {info.CurrentISTTime:yyyy-MM-dd HH:mm:ss}");
        }

        /// <summary>
        /// Validates the current timer state
        /// </summary>
        public bool ValidateCurrentState()
        {
            if (eventTimerConfig == null)
            {
                Debug.LogError("[EventTimerManager] No configuration assigned");
                return false;
            }

            var result = EventTimerValidator.ValidateTimerConfig(eventTimerConfig);

            if (!result.IsValid)
            {
                Debug.LogError("[EventTimerManager] Timer configuration validation failed:");
                foreach (var error in result.Errors)
                {
                    Debug.LogError($"  • {error}");
                }
                return false;
            }

            if (result.HasWarnings && debugMode)
            {
                Debug.LogWarning("[EventTimerManager] Timer configuration warnings:");
                foreach (var warning in result.Warnings)
                {
                    Debug.LogWarning($"  • {warning}");
                }
            }

            return true;
        }

        #endregion

        #region Debug Methods

        [ContextMenu("Debug: Start Timer")]
        private void DebugStartTimer()
        {
            StartTimer();
        }

        [ContextMenu("Debug: Stop Timer")]
        private void DebugStopTimer()
        {
            StopTimer();
        }

        [ContextMenu("Debug: Start User Participation")]
        private void DebugStartUserParticipation()
        {
            TryStartUserParticipation();
        }

        [ContextMenu("Debug: Force Expire User Timer")]
        private void DebugForceExpireUserTimer()
        {
            if (eventTimer != null)
            {
                eventTimer.ForceExpireUserTimer();
            }
        }

        [ContextMenu("Debug: Reset User Timer")]
        private void DebugResetUserTimer()
        {
            if (eventTimer != null)
            {
                eventTimer.ResetUserTimer();
            }
        }

        [ContextMenu("Debug: Show Current Status")]
        private void DebugShowStatus()
        {
            LogCurrentStatus();
        }

        [ContextMenu("Debug: Validate Configuration")]
        private void DebugValidateConfiguration()
        {
            ValidateCurrentState();
        }

        [ContextMenu("Debug: Create 5 Minute Test")]
        private void DebugCreate5MinuteTest()
        {
            CreateTestConfiguration(TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(3));
        }

        #endregion

        #endregion
    }

    #region Supporting Enums

    /// <summary>
    /// Possible states of the event timer
    /// </summary>
    public enum TimerState
    {
        Uninitialized,    // Timer not created yet
        EventInactive,    // Global event not active
        WaitingForUser,   // Event active, waiting for user to start
        UserActive,       // User participation active
        UserEnded,        // User participation ended but global event still active
        Expired           // All timers expired
    }

    #endregion
}
