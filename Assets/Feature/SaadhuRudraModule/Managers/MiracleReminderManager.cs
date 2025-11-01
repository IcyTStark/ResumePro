using System.Collections.Generic;
using System.Linq;

using Nukebox.Games.Ads;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.Feature.SaadhuRudraModule.Data;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Localization.Core;
using Nukebox.Games.Localization.Mono;

using UnityEngine;

using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Feature.SaadhuRudraModule.Managers {
	public class MiracleReminderManager : MonoBehaviour {
		private const float REMINDER_CHECK_DELAY = 0.2f;
		#region Variables
		[Header("Configuration")]
		[SerializeField] private MiracleReminderConfigSO configSO;
		[SerializeField] private SaadhuRudraConfigSO saadhuConfig;

		private Dictionary<MiracleType, MiracleReminderData> reminderData;
		private ISignalManager signalManager;
		private ILocalizationService localizationService;
		private TempleBoosterManager boosterManager;

		private bool isSystemActive = false;
		private bool hasTriggeredInitialDelay = false;
		private float initialDelayTimer = 0f;
		private bool isAnyReminderActive = false;
		private float globalCooldownTimer = 0f;
		private bool isPausedDueToCooldown = false;

		// Cycle tracking
		private int currentCycleIndex = 0;
		private bool hasShownAnyReminder = false;
		#endregion

		#region Unity Methods
		private void Awake() {
			_ = StaticCoroutineScheduler.StaticCoroutineScheduler.Schedule(() => Initialize(), 1f);
		}

		private void Start() {
			StartReminderSystem();
		}

		private void OnDestroy() {
			Cleanup();
		}
		#endregion

		#region Initialization
		private void Initialize() {
			signalManager = ServiceLocator.GetService<ISignalManager>();
			localizationService = LocalizationManager.Instance.Service;
			boosterManager = ServiceLocator.GetService<TempleBoosterManager>();

			reminderData = new Dictionary<MiracleType, MiracleReminderData>();

			// Initialize reminder data for each miracle type
			foreach (var miracleType in configSO.priorityOrder) {
				reminderData[miracleType] = new MiracleReminderData(miracleType, configSO.reminderActiveDuration);
			}

			SetupSignalListeners();
			ServiceLocator.RegisterService(this);
		}

		private void SetupSignalListeners() {
			signalManager?.AddListener<OnDivinityLevelIncreased>(OnDivinityLevelChanged);
			signalManager?.AddListener<OnBoosterStateChanged>(OnBoosterStateChanged);
			signalManager?.AddListener<MiracleReminderTimeoutSignal>(OnReminderTimeout);
			signalManager?.AddListener<MiracleReminderAdClickedSignal>(OnReminderAdClicked);
			signalManager?.AddListener<OpenSaadhuRudraPopupSignal>(OnSaadhuPopupOpened);

			// Add this new subscription for ads watched from main popup
			signalManager?.AddListener<Nukebox.Games.Feature.SaadhuRudraModule.UI.HideMiracleReminderSignal>(OnHideMiracleReminder);
		}

		private void Cleanup() {
			signalManager?.RemoveListener<OnDivinityLevelIncreased>(OnDivinityLevelChanged);
			signalManager?.RemoveListener<OnBoosterStateChanged>(OnBoosterStateChanged);
			signalManager?.RemoveListener<MiracleReminderTimeoutSignal>(OnReminderTimeout);
			signalManager?.RemoveListener<MiracleReminderAdClickedSignal>(OnReminderAdClicked);
			signalManager?.RemoveListener<OpenSaadhuRudraPopupSignal>(OnSaadhuPopupOpened);
			signalManager?.RemoveListener<Nukebox.Games.Feature.SaadhuRudraModule.UI.HideMiracleReminderSignal>(OnHideMiracleReminder);

			CancelInvoke(nameof(ReminderUpdateLoop));
		}
		#endregion

		#region Public Methods
		public void StartReminderSystem() {
			if (!CanActivateReminderSystem()) {
				Debug.Log("[MiracleReminderManager] Cannot activate reminder system - requirements not met");
				return;
			}

			CancelInvoke(nameof(ReminderUpdateLoop));

			isSystemActive = true;
			lastTime = Time.time;

			InvokeRepeating(nameof(ReminderUpdateLoop), 0, REMINDER_CHECK_DELAY);

			Debug.Log("[MiracleReminderManager] Reminder system started");
		}

		public void StopReminderSystem() {
			isSystemActive = false;
			HideCurrentReminder();

			CancelInvoke(nameof(ReminderUpdateLoop));

			Debug.Log("[MiracleReminderManager] Reminder system stopped");
		}

		public bool IsReminderActive(MiracleType miracleType) {
			return reminderData.ContainsKey(miracleType) && reminderData[miracleType].isActive;
		}

		public bool IsAnyReminderActive() {
			return isAnyReminderActive;
		}
		#endregion

		#region Core Logic
		private bool CanActivateReminderSystem() {
			var gameData = SaveSystemHelper.GameData.Data;
			return gameData.divinityLevel >= configSO.unlockDivinityLevel;
		}

		float lastTime = 0;
		private void ReminderInitialDelay() {
			if (hasTriggeredInitialDelay)
				return;

			// Handle initial delay
			initialDelayTimer += Time.time - lastTime;
			lastTime = Time.time;
			if (initialDelayTimer >= configSO.triggerDelayDuration) {
				hasTriggeredInitialDelay = true;
			}
		}

		private void ReminderUpdateLoop() {
			if (!isSystemActive)
				return;

			ReminderInitialDelay();

			if (!hasTriggeredInitialDelay)
				return;

			// Update timers
			UpdateReminderTimers();
			UpdateGlobalCooldown();
			UpdatePauseState();

			// Try to show reminder if conditions are met
			if (ShouldShowReminder()) {
				var nextMiracle = GetNextReminderToShow();
				if (nextMiracle.HasValue) {
					ShowReminder(nextMiracle.Value);
				} else {
					// Add this debug when no miracles are available
					//Debug.Log("[MiracleReminderManager] No miracles available - checking system state...")
					// ShowFullReminderStatus(); // Call the debug method
				}
			}
		}

		private void UpdateReminderTimers() {
			foreach (var kvp in reminderData.ToList()) {
				var data = kvp.Value;

				if (data.isActive) {
					data.remainingDisplayTime -= Time.deltaTime;

					if (data.remainingDisplayTime <= 0f) {
						// Reminder timed out
						TimeoutReminder(data.miracleType);
					}
				}

				if (data.isInCooldown) {
					data.cooldownRemainingTime -= Time.deltaTime;

					if (data.cooldownRemainingTime <= 0f) {
						data.isInCooldown = false;
						Debug.Log($"[MiracleReminderManager] {data.miracleType} reminder cooldown ended");
					}
				}
			}
		}

		private void UpdateGlobalCooldown() {
			if (globalCooldownTimer > 0f) {
				globalCooldownTimer -= Time.deltaTime;
				if (globalCooldownTimer <= 0f) {
					Debug.Log("[MiracleReminderManager] Global cooldown ended");
				}
			}
		}

		private void UpdatePauseState() {
			// Check if any booster is in final cooldown phase
			bool shouldPause = false;

			if (boosterManager != null) {
				// Check each miracle type for final cooldown
				foreach (var miracleType in configSO.priorityOrder) {
					float remainingCooldown = GetBoosterCooldownTime(miracleType);
					if (remainingCooldown > 0f && remainingCooldown <= configSO.pauseRemindersDuration) {
						shouldPause = true;
						break;
					}
				}
			}

			if (isPausedDueToCooldown != shouldPause) {
				isPausedDueToCooldown = shouldPause;

				if (isPausedDueToCooldown) {
					HideCurrentReminder();
					Debug.Log("[MiracleReminderManager] Reminders paused due to booster cooldown");
				} else {
					Debug.Log("[MiracleReminderManager] Reminders unpaused");
				}
			}
		}

		private bool ShouldShowReminder() {
			return hasTriggeredInitialDelay &&
				   !isAnyReminderActive &&
				   !isPausedDueToCooldown &&
				   globalCooldownTimer <= 0f;
		}

		private MiracleType? GetNextReminderToShow() {
			// If no reminder has been shown yet, start with highest priority
			if (!hasShownAnyReminder) {
				for (int i = 0; i < configSO.priorityOrder.Length; i++) {
					if (IsMiracleAvailableForReminder(configSO.priorityOrder[i])) {
						currentCycleIndex = i;
						hasShownAnyReminder = true;
						return configSO.priorityOrder[i];
					}
				}
				return null;
			}

			// Cycle through reminders starting from next index
			int startIndex = currentCycleIndex;
			int totalMiracles = configSO.priorityOrder.Length;

			for (int i = 0; i < totalMiracles; i++) {
				// Move to next index in cycle
				int checkIndex = (startIndex + 1 + i) % totalMiracles;
				var miracleType = configSO.priorityOrder[checkIndex];

				if (IsMiracleAvailableForReminder(miracleType)) {
					currentCycleIndex = checkIndex;
					return miracleType;
				}
			}

			return null;
		}

		private bool IsMiracleAvailableForReminder(MiracleType miracleType) {
			// Check if miracle is unlocked
			if (!IsMiracleUnlocked(miracleType))
				return false;

			// Check if miracle is currently active
			if (IsMiracleCurrentlyActive(miracleType))
				return false;

			// Check if miracle is in cooldown
			if (IsMiracleInBoosterCooldown(miracleType))
				return false;

			// Check if reminder is in cooldown
			if (reminderData.ContainsKey(miracleType) && reminderData[miracleType].isInCooldown)
				return false;

			// Check if ad is available
			if (!IsAdAvailable(miracleType))
				return false;

			return true;
		}

		private bool IsMiracleUnlocked(MiracleType miracleType) {
			if (boosterManager == null) return false;

			var gameData = SaveSystemHelper.GameData.Data;

			return miracleType switch {
				MiracleType.RudraAarti => gameData.divinityLevel >= boosterManager.AartiConfigSO.UnlockLevel,
				MiracleType.SevaShakti => gameData.divinityLevel >= boosterManager.VipDarshanConfigSO.UnlockLevel,
				MiracleType.BhaktAakarshan => gameData.divinityLevel >= boosterManager.BhajanConfigSO.UnlockLevel,
				_ => false
			};
		}

		private bool IsMiracleCurrentlyActive(MiracleType miracleType) {
			if (boosterManager == null) return false;

			return miracleType switch {
				MiracleType.RudraAarti => boosterManager.IsAartiActive(),
				MiracleType.SevaShakti => boosterManager.IsVipDarshanActive(),
				MiracleType.BhaktAakarshan => boosterManager.IsBhajanActive(),
				_ => false
			};
		}

		private bool IsMiracleInBoosterCooldown(MiracleType miracleType) {
			if (boosterManager == null) return false;

			return miracleType switch {
				MiracleType.RudraAarti => boosterManager.IsAartiCoolDownActive(),
				MiracleType.SevaShakti => boosterManager.IsVipDarshanCoolDownActive(),
				MiracleType.BhaktAakarshan => boosterManager.IsBhajanCoolDownActive(),
				_ => false
			};
		}

		private float GetBoosterCooldownTime(MiracleType miracleType) {
			if (boosterManager == null) return 0f;

			return miracleType switch {
				MiracleType.RudraAarti => boosterManager.GetAartiCooldownRemainingTime(),
				MiracleType.SevaShakti => boosterManager.GetVIPDarshanRemainingTime(),
				MiracleType.BhaktAakarshan => boosterManager.GetBhajanCooldownRemainingTime(),
				_ => 0f
			};
		}

		private bool IsAdAvailable(MiracleType miracleType) {
			string adPlacement = GetAdPlacement(miracleType);
			return AdsManager.Instance.IsAdReady(adPlacement);
		}

		private string GetAdPlacement(MiracleType miracleType) {
			return miracleType switch {
				MiracleType.RudraAarti => AdsPlacement.Aarati,
				MiracleType.SevaShakti => AdsPlacement.VIP,
				MiracleType.BhaktAakarshan => AdsPlacement.Bhajan,
				_ => AdsPlacement.Aarati
			};
		}
		#endregion

		#region Reminder Display
		private void ShowReminder(MiracleType miracleType) {
			var miracleConfig = GetMiracleConfig(miracleType);
			if (miracleConfig == null) return;

			// Update reminder data
			var data = reminderData[miracleType];
			data.isActive = true;
			data.remainingDisplayTime = configSO.reminderActiveDuration;
			isAnyReminderActive = true;

			// Get localized texts
			string headerText = localizationService?.Get(configSO.headerLocalizationKey) ?? configSO.defaultHeaderText;
			string titleText = localizationService?.Get(miracleConfig.miracleNameKey) ?? GetDefaultMiracleName(miracleType);

			// Send signal to show UI
			signalManager?.SendSignal(new ShowMiracleReminderSignal {
				miracleType = miracleType,
				headerText = headerText,
				titleText = titleText,
				iconSprite = miracleConfig.miracleIcon,
				multiplierSprite = miracleConfig.multiplierIcon,
				timeoutDuration = configSO.reminderActiveDuration,
				miracleConfig = miracleConfig
			});

			// Analytics
			//AnalyticsManager.Instance?.LogEvent("miracle_reminder_shown", AnalyticsProviders.Firebase,
			//    new AnalyticsParameter("miracle_type", miracleType.ToString()))

			Debug.Log($"[MiracleReminderManager] Showing reminder for {miracleType} (Cycle Index: {currentCycleIndex})");
		}

		private void TimeoutReminder(MiracleType miracleType) {
			var data = reminderData[miracleType];
			data.isActive = false;
			data.isInCooldown = true;
			data.cooldownRemainingTime = configSO.reminderCooldownDuration;

			isAnyReminderActive = false;
			globalCooldownTimer = configSO.reminderCooldownDuration;

			// Hide UI
			signalManager?.SendSignal(new HideMiracleReminderSignal());
			signalManager?.SendSignal(new MiracleReminderTimeoutSignal { miracleType = miracleType });

			// Analytics
			//AnalyticsManager.Instance?.LogEvent("miracle_reminder_timeout", AnalyticsProviders.Firebase,
			//    new AnalyticsParameter("miracle_type", miracleType.ToString()))

			Debug.Log($"[MiracleReminderManager] {miracleType} reminder timed out");
		}

		private void HideCurrentReminder() {
			if (isAnyReminderActive) {
				signalManager?.SendSignal(new HideMiracleReminderSignal());

				// Reset all active reminders
				foreach (var data in reminderData.Values) {
					if (data.isActive) {
						data.isActive = false;
						data.isInCooldown = true;
						data.cooldownRemainingTime = configSO.reminderCooldownDuration;
					}
				}

				isAnyReminderActive = false;
				globalCooldownTimer = configSO.reminderCooldownDuration;
			}
		}
		#endregion

		#region Signal Handlers
		private void OnDivinityLevelChanged(OnDivinityLevelIncreased signal) {
			if (!isSystemActive && CanActivateReminderSystem()) {
				StartReminderSystem();
			}
		}

		private void OnBoosterStateChanged(OnBoosterStateChanged signal) {
			// System will automatically handle state changes in the update loop
			Debug.Log($"[MiracleReminderManager] Booster state changed: {signal}");
		}

		private void OnReminderTimeout(MiracleReminderTimeoutSignal signal) {
			Debug.Log($"[MiracleReminderManager] Received timeout signal for {signal.miracleType}");
		}

		private void OnReminderAdClicked(MiracleReminderAdClickedSignal signal) {
			// Hide reminder when ad is clicked
			HideCurrentReminder();

			// Analytics
			//AnalyticsManager.Instance?.LogEvent("miracle_reminder_ad_clicked", AnalyticsProviders.Firebase,
			//    new AnalyticsParameter("miracle_type", signal.miracleType.ToString()))

			Debug.Log($"[MiracleReminderManager] Ad clicked for {signal.miracleType}");
		}

		private void OnSaadhuPopupOpened(OpenSaadhuRudraPopupSignal signal) {
			// Hide reminder when main popup is opened
			HideCurrentReminder();
		}
		private void OnHideMiracleReminder(Nukebox.Games.Feature.SaadhuRudraModule.UI.HideMiracleReminderSignal signal) {
			if (isAnyReminderActive) {
				// Find if any active reminder matches the miracle type from the signal
				foreach (var kvp in reminderData) {
					if (kvp.Value.isActive && kvp.Key == signal.miracleType) {
						Debug.Log($"[MiracleReminderManager] Hiding reminder for {signal.miracleType} due to miracle activation from popup");
						HideCurrentReminder();
						break;
					}
				}
			}
		}
		#endregion

		#region Helper Methods
		private MiracleConfig GetMiracleConfig(MiracleType miracleType) {
			if (saadhuConfig == null) return null;

			return miracleType switch {
				MiracleType.RudraAarti => saadhuConfig.rudrasAartiConfig,
				MiracleType.SevaShakti => saadhuConfig.sevaShaktiConfig,
				MiracleType.BhaktAakarshan => saadhuConfig.bhakAkarshanConfig,
				_ => null
			};
		}

		private static string GetDefaultMiracleName(MiracleType miracleType) {
			return miracleType switch {
				MiracleType.RudraAarti => "RUDRA'S AARTI",
				MiracleType.SevaShakti => "SEVA SHAKTI",
				MiracleType.BhaktAakarshan => "BHAKT AAKARSHAN",
				_ => "MIRACLE"
			};
		}
		#endregion

		#region Debug Methods
		[ContextMenu("Force Show Next Reminder")]
		public void ForceShowNextReminder() {
			if (!isSystemActive) return;

			var nextMiracle = GetNextReminderToShow();
			if (nextMiracle.HasValue) {
				ShowReminder(nextMiracle.Value);
			} else {
				Debug.Log("[MiracleReminderManager] No reminders available to show");
			}
		}

		[ContextMenu("Show Cycle Status")]
		public void ShowCycleStatus() {
			Debug.Log($"[MiracleReminderManager] Cycle Status:");
			Debug.Log($"  Current Index: {currentCycleIndex}");
			Debug.Log($"  Has Shown Any: {hasShownAnyReminder}");
			Debug.Log($"  Priority Order: [{string.Join(", ", configSO.priorityOrder)}]");

			for (int i = 0; i < configSO.priorityOrder.Length; i++) {
				var miracle = configSO.priorityOrder[i];
				bool available = IsMiracleAvailableForReminder(miracle);
				string status = i == currentCycleIndex ? " <- CURRENT" : "";
				Debug.Log($"  {i}: {miracle} - Available: {available}{status}");
			}
		}

		[ContextMenu("Reset Reminder System")]
		public void ResetReminderSystem() {
			StopReminderSystem();

			// Reset all data
			foreach (var data in reminderData.Values) {
				data.isActive = false;
				data.isInCooldown = false;
				data.cooldownRemainingTime = 0f;
				data.remainingDisplayTime = 0f;
			}

			hasTriggeredInitialDelay = false;
			initialDelayTimer = 0f;
			globalCooldownTimer = 0f;
			isPausedDueToCooldown = false;

			// Reset cycle tracking
			currentCycleIndex = 0;
			hasShownAnyReminder = false;

			StartReminderSystem();
		}

		[ContextMenu("Show Full Reminder Status")]
		public void ShowFullReminderStatus() {
			System.Text.StringBuilder sb = new System.Text.StringBuilder();

			_ = sb.AppendLine("=== [MiracleReminderManager] ===");
			_ = sb.AppendLine($"System Active: {isSystemActive}");
			_ = sb.AppendLine($"Initial Delay Triggered: {hasTriggeredInitialDelay}");
			_ = sb.AppendLine($"Any Reminder Active: {isAnyReminderActive}");
			_ = sb.AppendLine($"Paused Due to Cooldown: {isPausedDueToCooldown}");
			_ = sb.AppendLine($"Global Cooldown Timer: {globalCooldownTimer:F1}s");
			_ = sb.AppendLine($"Current Cycle Index: {currentCycleIndex}");
			_ = sb.AppendLine($"Has Shown Any Reminder: {hasShownAnyReminder}");

			_ = sb.AppendLine("\n=== MIRACLE AVAILABILITY ===");
			for (int i = 0; i < configSO.priorityOrder.Length; i++) {
				var miracle = configSO.priorityOrder[i];
				string status = i == currentCycleIndex ? " <- CURRENT" : "";
				_ = sb.AppendLine($"{i}: {miracle}{status}");

				// Check each condition
				bool unlocked = IsMiracleUnlocked(miracle);
				bool active = IsMiracleCurrentlyActive(miracle);
				bool boosterCooldown = IsMiracleInBoosterCooldown(miracle);
				bool reminderCooldown = reminderData.ContainsKey(miracle) && reminderData[miracle].isInCooldown;
				bool adAvailable = IsAdAvailable(miracle);

				_ = sb.AppendLine($"  Unlocked: {unlocked}");
				_ = sb.AppendLine($"  Currently Active: {active}");
				_ = sb.AppendLine($"  Booster Cooldown: {boosterCooldown} ({GetBoosterCooldownTime(miracle):F1}s)");
				_ = sb.AppendLine($"  Reminder Cooldown: {reminderCooldown} ({(reminderData.ContainsKey(miracle) ? reminderData[miracle].cooldownRemainingTime : 0):F1}s)");
				_ = sb.AppendLine($"  Ad Available: {adAvailable} (placement: {GetAdPlacement(miracle)})");

				bool overall = IsMiracleAvailableForReminder(miracle);
				_ = sb.AppendLine($"  OVERALL AVAILABLE: {overall}\n");
			}

			_ = sb.AppendLine("=== NEXT ACTIONS ===");
			if (ShouldShowReminder()) {
				var next = GetNextReminderToShow();
				_ = sb.AppendLine($"Next reminder to show: {(next.HasValue ? next.Value.ToString() : "NONE")}");
			} else {
				_ = sb.AppendLine("System not ready to show reminders");
			}

			Debug.Log(sb.ToString());
		}

		#endregion
	}
}