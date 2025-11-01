using System;
using NaughtyAttributes;
using Nukebox.Games.Localization.Mono;
using UnityEngine;

namespace Nukebox.Games.EventSystem.Time
{
    /// <summary>
    /// Core timer component that handles both global and user-specific event timing
    /// </summary>
    public class EventTimer : MonoBehaviour
    {
        #region Variables
        [Header("Configuration")]
        [SerializeField] private EventTimerConfig timerConfig;
        [SerializeField] private bool autoStartOnAwake = true;

        [Header("Debug Info")]
        [SerializeField, ReadOnly] private bool isGlobalEventActive;
        [SerializeField, ReadOnly] private bool isUserTimerActive;
        [SerializeField, ReadOnly] private bool hasUserStarted;
        [SerializeField, ReadOnly] private string debugTimeRemaining;

        // Properties
        public bool IsGlobalEventActive => isGlobalEventActive;
        public bool IsUserTimerActive => isUserTimerActive;
        public bool HasUserStarted => hasUserStarted;
        public DateTime UserStartTime { get; private set; }
        public TimeSpan GlobalTimeRemaining { get; private set; }
        public TimeSpan UserTimeRemaining { get; private set; }
        public TimeSpan EffectiveTimeRemaining { get; private set; }
        public bool IsEventExpired { get; private set; }
        public EventTimerConfig TimerConfig => timerConfig;

        // Events
        public event Action<EventTimer> OnGlobalEventStarted;
        public event Action<EventTimer> OnGlobalEventEnded;
        public event Action<EventTimer> OnUserTimerStarted;
        public event Action<EventTimer> OnUserTimerEnded;
        public event Action<EventTimer> OnEventExpired;
        public event Action<EventTimer, TimeSpan> OnTimeUpdated;

        // Internal
        private bool wasGlobalActive;
        private bool wasUserActive;
        private bool wasExpired;
        private EventTimerSaveData saveData;
        private bool isForceCompleted;
        public bool IsForceCompleted => isForceCompleted;

        #endregion

        #region Methods
        private void Awake()
        {
            if (timerConfig == null)
            {
                Debug.LogError("EventTimer requires a TimerConfig!");
                enabled = false;
                return;
            }

            LoadTimerData();

            if (autoStartOnAwake)
            {
                StartTimer();
            }
        }

        private void Update()
        {
            UpdateTimer();
        }

        /// <summary>
        /// Starts the timer system
        /// </summary>
        public void StartTimer()
        {
            if (!timerConfig.IsValid())
            {
                Debug.LogError("Invalid timer configuration!");
                return;
            }

            enabled = true;
            UpdateTimer();
        }

        /// <summary>
        /// Stops the timer system
        /// </summary>
        public void StopTimer()
        {
            enabled = false;
        }

        /// <summary>
        /// Starts user participation timer
        /// </summary>
        public void StartUserParticipation()
        {
            if (hasUserStarted)
            {
                Debug.LogWarning("User timer already started!");
                return;
            }

            if (!isGlobalEventActive)
            {
                Debug.LogWarning("Cannot start user timer - global event is not active!");
                return;
            }

            UserStartTime = EventTimeUtils.GetCurrentIST();
            hasUserStarted = true;
            SaveTimerData();

            OnUserTimerStarted?.Invoke(this);
            Debug.Log($"User participation started at {UserStartTime:yyyy-MM-dd HH:mm:ss} IST");
        }

        /// <summary>
        /// Forces user timer to expire (for testing)
        /// </summary>
        public void ForceExpireUserTimer()
        {
            if (hasUserStarted)
            {
                UserStartTime = EventTimeUtils.GetCurrentIST().Subtract(timerConfig.UserParticipationDuration).AddMinutes(-1);
                SaveTimerData();
            }
        }

        public void ForceExpireEventTimer()
        {
            if (hasUserStarted)
            {
                if (timerConfig == null)
                {
                    Debug.LogWarning("Cannot force expire - timer config is null!");
                    return;
                }

                isForceCompleted = true;

                // Store the current global event state
                bool wasGlobalActiveBeforeForce = isGlobalEventActive;

                // Force global event to be inactive by setting it directly
                // This simulates the event ending
                isGlobalEventActive = false;
                GlobalTimeRemaining = TimeSpan.Zero;

                // Update effective time remaining and expired status
                CalculateEffectiveTimeRemaining();
                UpdateExpiredStatus();

                // Manually trigger the OnGlobalEventEnded event if it was active before
                if (wasGlobalActiveBeforeForce)
                {
                    OnGlobalEventEnded?.Invoke(this);
                    Debug.Log($"Global event timer forced to expire at {EventTimeUtils.GetCurrentIST():yyyy-MM-dd HH:mm:ss} IST");
                }

                // Update the previous state to prevent double-triggering
                wasGlobalActive = isGlobalEventActive;
                wasExpired = IsEventExpired;

                // Update debug info
                debugTimeRemaining = GetFormattedTimeRemaining();

                // Notify listeners of the time update
                OnTimeUpdated?.Invoke(this, EffectiveTimeRemaining);

                SaveTimerData();
            }
        }

        /// <summary>
        /// Ends current user participation session
        /// </summary>
        public void EndUserParticipation()
        {
            if (!hasUserStarted)
            {
                Debug.LogWarning("Cannot end user participation - user has not started yet!");
                return;
            }

            if (!isUserTimerActive)
            {
                Debug.LogWarning("User participation is already ended!");
                return;
            }

            var currentTime = EventTimeUtils.GetCurrentIST();

            // Set start time so that participation ends exactly at current time
            UserStartTime = currentTime.Subtract(timerConfig.UserParticipationDuration);
            SaveTimerData();

            Debug.Log($"User participation ended manually at {currentTime:yyyy-MM-dd HH:mm:ss} IST");

            // Force update to trigger events
            UpdateTimer();
        }

        /// <summary>
        /// Resets user timer (for testing)
        /// </summary>
        public void ResetUserTimer()
        {
            hasUserStarted = false;
            UserStartTime = DateTime.MinValue;
            SaveTimerData();
        }

        /// <summary>
        /// Gets time remaining in user-friendly format
        /// </summary>
        public string GetFormattedTimeRemaining()
        {
            var eventEndedMessage = LocalizationManager.Instance.Service.Get(timerConfig.ExpiredMessage);

            if (IsEventExpired)
                return eventEndedMessage;

            return EventTimeUtils.FormatTimeRemaining(EffectiveTimeRemaining);
        }

        /// <summary>
        /// Gets detailed time remaining breakdown
        /// </summary>
        public string GetDetailedTimeRemaining()
        {
            var eventEndedMessage = LocalizationManager.Instance.Service.Get(timerConfig.ExpiredMessage);

            if (IsEventExpired)
                return eventEndedMessage;

            return EventTimeUtils.FormatDetailedTimeRemaining(EffectiveTimeRemaining);
        }

        private void UpdateTimer()
        {
            var currentTime = EventTimeUtils.GetCurrentIST();

            // Update global event status
            UpdateGlobalEventStatus(currentTime);

            // Update user timer status
            UpdateUserTimerStatus(currentTime);

            // Calculate effective time remaining
            CalculateEffectiveTimeRemaining();

            // Update expired status
            UpdateExpiredStatus();

            // Trigger events for state changes
            TriggerStateChangeEvents();

            // Update debug info
            debugTimeRemaining = GetFormattedTimeRemaining();

            // Notify listeners
            OnTimeUpdated?.Invoke(this, EffectiveTimeRemaining);
        }

        private void UpdateGlobalEventStatus(DateTime currentTime)
        {
            if (isForceCompleted)
            {
                isGlobalEventActive = false;
                GlobalTimeRemaining = TimeSpan.Zero;
                return;
            }

            isGlobalEventActive = currentTime >= timerConfig.GlobalStartTimeIST &&
                                  currentTime <= timerConfig.GlobalEndTimeIST;

            if (isGlobalEventActive)
            {
                GlobalTimeRemaining = timerConfig.GlobalEndTimeIST - currentTime;
            }
            else
            {
                GlobalTimeRemaining = TimeSpan.Zero;
            }
        }

        private void UpdateUserTimerStatus(DateTime currentTime)
        {
            if (!timerConfig.UseUserTimer || !hasUserStarted)
            {
                isUserTimerActive = false;
                UserTimeRemaining = TimeSpan.Zero;
                return;
            }

            var userEndTime = UserStartTime.Add(timerConfig.UserParticipationDuration);
            isUserTimerActive = currentTime <= userEndTime;

            if (isUserTimerActive)
            {
                UserTimeRemaining = userEndTime - currentTime;
            }
            else
            {
                UserTimeRemaining = TimeSpan.Zero;
            }
        }

        private void CalculateEffectiveTimeRemaining()
        {
            if (isForceCompleted)
            {
                EffectiveTimeRemaining = TimeSpan.Zero;
                return;
            }

            if (!isGlobalEventActive)
            {
                EffectiveTimeRemaining = TimeSpan.Zero;
                return;
            }

            if (timerConfig.UseUserTimer && hasUserStarted && isUserTimerActive)
            {
                // Use the shorter of global or user timer
                EffectiveTimeRemaining = EventTimeUtils.GetShorterTimeSpan(GlobalTimeRemaining, UserTimeRemaining);
            }
            else
            {
                EffectiveTimeRemaining = GlobalTimeRemaining;
            }

            // Ensure we don't show negative time
            if (EffectiveTimeRemaining < TimeSpan.Zero)
            {
                EffectiveTimeRemaining = TimeSpan.Zero;
            }
        }

        private void UpdateExpiredStatus()
        {
            IsEventExpired = isForceCompleted || EffectiveTimeRemaining <= TimeSpan.Zero;
        }

        public static bool isCalledUserTimerEnded = false;

        private void TriggerStateChangeEvents()
        {
            // Global event state changes
            if (!wasGlobalActive && isGlobalEventActive)
            {
                OnGlobalEventStarted?.Invoke(this);
            }
            else if (wasGlobalActive && !isGlobalEventActive)
            {
                OnGlobalEventEnded?.Invoke(this);
            }

            // User timer state changes
            if (!wasUserActive && isUserTimerActive)
            {
                // User timer started is handled in StartUserParticipation()
            }
            else if (wasUserActive && !isUserTimerActive && hasUserStarted)
            {
                OnUserTimerEnded?.Invoke(this);
            }
            else if (UserTimeRemaining.TotalSeconds <= 0 && hasUserStarted && isGlobalEventActive && !isCalledUserTimerEnded)
            {
                isCalledUserTimerEnded = true;
                OnUserTimerEnded?.Invoke(this);
            }

            // Expired state change
            if (!wasExpired && IsEventExpired)
            {
                OnEventExpired?.Invoke(this);
            }

            // Update previous states
            wasGlobalActive = isGlobalEventActive;
            wasUserActive = isUserTimerActive;
            wasExpired = IsEventExpired;
        }

        private void SaveTimerData()
        {
            saveData = new EventTimerSaveData
            {
                hasUserStarted = this.hasUserStarted,
                userStartTimeBinary = this.hasUserStarted ? UserStartTime.ToBinary() : 0,
                isForceCompleted = this.isForceCompleted  // ADD THIS LINE
            };

            // Save to PlayerPrefs or your save system
            var json = JsonUtility.ToJson(saveData);
            PlayerPrefs.SetString($"EventTimer_{gameObject.name}", json);
            PlayerPrefs.Save();
        }

        private void LoadTimerData()
        {
            var json = PlayerPrefs.GetString($"EventTimer_{gameObject.name}", "");

            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    saveData = JsonUtility.FromJson<EventTimerSaveData>(json);
                    hasUserStarted = saveData.hasUserStarted;
                    isForceCompleted = saveData.isForceCompleted;  // ADD THIS LINE

                    if (hasUserStarted && saveData.userStartTimeBinary != 0)
                    {
                        UserStartTime = DateTime.FromBinary(saveData.userStartTimeBinary);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"Failed to load timer data: {e.Message}");
                }
            }
        }

        /// <summary>
        /// Gets timer info for debugging or display
        /// </summary>
        public EventTimerInfo GetTimerInfo()
        {
            return new EventTimerInfo
            {
                GlobalStartTime = timerConfig.GlobalStartTimeIST,
                GlobalEndTime = timerConfig.GlobalEndTimeIST,
                UserStartTime = UserStartTime,
                UserEndTime = hasUserStarted ? UserStartTime.Add(timerConfig.UserParticipationDuration) : DateTime.MinValue,
                IsGlobalActive = isGlobalEventActive,
                IsUserActive = isUserTimerActive,
                HasUserStarted = hasUserStarted,
                GlobalTimeRemaining = GlobalTimeRemaining,
                UserTimeRemaining = UserTimeRemaining,
                EffectiveTimeRemaining = EffectiveTimeRemaining,
                IsExpired = IsEventExpired,
                CurrentISTTime = EventTimeUtils.GetCurrentIST()
            };
        }

        private void OnDestroy()
        {
            SaveTimerData();
        }
        #endregion
    }
}
