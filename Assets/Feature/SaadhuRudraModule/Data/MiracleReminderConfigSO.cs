using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.Feature.SaadhuRudraModule.Data {
    [CreateAssetMenu(fileName = "MiracleReminderConfig", menuName = "Game/Miracle Reminder Config")]
    public class MiracleReminderConfigSO : FirebaseAsset {
        #region Variables
        [Header("System Activation")]
        [Tooltip("Divinity level from which reminders start")]
        [Range(0, 10)]
        public int unlockDivinityLevel = 1;

        [Tooltip("Duration to wait after fresh launch before showing reminders (seconds)")]
        [Range(10f, 300f)]
        public float triggerDelayDuration = 60f;

        [Header("Reminder Timing")]
        [Tooltip("Duration each reminder stays active on screen (seconds)")]
        [Range(5f, 60f)]
        public float reminderActiveDuration = 15f;

        [Tooltip("Cooldown between different reminders (seconds)")]
        [Range(10f, 120f)]
        public float reminderCooldownDuration = 30f;

        [Tooltip("Duration to pause all reminders when any booster is in final cooldown (seconds)")]
        [Range(10f, 60f)]
        public float pauseRemindersDuration = 30f;

        [Header("Priority Configuration")]
        [Tooltip("Priority order for reminder display (0 = highest priority)")]
        public MiracleType[] priorityOrder = {
            MiracleType.RudraAarti,
            MiracleType.SevaShakti,
            MiracleType.BhaktAakarshan
        };

        [Header("UI Localization")]
        [Tooltip("Localization key for 'Now Available' header")]
        public string headerLocalizationKey = "miracle_reminder_header";

        [Tooltip("Default header text if localization fails")]
        public string defaultHeaderText = "Now Available!";

        [Header("Debug Settings")]
        [Tooltip("Enable debug logs for reminder system")]
        public bool enableDebugLogs = false;

        [Tooltip("Skip initial delay in debug builds")]
        public bool skipInitialDelayInDebug = false;

        [Header("Analytics")]
        [Tooltip("Enable analytics tracking for reminders")]
        public bool enableAnalytics = true;

        [Header("Ad Integration")]
        [Tooltip("Retry ad loading if not available")]
        public bool retryAdLoading = true;

        [Tooltip("Time to wait before retrying ad load (seconds)")]
        [Range(1f, 10f)]
        public float adRetryDelay = 3f;
        #endregion

        #region Methods

        #region Validation
#if UNITY_EDITOR
        private void OnValidate() {
            // Ensure priority order contains all miracle types
            if (priorityOrder == null || priorityOrder.Length == 0) {
                priorityOrder = new MiracleType[] {
                    MiracleType.RudraAarti,
                    MiracleType.SevaShakti,
                    MiracleType.BhaktAakarshan
                };
            }

            // Ensure no duplicates in priority order
            var uniqueTypes = new System.Collections.Generic.HashSet<MiracleType>();
            var validOrder = new System.Collections.Generic.List<MiracleType>();

            foreach (var type in priorityOrder) {
                if (uniqueTypes.Add(type)) {
                    validOrder.Add(type);
                }
            }

            priorityOrder = validOrder.ToArray();

            // Clamp values to reasonable ranges
            unlockDivinityLevel = Mathf.Clamp(unlockDivinityLevel, 0, 10);
            triggerDelayDuration = Mathf.Clamp(triggerDelayDuration, 10f, 300f);
            reminderActiveDuration = Mathf.Clamp(reminderActiveDuration, 5f, 60f);
            reminderCooldownDuration = Mathf.Clamp(reminderCooldownDuration, 10f, 120f);
            pauseRemindersDuration = Mathf.Clamp(pauseRemindersDuration, 10f, 60f);
        }

        [ContextMenu("Reset to Default Values")]
        public void ResetToDefaults() {
            unlockDivinityLevel = 1;
            triggerDelayDuration = 60f;
            reminderActiveDuration = 15f;
            reminderCooldownDuration = 30f;
            pauseRemindersDuration = 30f;
            priorityOrder = new MiracleType[] {
                MiracleType.RudraAarti,
                MiracleType.SevaShakti,
                MiracleType.BhaktAakarshan
            };
            headerLocalizationKey = "miracle_reminder_header";
            defaultHeaderText = "Now Available!";
            enableDebugLogs = false;
            skipInitialDelayInDebug = false;
            enableAnalytics = true;
            retryAdLoading = true;
            adRetryDelay = 3f;
        }

        [ContextMenu("Validate Configuration")]
        public void ValidateConfiguration() {
            string issues = "";

            if (priorityOrder == null || priorityOrder.Length == 0) {
                issues += "- Priority order is empty\n";
            }

            if (reminderActiveDuration <= 0) {
                issues += "- Reminder active duration must be positive\n";
            }

            if (reminderCooldownDuration <= 0) {
                issues += "- Reminder cooldown duration must be positive\n";
            }

            if (string.IsNullOrEmpty(defaultHeaderText)) {
                issues += "- Default header text is empty\n";
            }

            if (string.IsNullOrEmpty(headerLocalizationKey)) {
                issues += "- Header localization key is empty\n";
            }

            if (string.IsNullOrEmpty(issues)) {
                Debug.Log("[MiracleReminderConfig] Configuration is valid!");
            } else {
                Debug.LogWarning($"[MiracleReminderConfig] Configuration issues found:\n{issues}");
            }
        }
#endif
        #endregion

        #region Runtime Helpers
        public MiracleReminderConfig ToRuntimeConfig() {
            return new MiracleReminderConfig {
                unlockDivinityLevel = this.unlockDivinityLevel,
                triggerDelayDuration = Application.isEditor && skipInitialDelayInDebug ? 5f : this.triggerDelayDuration,
                reminderActiveDuration = this.reminderActiveDuration,
                reminderCooldownDuration = this.reminderCooldownDuration,
                pauseRemindersDuration = this.pauseRemindersDuration,
                priorityOrder = (MiracleType[])this.priorityOrder.Clone(),
                headerLocalizationKey = this.headerLocalizationKey,
                defaultHeaderText = this.defaultHeaderText
            };
        }

        public bool ShouldLogDebug() {
            return enableDebugLogs || Debug.isDebugBuild;
        }

        public int GetPriority(MiracleType miracleType) {
            for (int i = 0; i < priorityOrder.Length; i++) {
                if (priorityOrder[i] == miracleType) {
                    return i;
                }
            }
            return int.MaxValue; // Lowest priority if not found
        }

        public bool IsHigherPriority(MiracleType typeA, MiracleType typeB) {
            return GetPriority(typeA) < GetPriority(typeB);
        }
        #endregion

        #endregion
    }
}
