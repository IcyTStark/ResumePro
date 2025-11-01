using UnityEngine;

namespace Nukebox.Games.Feature.SaadhuRudraModule.Data {
    [System.Serializable]
    public class MiracleReminderData {
        #region Variables
        public MiracleType miracleType;
        public bool isActive;
        public float remainingDisplayTime;
        public float timeoutDuration;
        public bool isInCooldown;
        public float cooldownRemainingTime;
        #endregion

        #region Contructor
        public MiracleReminderData(MiracleType type, float timeoutDuration) {
            this.miracleType = type;
            this.timeoutDuration = timeoutDuration;
            this.isActive = false;
            this.remainingDisplayTime = 0f;
            this.isInCooldown = false;
            this.cooldownRemainingTime = 0f;
        }
        #endregion

        #region Methods
        #endregion
    }

    [System.Serializable]
    public class MiracleReminderConfig {
        [Header("Timing Configuration")]
        [Tooltip("Divinity level from which reminders start")]
        public int unlockDivinityLevel = 1;

        [Tooltip("Duration to wait after fresh launch before showing reminders")]
        public float triggerDelayDuration = 60f;

        [Tooltip("Duration each reminder stays active on screen")]
        public float reminderActiveDuration = 15f;

        [Tooltip("Cooldown between reminders")]
        public float reminderCooldownDuration = 30f;

        [Tooltip("Duration to pause all reminders when any booster is in final cooldown")]
        public float pauseRemindersDuration = 30f;

        [Header("Priority Configuration")]
        [Tooltip("Priority order for reminder display (0 = highest priority)")]
        public MiracleType[] priorityOrder = {
            MiracleType.RudraAarti,
            MiracleType.SevaShakti,
            MiracleType.BhaktAakarshan
        };

        [Header("UI Configuration")]
        [Tooltip("Localization key for 'Now Available' header")]
        public string headerLocalizationKey = "miracle_reminder_header";

        [Tooltip("Default header text if localization fails")]
        public string defaultHeaderText = "Now Available!";
    }

    // Signals
    public class ShowMiracleReminderSignal {
        public MiracleType miracleType;
        public string headerText;
        public string titleText;
        public Sprite iconSprite;
        public Sprite multiplierSprite;
        public float timeoutDuration;
        public MiracleConfig miracleConfig;
    }

    public class HideMiracleReminderSignal {
        // Empty signal
    }

    public class MiracleReminderTimeoutSignal {
        public MiracleType miracleType;
    }

    public class MiracleReminderAdClickedSignal {
        public MiracleType miracleType;
    }
}
