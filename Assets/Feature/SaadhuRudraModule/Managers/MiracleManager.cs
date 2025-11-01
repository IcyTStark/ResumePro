using System.Collections;
using System.Collections.Generic;
using Nukebox.Games.Feature.SaadhuRudraModule.Data;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Feature.SaadhuRudraModule.Managers {
    public class MiracleManager : MonoBehaviour {

        [System.Serializable]
        public class MiracleData {
            public MiracleType type;
            public float remainingTime;
            public float effectPercentage;
            public bool isActive;
        }

        #region Variables
        [Header("Configuration")]
        [SerializeField] private SaadhuRudraConfigSO config;

        private Dictionary<MiracleType, MiracleData> activeMiracles;
        private Dictionary<MiracleType, float> miracleCooldowns;
        private ISignalManager signalManager;
        #endregion

        #region Methods
        private void Awake() {
            Initialize();
        }

        private void Initialize() {
            activeMiracles = new Dictionary<MiracleType, MiracleData>();
            miracleCooldowns = new Dictionary<MiracleType, float>();
            signalManager = ServiceLocator.GetService<ISignalManager>();

            SetupSignalListeners();
            ServiceLocator.RegisterService(this);
        }

        private void SetupSignalListeners() {
            signalManager?.AddListener<MiracleActivatedSignal>(OnMiracleActivated);
            signalManager?.AddListener<AdWatchSuccessSignal>(OnAdWatchSuccess);
        }

        private void OnDestroy() {
            signalManager?.RemoveListener<MiracleActivatedSignal>(OnMiracleActivated);
            signalManager?.RemoveListener<AdWatchSuccessSignal>(OnAdWatchSuccess);
        }

        private void OnMiracleActivated(MiracleActivatedSignal signal) {
            ActivateMiracle(signal.miracleType);
        }

        private void OnAdWatchSuccess(AdWatchSuccessSignal signal) {
            if (signal.openType == Nukebox.Games.Feature.SaadhuRudraModule.Data.OpenType.SAADHU_MIRACLE) {
                ActivateMiracle(signal.miracleType);
            }
        }

        public void ActivateMiracle(MiracleType miracleType) {
            var miracleConfig = GetMiracleConfig(miracleType);
            var boostersConfig = GetBoosterConfig(miracleType);
            if (miracleConfig == null) return;

            // Check if miracle is unlocked
            if (SaveSystemHelper.GameData.Data.divinityLevel < boostersConfig.unlockLevel)
                return;

            // Check if already active or in cooldown
            if (IsMiracleActive(miracleType) || IsMiracleInCooldown(miracleType))
                return;

            // Activate the miracle
            var miracleData = new MiracleData {
                type = miracleType,
                remainingTime = boostersConfig.duration,
                effectPercentage = miracleConfig.effectPercentage,
                isActive = true
            };

            activeMiracles[miracleType] = miracleData;

            var templeBoosterManager = ServiceLocator.GetService<TempleBoosterManager>();
            if (templeBoosterManager) {
                if (miracleType == MiracleType.RudraAarti) {
                    templeBoosterManager.ActivateAarti();
                } else if (miracleType == MiracleType.SevaShakti) {
                    templeBoosterManager.ActivateVIPDarshan();
                } else if (miracleType == MiracleType.BhaktAakarshan) {
                    templeBoosterManager.ActivateBhajan();
                }
            }

            // Apply miracle effects
            ApplyMiracleEffect(miracleType, miracleConfig.effectPercentage);

            // Start miracle timer
            StartCoroutine(MiracleTimer(miracleType, boostersConfig.duration, boostersConfig.cooldown));

            // Send signal for UI updates and effects
            signalManager?.SendSignal(new MiracleStateChangedSignal {
                miracleType = miracleType,
                newState = MiracleState.Active,
                remainingTime = boostersConfig.duration
            });

            // Trigger special effects
            TriggerMiracleEffects(miracleType);

            Debug.Log($"Miracle {miracleType} activated for {boostersConfig.duration} seconds with {miracleConfig.effectPercentage}% effect");
        }

        private IEnumerator MiracleTimer(MiracleType miracleType, float duration, float cooldownTime) {
            // Active phase
            float remainingTime = duration;
            while (remainingTime > 0) {
                if (activeMiracles.ContainsKey(miracleType)) {
                    activeMiracles[miracleType].remainingTime = remainingTime;
                }
                remainingTime -= Time.deltaTime;
                yield return null;
            }

            // Deactivate miracle
            DeactivateMiracle(miracleType);

            // Start cooldown
            miracleCooldowns[miracleType] = cooldownTime;
            signalManager?.SendSignal(new MiracleStateChangedSignal {
                miracleType = miracleType,
                newState = MiracleState.Cooldown,
                remainingTime = cooldownTime
            });

            // Cooldown phase
            float cooldownRemaining = cooldownTime;
            while (cooldownRemaining > 0) {
                miracleCooldowns[miracleType] = cooldownRemaining;
                cooldownRemaining -= Time.deltaTime;
                yield return null;
            }

            // Remove from cooldown
            miracleCooldowns.Remove(miracleType);
            signalManager?.SendSignal(new MiracleStateChangedSignal {
                miracleType = miracleType,
                newState = MiracleState.Available,
                remainingTime = 0f
            });
        }

        private void ApplyMiracleEffect(MiracleType miracleType, float effectPercentage) {
            switch (miracleType) {
                case MiracleType.RudraAarti:
                    ApplyPunyaBoost(effectPercentage);
                    break;
                case MiracleType.BhaktAakarshan:
                    ApplyDevoteeSpawnBoost(effectPercentage);
                    break;
                case MiracleType.SevaShakti:
                    ApplyServiceTimeReduction(effectPercentage);
                    break;
            }
        }

        private void ApplyPunyaBoost(float percentage) {
            // Send signal to boost punya earning
            signalManager?.SendSignal(new PunyaBoostActivatedSignal {
                boostPercentage = percentage
            });
        }

        private void ApplyDevoteeSpawnBoost(float percentage) {
            // Send signal to boost devotee spawn rate
            signalManager?.SendSignal(new DevoteeSpawnBoostActivatedSignal {
                boostPercentage = percentage
            });
        }

        private void ApplyServiceTimeReduction(float percentage) {
            // Send signal to reduce service time across all facilities
            signalManager?.SendSignal(new ServiceTimeReductionActivatedSignal {
                reductionPercentage = percentage
            });
        }

        private void DeactivateMiracle(MiracleType miracleType) {
            if (activeMiracles.ContainsKey(miracleType)) {
                activeMiracles.Remove(miracleType);
            }

            // Remove miracle effects
            RemoveMiracleEffect(miracleType);
        }

        private void RemoveMiracleEffect(MiracleType miracleType) {
            switch (miracleType) {
                case MiracleType.RudraAarti:
                    signalManager?.SendSignal(new PunyaBoostDeactivatedSignal());
                    break;
                case MiracleType.BhaktAakarshan:
                    signalManager?.SendSignal(new DevoteeSpawnBoostDeactivatedSignal());
                    break;
                case MiracleType.SevaShakti:
                    signalManager?.SendSignal(new ServiceTimeReductionDeactivatedSignal());
                    break;
            }
        }

        private void TriggerMiracleEffects(MiracleType miracleType) {
            // Send signal for visual effects
            signalManager?.SendSignal(new TriggerMiracleVFXSignal {
                miracleType = miracleType
            });
        }

        // Public methods for UI queries
        public bool IsMiracleActive(MiracleType miracleType) {
            return activeMiracles.ContainsKey(miracleType) && activeMiracles[miracleType].isActive;
        }

        public bool IsMiracleInCooldown(MiracleType miracleType) {
            return miracleCooldowns.ContainsKey(miracleType);
        }

        public float GetMiracleRemainingTime(MiracleType miracleType) {
            if (activeMiracles.ContainsKey(miracleType))
                return activeMiracles[miracleType].remainingTime;
            return 0f;
        }

        public float GetMiracleCooldownTime(MiracleType miracleType) {
            if (miracleCooldowns.ContainsKey(miracleType))
                return miracleCooldowns[miracleType];
            return 0f;
        }

        private MiracleConfig GetMiracleConfig(MiracleType miracleType) {
            return miracleType switch {
                MiracleType.RudraAarti => config.rudrasAartiConfig,
                MiracleType.BhaktAakarshan => config.bhakAkarshanConfig,
                MiracleType.SevaShakti => config.sevaShaktiConfig,
                _ => null
            };
        }

        private (int unlockLevel, int duration, int cooldown) GetBoosterConfig(MiracleType miracleType) {
            return miracleType switch {
                MiracleType.RudraAarti => (config.AartiConfigSO.UnlockLevel, config.AartiConfigSO.ActiveTimerInSeconds, config.AartiConfigSO.CooldownTimeInSeconds),
                MiracleType.BhaktAakarshan => (config.BhajanConfigSO.UnlockLevel, config.BhajanConfigSO.ActiveTimerInSeconds, config.BhajanConfigSO.CooldownTimeInSeconds),
                MiracleType.SevaShakti => (config.VipDarshanConfigSO.UnlockLevel, config.VipDarshanConfigSO.ActiveTimerInSeconds, config.VipDarshanConfigSO.CooldownTimeInSeconds),
                _ => (config.AartiConfigSO.UnlockLevel, config.AartiConfigSO.ActiveTimerInSeconds, config.AartiConfigSO.CooldownTimeInSeconds)
            };
        }
        #endregion
    }
}
