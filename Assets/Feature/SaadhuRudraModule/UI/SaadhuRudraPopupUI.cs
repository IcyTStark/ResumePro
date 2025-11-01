using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Nukebox.Games.BoosterEffects.Signals;
using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games.Feature.SaadhuRudraModule.Data;
using Nukebox.Games.Localization.Core;
using Nukebox.Games.Localization.Mono;
using PrimaryMeta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Feature.SaadhuRudraModule.UI {
    public class SaadhuRudraPopupUI : MonoBehaviour {
        #region Variables
        [Header("UI References")]
        [SerializeField] private GameObject parentRudraUI;
        [SerializeField] private Button closeBtn;
        [SerializeField] private TextMeshProUGUI txtHeader;
        [SerializeField] private TextMeshProUGUI txtDesc;
        [SerializeField] private Image imgGlow;

        [Header("Booster References")]
        [SerializeField] private SaadhuMiracleUI punyaPrakashBooster;
        [SerializeField] private SaadhuMiracleUI bhakAkarshanBooster;
        [SerializeField] private SaadhuMiracleUI sevaShaktiBooster;

        [Header("Configuration")]
        [SerializeField] private SaadhuRudraConfigSO config;

        private List<SaadhuMiracleUI> allMiracles;
        private ISignalManager signalManager;
        private new CameraMovement camera;
        private ILocalizationService localizationService;
        #endregion

        #region Methods
        private void Start() {
            Initialize();
            SetupButtonListeners();
            SetupSignalListeners();
        }

        private void OnEnable() {

        }

        private void OnDisable() {

        }

        private void Initialize() {
            signalManager = ServiceLocator.GetService<ISignalManager>();
            camera = ServiceLocator.GetService<CameraMovement>();
            localizationService = LocalizationManager.Instance.Service;

            allMiracles = new List<SaadhuMiracleUI>
            {
                punyaPrakashBooster,
                bhakAkarshanBooster,
                sevaShaktiBooster
            };

            // Initialize each miracle
            punyaPrakashBooster.Initialize(MiracleType.RudraAarti, config.rudrasAartiConfig);
            bhakAkarshanBooster.Initialize(MiracleType.BhaktAakarshan, config.bhakAkarshanConfig);
            sevaShaktiBooster.Initialize(MiracleType.SevaShakti, config.sevaShaktiConfig);
        }

        private void SetupButtonListeners() {
            closeBtn.onClick.AddListener(ClosePopup);
        }

        private void SetupSignalListeners() {
            signalManager?.AddListener<OpenSaadhuRudraPopupSignal>(OnOpenPopup);
            signalManager?.AddListener<OpenMandirUpgradeUISignal>(CloseRudraThroughSignal);
            // Listen for miracle state changes to update glow effect
            signalManager?.AddListener<OnBoosterStateChanged>(OnMiracleStateChanged);
            signalManager?.AddListener<OnTempleRenovationCompletedSignal>(CloseRudraThroughSignal);
            signalManager?.AddListener<OnGaneshaRenovationCompletedSignal>(CloseRudraThroughSignal);

            signalManager.AddListener<OnBoosterEffectActivatedSignal>(OnBoosterActivated);
            signalManager.AddListener<OnBoosterResumedSignal>(OnBoosterResumed);
            signalManager.AddListener<OnBoosterDeactivatedSignal>(OnBoosterDeactivated);
        }

        private void OnBoosterDeactivated(OnBoosterDeactivatedSignal signal) {
            UpdateGlowEffect();
        }

        private void OnBoosterResumed(OnBoosterResumedSignal signal) {
            UpdateGlowEffect();
        }

        private void OnBoosterActivated(OnBoosterEffectActivatedSignal signal) {
            UpdateGlowEffect();
        }

        private void OnDestroy() {
            signalManager?.RemoveListener<OpenSaadhuRudraPopupSignal>(OnOpenPopup);
            signalManager?.RemoveListener<OnBoosterStateChanged>(OnMiracleStateChanged);
            signalManager?.RemoveListener<OpenMandirUpgradeUISignal>(CloseRudraThroughSignal);

            signalManager?.RemoveListener<OnTempleRenovationCompletedSignal>(CloseRudraThroughSignal);
            signalManager?.RemoveListener<OnGaneshaRenovationCompletedSignal>(CloseRudraThroughSignal);
        }

        public void CloseRudraThroughSignal<T>(T signal) {
            ClosePopup();
        }

        private void OnOpenPopup(OpenSaadhuRudraPopupSignal signal) {
            var camera = ServiceLocator.GetService<CameraMovement>();
            camera?.HandleCameraLockState(true);
            OpenPopup();
        }

        private bool isRefreshingMiracles = false;

        private void OnMiracleStateChanged(OnBoosterStateChanged signal) {
            // Only update if popup is currently open and not already refreshing
            if (parentRudraUI.activeInHierarchy && !isRefreshingMiracles) {
                isRefreshingMiracles = true;

                try {
                    RefreshAllMiracles();
                } catch (System.Exception ex) {
                    // Log the exception with full details
                    Debug.LogError($"[SaadhuRudraPopupUI] Exception during RefreshAllMiracles: {ex.Message}");
                    Debug.LogError($"[SaadhuRudraPopupUI] Stack trace: {ex.StackTrace}");
                } finally {
                    // Always reset the flag, even if an exception occurred
                    isRefreshingMiracles = false;
                }
            }
        }

        private IEnumerator DelayedRefreshAfterStateChange() {
            yield return YieldInstructionPool.WaitForSecondsPooled(1f); // Wait one frame
            RefreshAllMiracles();
        }

        public void OpenPopup() {
            SetupUI();
            RefreshAllMiracles();
            parentRudraUI.SetActive(true);
            camera?.HandleCameraLockState(true);
        }

        private void SetupUI() {
            var uiConfig = config.GetUIConfig();

            // Set localized text
            //  txtHeader.text = localizationService?.Get(uiConfig.headerTextKey, txtHeader) ?? uiConfig.defaultHeaderText;
            //   txtDesc.text = localizationService?.Get(uiConfig.descriptionTextKey, txtDesc) ?? uiConfig.defaultDescriptionText;
        }

        private void RefreshAllMiracles() {
            foreach (var miracle in allMiracles) {
                miracle.RefreshUI();
            }
        }



        public void ClosePopup() {
            var camera = ServiceLocator.GetService<CameraMovement>();
            camera?.HandleCameraLockState(false);
            parentRudraUI.SetActive(false);
            camera?.HandleCameraLockState(false);
        }

        public void OnMiracleActivated(MiracleType miracleType) {
            // Handle miracle activation
            signalManager?.SendSignal(new MiracleActivatedSignal { miracleType = miracleType });

            // Start glow effect if any miracle is active
            StartGlowEffect();

            ClosePopup();
        }

        private void UpdateGlowEffect() {
            if (imgGlow == null) return;

            var templeBoosterManager = ServiceLocator.GetService<TempleBoosterManager>();
            if (templeBoosterManager == null) {
                imgGlow.gameObject.SetActive(false);
                return;
            }

            // Check which miracles are currently active
            bool isRudrasAartiActive = templeBoosterManager.IsAartiActive();
            bool isBhakAkarshanActive = templeBoosterManager.IsBhajanActive();
            bool isSevaShaktiActive = templeBoosterManager.IsVipDarshanActive();

            int activeMiracleCount = (isRudrasAartiActive ? 1 : 0) +
                                    (isBhakAkarshanActive ? 1 : 0) +
                                    (isSevaShaktiActive ? 1 : 0);

            if (activeMiracleCount < 3) {
                // No miracles active, hide glow and stop animation
                StopGlowAnimation(); // Stop animation before hiding
                imgGlow.gameObject.SetActive(false);
            } else if (activeMiracleCount == 3) {
                imgGlow.gameObject.SetActive(true);
                imgGlow.color = new Color(1f, 0.9f, 0.3f, 1f); // Full opacity saffron
                StartFullGlowEffect(); // Special enhanced animation

                Debug.Log("All three boosters active - FULL GLOW!");
            }
        }

        // Full glow effect for all three active
        private void StartFullGlowEffect() {
            if (imgGlow == null || !imgGlow.gameObject.activeInHierarchy) return;

            imgGlow.transform.DOKill();

            // Enhanced pulsing for special state
            imgGlow.transform.DOScale(1.3f, 0.6f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        }

        private void StartGlowEffect() {
            if (imgGlow == null || !imgGlow.gameObject.activeInHierarchy) return;

            // Stop any existing animation
            imgGlow.transform.DOKill();

            // Create a gentle pulsing effect
            imgGlow.transform.DOScale(1.1f, 1f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
            // This will be handled by the miracle reminder system later
        }

        private void StopGlowAnimation() {
            if (imgGlow != null) {
                imgGlow.transform.DOKill();
                imgGlow.transform.localScale = Vector3.one;
            }
        }
        #endregion
    }
}
