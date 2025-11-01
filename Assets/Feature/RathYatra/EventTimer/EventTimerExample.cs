using System;
using Nukebox.Games.EventSystem.Time.UI;
using UnityEngine;

namespace Nukebox.Games.EventSystem.Time.Example
{
    public class EventTimerExample :  MonoBehaviour
    {
        #region Variables
        [Header("Timer Setup")]
        [SerializeField] private EventTimerConfig timerConfig;
        [SerializeField] private bool createTestConfig = false;

        private EventTimer eventTimer;
        private EventTimerUI timerUI;
        #endregion

        #region Methods
        private void Start()
        {
            SetupTimer();
            SetupUI();
            SubscribeToEvents();
        }

        private void SetupTimer()
        {
            if (createTestConfig || timerConfig == null)
            {
                // Create a test configuration
                timerConfig = EventTimerValidator.CreateTestConfig(
                    eventDuration: TimeSpan.FromMinutes(10), // 10 minute event for testing
                    userDuration: TimeSpan.FromMinutes(5)    // 5 minute user timer
                );
            }

            // Create timer component
            eventTimer = gameObject.AddComponent<EventTimer>();

            // Set configuration via reflection (in production, you'd set this in inspector)
            var configField = typeof(EventTimer).GetField("timerConfig",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            configField?.SetValue(eventTimer, timerConfig);
        }

        private void SetupUI()
        {
            // Create UI GameObject
            var uiGO = new GameObject("TimerUI");
            uiGO.transform.SetParent(transform);

            timerUI = uiGO.AddComponent<EventTimerUI>();
            timerUI.Initialize(eventTimer);
        }

        private void SubscribeToEvents()
        {
            eventTimer.OnGlobalEventStarted += (timer) => Debug.Log("Global event started!");
            eventTimer.OnGlobalEventEnded += (timer) => Debug.Log("Global event ended!");
            eventTimer.OnUserTimerStarted += (timer) => Debug.Log("User timer started!");
            eventTimer.OnUserTimerEnded += (timer) => Debug.Log("User timer ended!");
            eventTimer.OnEventExpired += (timer) => Debug.Log("Event expired!");
            eventTimer.OnTimeUpdated += (timer, timeRemaining) =>
            {
                // Update your game logic here
                Debug.Log($"Time remaining: {timer.GetFormattedTimeRemaining()}");
            };
        }

        // Example interaction methods for testing
        [ContextMenu("Start User Participation")]
        private void StartUserParticipation()
        {
            eventTimer?.StartUserParticipation();
        }

        [ContextMenu("Force Expire User Timer")]
        private void ForceExpireUserTimer()
        {
            eventTimer?.ForceExpireUserTimer();
        }

        [ContextMenu("Reset User Timer")]
        private void ResetUserTimer()
        {
            eventTimer?.ResetUserTimer();
        }

        [ContextMenu("Show Timer Info")]
        private void ShowTimerInfo()
        {
            if (eventTimer != null)
            {
                var info = eventTimer.GetTimerInfo();
                Debug.Log($"Timer Info:\n{info}");
            }
        }

        [ContextMenu("Validate Configuration")]
        private void ValidateConfiguration()
        {
            if (timerConfig != null)
            {
                var result = EventTimerValidator.ValidateTimerConfig(timerConfig);
                Debug.Log($"Validation Result:\n{result}");
            }
        }
        #endregion
    }
}
