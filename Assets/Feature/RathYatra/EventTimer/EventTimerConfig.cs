using System;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.EventSystem.Time
{
    /// <summary>
    /// Configuration for event timing - supports both global and user-specific timers
    /// </summary>
    [CreateAssetMenu(fileName = "EventTimerConfig", menuName = "Event System/Timer Configuration")]
    public class EventTimerConfig : FirebaseAsset
    {
        #region Variables
        [Header("Global Event Window")]
        [SerializeField] private string globalStartTime = "2024-06-25 08:00:00"; // IST format
        [SerializeField] private string globalEndTime = "2024-07-06 07:59:00";   // IST format

        [Header("User Participation Window")]
        [SerializeField] private float userParticipationHours = 48f;
        [SerializeField] private bool useUserTimer = true;

        [Header("Timer Display Settings")]
        [SerializeField] private bool showDays = true;
        [SerializeField] private bool showSeconds = true;
        [SerializeField] private string expiredMessage = "Event Ended";

        // Cached values
        private DateTime? _globalStartTimeIST;
        private DateTime? _globalEndTimeIST;
        #endregion

        #region Methods
        /// <summary>
        /// Global event start time in IST
        /// </summary>
        public DateTime GlobalStartTimeIST
        {
            get
            {
                if (!_globalStartTimeIST.HasValue)
                {
                    if (!EventTimeUtils.TryParseISTDateTime(globalStartTime, out var startTime))
                    {
                        Debug.LogError($"Invalid global start time format: {globalStartTime}");
                        startTime = DateTime.Now;
                    }
                    _globalStartTimeIST = startTime;
                }
                return _globalStartTimeIST.Value;
            }
        }

        /// <summary>
        /// Global event end time in IST
        /// </summary>
        public DateTime GlobalEndTimeIST
        {
            get
            {
                if (!_globalEndTimeIST.HasValue)
                {
                    if (!EventTimeUtils.TryParseISTDateTime(globalEndTime, out var endTime))
                    {
                        Debug.LogError($"Invalid global end time format: {globalEndTime}");
                        endTime = DateTime.Now.AddDays(1);
                    }
                    _globalEndTimeIST = endTime;
                }
                return _globalEndTimeIST.Value;
            }
        }

        /// <summary>
        /// User participation duration
        /// </summary>
        public TimeSpan UserParticipationDuration => TimeSpan.FromHours(userParticipationHours);

        /// <summary>
        /// Whether to use user-specific timer
        /// </summary>
        public bool UseUserTimer => useUserTimer;

        /// <summary>
        /// Display settings
        /// </summary>
        public bool ShowDays => showDays;
        public bool ShowSeconds => showSeconds;
        public string ExpiredMessage => expiredMessage;

        /// <summary>
        /// Validates the timer configuration
        /// </summary>
        public bool IsValid()
        {
            try
            {
                var start = GlobalStartTimeIST;
                var end = GlobalEndTimeIST;
                return end > start && userParticipationHours > 0;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Gets global event duration
        /// </summary>
        public TimeSpan GetGlobalDuration()
        {
            return GlobalEndTimeIST - GlobalStartTimeIST;
        }

        private void OnValidate()
        {
            // Clear cached values when configuration changes in editor
            _globalStartTimeIST = null;
            _globalEndTimeIST = null;
        }
        #endregion
    }
}
