using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nukebox.Games.EventSystem.Time.UI
{
    public class EventTimerUI :  MonoBehaviour
    {
        #region Variables
        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private Slider progressSlider;
        [SerializeField] private Button startParticipationButton;

        [Header("Display Settings")]
        [SerializeField] private bool showDetailedTime = false;
        [SerializeField] private bool showProgress = true;
        [SerializeField] private bool autoHideWhenExpired = false;

        [Header("Color Settings")]
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color warningColor = Color.yellow;
        [SerializeField] private Color criticalColor = Color.red;
        [SerializeField] private float warningThresholdHours = 24f;
        [SerializeField] private float criticalThresholdHours = 1f;

        private EventTimer eventTimer;
        private bool isInitialized;
        #endregion

        #region Methods
        private void Awake()
        {
            if (startParticipationButton != null)
            {
                startParticipationButton.onClick.AddListener(OnStartParticipationClicked);
            }
        }

        private void Start()
        {
            // Try to find EventTimer automatically
            if (eventTimer == null)
            {
                eventTimer = FindFirstObjectByType<EventTimer>();
            }

            if (eventTimer != null)
            {
                Initialize(eventTimer);
            }
        }

        /// <summary>
        /// Initialize with specific event timer
        /// </summary>
        public void Initialize(EventTimer timer)
        {
            if (isInitialized && eventTimer != null)
            {
                // Unsubscribe from previous timer
                eventTimer.OnTimeUpdated -= OnTimeUpdated;
                eventTimer.OnEventExpired -= OnEventExpired;
                eventTimer.OnUserTimerStarted -= OnUserTimerStarted;
            }

            eventTimer = timer;

            if (eventTimer != null)
            {
                eventTimer.OnTimeUpdated += OnTimeUpdated;
                eventTimer.OnEventExpired += OnEventExpired;
                eventTimer.OnUserTimerStarted += OnUserTimerStarted;

                isInitialized = true;
                UpdateDisplay();
            }
        }

        private void OnTimeUpdated(EventTimer timer, TimeSpan timeRemaining)
        {
            UpdateDisplay();
        }

        private void OnEventExpired(EventTimer timer)
        {
            UpdateDisplay();

            if (autoHideWhenExpired)
            {
                gameObject.SetActive(false);
            }
        }

        private void OnUserTimerStarted(EventTimer timer)
        {
            UpdateStartButton();
        }

        private void UpdateDisplay()
        {
            if (eventTimer == null) return;

            UpdateTimerText();
            UpdateStatusText();
            UpdateProgressSlider();
            UpdateStartButton();
            UpdateColors();
        }

        private void UpdateTimerText()
        {
            if (timerText == null) return;

            string timeText = showDetailedTime ?
                eventTimer.GetDetailedTimeRemaining() :
                eventTimer.GetFormattedTimeRemaining();

            timerText.text = timeText;
        }

        private void UpdateStatusText()
        {
            if (statusText == null) return;

            if (eventTimer.IsEventExpired)
            {
                statusText.text = "Event Ended";
            }
            else if (!eventTimer.IsGlobalEventActive)
            {
                statusText.text = "Event Not Started";
            }
            else if (!eventTimer.HasUserStarted)
            {
                statusText.text = "Ready to Start";
            }
            else if (eventTimer.IsUserTimerActive)
            {
                statusText.text = "Participation Active";
            }
            else
            {
                statusText.text = "Participation Ended";
            }
        }

        private void UpdateProgressSlider()
        {
            if (!showProgress || progressSlider == null) return;

            float progress = 0f;

            if (eventTimer.HasUserStarted && eventTimer.IsUserTimerActive)
            {
                // Show user timer progress
                var totalUserTime = eventTimer.UserTimeRemaining + (EventTimeUtils.GetCurrentIST() - eventTimer.UserStartTime);
                var userParticipationDuration = TimeSpan.FromHours(48); // Get from config
                progress = 1f - (float)(eventTimer.UserTimeRemaining.TotalSeconds / userParticipationDuration.TotalSeconds);
            }
            else if (eventTimer.IsGlobalEventActive)
            {
                // Show global timer progress
                var totalGlobalTime = eventTimer.GlobalTimeRemaining + (EventTimeUtils.GetCurrentIST() - eventTimer.GetTimerInfo().GlobalStartTime);
                var globalDuration = eventTimer.GetTimerInfo().GlobalEndTime - eventTimer.GetTimerInfo().GlobalStartTime;
                progress = 1f - (float)(eventTimer.GlobalTimeRemaining.TotalSeconds / globalDuration.TotalSeconds);
            }

            progressSlider.value = Mathf.Clamp01(progress);
        }

        private void UpdateStartButton()
        {
            if (startParticipationButton == null) return;

            bool shouldShowButton = eventTimer.IsGlobalEventActive &&
                                  !eventTimer.HasUserStarted &&
                                  !eventTimer.IsEventExpired;

            startParticipationButton.gameObject.SetActive(shouldShowButton);
        }

        private void UpdateColors()
        {
            if (timerText == null) return;

            Color targetColor = normalColor;

            if (eventTimer.IsEventExpired)
            {
                targetColor = criticalColor;
            }
            else if (eventTimer.EffectiveTimeRemaining.TotalHours <= criticalThresholdHours)
            {
                targetColor = criticalColor;
            }
            else if (eventTimer.EffectiveTimeRemaining.TotalHours <= warningThresholdHours)
            {
                targetColor = warningColor;
            }

            timerText.color = targetColor;
        }

        private void OnStartParticipationClicked()
        {
            if (eventTimer != null && eventTimer.IsGlobalEventActive && !eventTimer.HasUserStarted)
            {
                eventTimer.StartUserParticipation();
            }
        }

        private void OnDestroy()
        {
            if (eventTimer != null)
            {
                eventTimer.OnTimeUpdated -= OnTimeUpdated;
                eventTimer.OnEventExpired -= OnEventExpired;
                eventTimer.OnUserTimerStarted -= OnUserTimerStarted;
            }

            if (startParticipationButton != null)
            {
                startParticipationButton.onClick.RemoveListener(OnStartParticipationClicked);
            }
        }
        #endregion
    }
}
