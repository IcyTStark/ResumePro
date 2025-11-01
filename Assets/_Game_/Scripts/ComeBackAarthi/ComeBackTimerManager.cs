using System;
using NaughtyAttributes;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;
using Utils.Timer;

namespace Nukebox.Games.ComeBackAarthi
{

    public class ComeBackTimerManager : MonoBehaviour
    {
        private ComeBackAarthiFirebaseData firebaseData;
        private UtcTimerUtility currentTimer;
        private Action<ComeBackAarthiData> onEventStarted;
        private Action<ComeBackAarthiData> onEventEnded;

        ISignalManager signalManager;
        private void OnEnable()
        {
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            signalManager?.AddListener<ResetComebackAarthi>(OnResetComebackAarthi);
        }

        private void OnDisable()
        {
            signalManager?.RemoveListener<ResetComebackAarthi>(OnResetComebackAarthi);

        }

        private void OnResetComebackAarthi(ResetComebackAarthi aarthi)
        {
            ResetAllEventsForToday();
        }

        /// <summary>
        /// Creates a new ComeBackTimerManager instance
        /// </summary>
        public static ComeBackTimerManager CreateManager(ComeBackAarthiFirebaseData firebaseData,
            Action<ComeBackAarthiData> onEventStarted, Action<ComeBackAarthiData> onEventEnded)
        {
            if (firebaseData == null)
            {
                Debug.LogError("Firebase data is null");
                return null;
            }

            GameObject managerObject = new GameObject("ComeBackTimerManager");
            ComeBackTimerManager manager = managerObject.AddComponent<ComeBackTimerManager>();

            manager.firebaseData = firebaseData;
            manager.onEventStarted = onEventStarted;
            manager.onEventEnded = onEventEnded;

            //manager.StartNextEvent();
            return manager;
        }

        public void StartNextEvent()
        {
            if (firebaseData == null || firebaseData.ComeBackAarthiData == null || firebaseData.ComeBackAarthiData.Count == 0)
            {
                Debug.LogWarning("No events to process");
                return;
            }

            ComeBackAarthiData nearestEvent = FindNearestEvent();
            if (nearestEvent == null)
            {
                Debug.Log("No available events found for today");
                return;
            }

            SetupEventTimer(nearestEvent);
        }

        private ComeBackAarthiData FindNearestEvent()
        {
            DateTime currentTime = DateTime.Now;
            ComeBackAarthiData nearestEvent = null;
            TimeSpan shortestWait = TimeSpan.MaxValue;

            foreach (var eventData in firebaseData.ComeBackAarthiData)
            {
                // Skip if event was already activated today (unless it's a full sequence)
                if (IsEventActivatedToday(eventData.aarthiName))
                    continue;

                DateTime startTime = ConvertToDateTime(eventData.startTime);
                DateTime endTime = ConvertToDateTime(eventData.endTime);

                // Handle next day events (e.g., 11 PM to 2 AM)
                if (endTime <= startTime)
                    endTime = endTime.AddDays(1);

                TimeSpan waitTime;

                // If currently in active period
                if (currentTime >= startTime && currentTime <= endTime)
                {
                    return eventData; // Return immediately - this is active now
                }
                // If event is later today
                else if (currentTime < startTime)
                {
                    waitTime = startTime - currentTime;
                }
                // If event is tomorrow
                else
                {
                    DateTime tomorrowStart = startTime.AddDays(1);
                    waitTime = tomorrowStart - currentTime;
                }

                if (waitTime < shortestWait)
                {
                    shortestWait = waitTime;
                    nearestEvent = eventData;
                }
            }

            return nearestEvent;
        }

        private void SetupEventTimer(ComeBackAarthiData eventData)
        {
            //try
            //{
                DateTime currentTime = DateTime.Now;
                DateTime startTime = ConvertToDateTime(eventData.startTime);
                DateTime endTime = ConvertToDateTime(eventData.endTime);

                // Handle next day events
                if (endTime <= startTime)
                    endTime = endTime.AddDays(1);

                // If event is for tomorrow (current time has passed today's end time)
                if (currentTime > endTime)
                {
                    startTime = startTime.AddDays(1);
                    endTime = endTime.AddDays(1);
                }

                // Check if we're currently in the active period
                if (currentTime >= startTime && currentTime <= endTime)
                {
                    // Already active - trigger immediately
                    OnEventStarted(eventData);
                }
                else
                {
                    // Wait until start time
                    Debug.Log($"Waiting for event '{eventData.aarthiName}' to start at {startTime}");

                    currentTimer = UtcTimerUtility.CreateTimer(
                        startTime.ToUniversalTime(),
                        null,
                        () => OnEventStarted(eventData)
                    );
                }
            //}
            //catch (Exception ex)
            //{
            //    Debug.LogError($"Error setting up event timer for {eventData.aarthiName}: {ex.Message}");
            //}
        }

        private void OnEventStarted(ComeBackAarthiData eventData)
        {
            //try
            //{
                // Save that this event was activated
                //SaveEventActivation(eventData.aarthiName);

                // Trigger callback
                onEventStarted?.Invoke(eventData);

                Debug.Log($"Event Started: {eventData.aarthiName}");

                // Calculate end time for this event
                DateTime endTime = ConvertToDateTime(eventData.endTime);
                DateTime startTime = ConvertToDateTime(eventData.startTime);

                // Handle next day events
                if (endTime <= startTime)
                    endTime = endTime.AddDays(1);

                // If we're already past today's end time, it means this event runs tomorrow
                if (DateTime.Now > endTime)
                    endTime = endTime.AddDays(1);

                // Set timer for when this event ends
                currentTimer = UtcTimerUtility.CreateTimer(
                    endTime.ToUniversalTime(),
                    null,
                    () => OnEventEnded(eventData)
                );
            //}
            //catch (Exception ex)
            //{
            //    Debug.LogError($"Error in OnEventStarted for {eventData.aarthiName}: {ex.Message}");
            //}
        }

        private void OnEventEnded(ComeBackAarthiData eventData)
        {
            try
            {
                // Trigger callback
                onEventEnded?.Invoke(eventData);

                Debug.Log($"Event Ended: {eventData.aarthiName}");

                // Start the next event
                StartNextEvent();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error in OnEventEnded for {eventData.aarthiName}: {ex.Message}");
            }
        }

        private DateTime ConvertToDateTime(TimeFormat timeFormat)
        {
            DateTime today = DateTime.Today;
            int hour = timeFormat.hour;        

            return new DateTime(today.Year, today.Month, today.Day, hour, timeFormat.min, 0);
        }

        #region Local Storage
        public void SaveEventActivation(string eventName)
        {
            string key = $"Event_{eventName}_LastActivated";
            string activationTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            PlayerPrefs.SetString(key, activationTime);
            PlayerPrefs.Save();

            Debug.Log($"Saved activation: {eventName} at {activationTime}");
        }

        public bool IsEventActivatedToday(string eventName)
        {
            string key = $"Event_{eventName}_LastActivated";
            string lastActivatedStr = PlayerPrefs.GetString(key, "");

            if (string.IsNullOrEmpty(lastActivatedStr))
                return false;

            if (DateTime.TryParse(lastActivatedStr, out DateTime lastActivated))
            {
                string today = DateTime.Now.ToString("yyyy-MM-dd");
                string activatedDay = lastActivated.ToString("yyyy-MM-dd");
                return today == activatedDay;
            }

            return false;
        }

        [Button]
        public void ResetAllEventsForToday()
        {
            if (firebaseData?.ComeBackAarthiData == null) return;

            foreach (var eventData in firebaseData.ComeBackAarthiData)
            {
                string key = $"Event_{eventData.aarthiName}_LastActivated";
                PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();

            Debug.Log("All events reset for today");   

#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
    Application.Quit();
#endif
        }

        /// <summary>
        /// Check if a specific event was activated today
        /// </summary>
        public bool WasEventActivatedToday(string eventName)
        {
            return IsEventActivatedToday(eventName);
        }

        /// <summary>
        /// Get the last activation time for an event
        /// </summary>
        public DateTime? GetLastActivationTime(string eventName)
        {
            string key = $"Event_{eventName}_LastActivated";
            string lastActivatedStr = PlayerPrefs.GetString(key, "");

            if (DateTime.TryParse(lastActivatedStr, out DateTime lastActivated))
                return lastActivated;

            return null;
        }

        /// <summary>
        /// Get activation info for debugging
        /// </summary>
        public void LogAllActivations()
        {
            if (firebaseData?.ComeBackAarthiData == null) return;

            Debug.Log("=== Event Activation Status ===");
            foreach (var eventData in firebaseData.ComeBackAarthiData)
            {
                DateTime? lastActivation = GetLastActivationTime(eventData.aarthiName);
                bool activatedToday = IsEventActivatedToday(eventData.aarthiName);

                string status = lastActivation.HasValue
                    ? $"Last: {lastActivation.Value:yyyy-MM-dd HH:mm:ss}, Today: {activatedToday}"
                    : "Never activated";

                Debug.Log($"{eventData.aarthiName}: {status}");
            }
        }

        /// <summary>
        /// Manually stop the current timer
        /// </summary>
        public void StopCurrentTimer()
        {
            if (currentTimer != null)
            {
                currentTimer.StopTimer();
                currentTimer = null;
                Debug.Log("Current timer stopped manually");
            }
        }
        #endregion

        private void OnDestroy()
        {
            if (currentTimer != null)
            {
                currentTimer.StopTimer();
                currentTimer = null;
            }
        }
    }
}   
