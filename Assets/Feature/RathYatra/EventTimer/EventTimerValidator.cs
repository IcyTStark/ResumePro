using System;
using UnityEngine;

namespace Nukebox.Games.EventSystem.Time
{
    /// <summary>
    /// Utilities for validating and testing event timers
    /// </summary>
    public static class EventTimerValidator
    {
        #region Variables
        #endregion

        #region Methods
        /// <summary>
        /// Validates timer configuration
        /// </summary>
        public static ValidationResult ValidateTimerConfig(EventTimerConfig config)
        {
            var result = new ValidationResult();

            if (config == null)
            {
                result.AddError("Timer configuration is null");
                return result;
            }

            try
            {
                var startTime = config.GlobalStartTimeIST;
                var endTime = config.GlobalEndTimeIST;
                var currentTime = EventTimeUtils.GetCurrentIST();

                // Check if end time is after start time
                if (endTime <= startTime)
                {
                    result.AddError("End time must be after start time");
                }

                // Check if event duration is reasonable (at least 1 hour, max 365 days)
                var duration = endTime - startTime;
                if (duration.TotalHours < 1)
                {
                    result.AddWarning("Event duration is less than 1 hour");
                }
                else if (duration.TotalDays > 365)
                {
                    result.AddWarning("Event duration is more than 365 days");
                }

                // Check user participation duration
                var userDuration = config.UserParticipationDuration;
                if (userDuration.TotalMinutes < 1)
                {
                    result.AddError("User participation duration must be at least 1 minute");
                }
                else if (userDuration > duration)
                {
                    result.AddWarning("User participation duration is longer than total event duration");
                }

                // Check if event has already ended
                if (endTime < currentTime)
                {
                    result.AddWarning("Event has already ended");
                }
                else if (startTime > currentTime)
                {
                    result.AddInfo($"Event will start in {EventTimeUtils.FormatTimeRemaining(startTime - currentTime)}");
                }
                else
                {
                    result.AddInfo($"Event is currently active, ends in {EventTimeUtils.FormatTimeRemaining(endTime - currentTime)}");
                }
            }
            catch (Exception e)
            {
                result.AddError($"Error validating configuration: {e.Message}");
            }

            return result;
        }

        /// <summary>
        /// Creates a test timer configuration for development
        /// </summary>
        public static EventTimerConfig CreateTestConfig(TimeSpan eventDuration, TimeSpan userDuration)
        {
            var config = ScriptableObject.CreateInstance<EventTimerConfig>();

            var startTime = EventTimeUtils.GetCurrentIST().AddMinutes(1); // Start in 1 minute
            var endTime = startTime.Add(eventDuration);

            // Use reflection or direct field assignment in editor
            var startTimeField = typeof(EventTimerConfig).GetField("globalStartTime",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var endTimeField = typeof(EventTimerConfig).GetField("globalEndTime",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var userHoursField = typeof(EventTimerConfig).GetField("userParticipationHours",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            startTimeField?.SetValue(config, startTime.ToString("yyyy-MM-dd HH:mm:ss"));
            endTimeField?.SetValue(config, endTime.ToString("yyyy-MM-dd HH:mm:ss"));
            userHoursField?.SetValue(config, (float)userDuration.TotalHours);

            return config;
        }

        #endregion
    }
}
