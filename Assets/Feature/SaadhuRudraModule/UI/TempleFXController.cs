using System.Collections;
using Nukebox.Games.Feature.SaadhuRudraModule.Data;
using Nukebox.Games.Feature.SaadhuRudraModule.Managers;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Feature.SaadhuRudraModule.UI {
    public class TempleFXController : MonoBehaviour {
        #region Variables
        [Header("Existing Temple FX References")]
        [SerializeField] private GameObject aaratiFX;        // Existing Aarati VFX in temple prefab
        [SerializeField] private GameObject bhajanFX;        // Existing Bhajan VFX in temple prefab
        [SerializeField] private GameObject generalTempleFX; // Any other temple effects

        [Header("Additional Seva Shakti FX")]
        [SerializeField] private GameObject sevaShaktiFX;    // May need to be added if not present

        [Header("Screen Edge Effects")]
        [SerializeField] private CanvasGroup screenEdgeEffect; // For screen edge glow
        [SerializeField] private UnityEngine.UI.Image edgeGlowImage;

        private ISignalManager signalManager;
        private Coroutine currentFXCoroutine;
        #endregion

        #region Methods
        private void Awake() {
            Initialize();
        }

        private void Initialize() {
            signalManager = ServiceLocator.GetService<ISignalManager>();
            SetupSignalListeners();

            // Ensure all FX are disabled initially
            DisableAllFX();
        }

        private void SetupSignalListeners() {
            signalManager?.AddListener<TriggerMiracleVFXSignal>(OnTriggerMiracleVFX);
            signalManager?.AddListener<MiracleStateChangedSignal>(OnMiracleStateChanged);
        }

        private void OnDestroy() {
            signalManager?.RemoveListener<TriggerMiracleVFXSignal>(OnTriggerMiracleVFX);
            signalManager?.RemoveListener<MiracleStateChangedSignal>(OnMiracleStateChanged);
        }

        private void OnTriggerMiracleVFX(TriggerMiracleVFXSignal signal) {
            EnableMiracleFX(signal.miracleType, true);
        }

        private void OnMiracleStateChanged(MiracleStateChangedSignal signal) {
            if (signal.newState == MiracleState.Active) {
                EnableMiracleFX(signal.miracleType, true);
            } else if (signal.newState == MiracleState.Available || signal.newState == MiracleState.Cooldown) {
                DisableMiracleFX(signal.miracleType);
            }
        }

        public void EnableMiracleFX(MiracleType miracleType, bool enableScreenEdge = false) {
            switch (miracleType) {
                case MiracleType.RudraAarti:
                    EnableAaratiFX();
                    if (enableScreenEdge) EnableScreenEdgeGlow(new Color(1f, 0.5f, 0f));
                    break;

                case MiracleType.BhaktAakarshan:
                    EnableBhajanFX();
                    if (enableScreenEdge) EnableScreenEdgeGlow(Color.yellow);
                    break;

                case MiracleType.SevaShakti:
                    //EnableSevaShaktiFX();
                    //  if (enableScreenEdge) EnableScreenEdgeGlow(Color.red);
                    break;
            }

            // Check if multiple miracles are active for saffron effect
            CheckForMultipleMiraclesActive();
        }

        public void DisableMiracleFX(MiracleType miracleType) {
            switch (miracleType) {
                case MiracleType.RudraAarti:
                    DisableAaratiFX();
                    break;

                case MiracleType.BhaktAakarshan:
                    DisableBhajanFX();
                    break;

                case MiracleType.SevaShakti:
                    DisableSevaShaktiFX();
                    break;
            }

            // Update screen edge effect based on remaining active miracles
            UpdateScreenEdgeForRemainingMiracles();
        }

        private void EnableAaratiFX() {
            if (aaratiFX != null && !aaratiFX.activeInHierarchy) {
                aaratiFX.SetActive(true);
                Debug.Log("Aarati FX Enabled");
            }
        }

        private void DisableAaratiFX() {
            if (aaratiFX != null && aaratiFX.activeInHierarchy) {
                aaratiFX.SetActive(false);
                Debug.Log("Aarati FX Disabled");
            }
        }

        private void EnableBhajanFX() {
            if (bhajanFX != null && !bhajanFX.activeInHierarchy) {
                bhajanFX.SetActive(true);
                Debug.Log("Bhajan FX Enabled");
            }
        }

        private void DisableBhajanFX() {
            if (bhajanFX != null && bhajanFX.activeInHierarchy) {
                bhajanFX.SetActive(false);
                Debug.Log("Bhajan FX Disabled");
            }
        }

        private void EnableSevaShaktiFX() {
            if (sevaShaktiFX != null && !sevaShaktiFX.activeInHierarchy) {
                sevaShaktiFX.SetActive(true);
                Debug.Log("Seva Shakti FX Enabled");
            }
        }

        private void DisableSevaShaktiFX() {
            if (sevaShaktiFX != null && sevaShaktiFX.activeInHierarchy) {
                sevaShaktiFX.SetActive(false);
                Debug.Log("Seva Shakti FX Disabled");
            }
        }

        private void EnableScreenEdgeGlow(Color glowColor) {
            if (edgeGlowImage != null) {
                edgeGlowImage.color = glowColor;
            }

            if (screenEdgeEffect != null) {
                if (currentFXCoroutine != null)
                    StopCoroutine(currentFXCoroutine);

                currentFXCoroutine = StartCoroutine(FadeInScreenEdge());
            }
        }

        private void CheckForMultipleMiraclesActive() {
            var miracleManager = ServiceLocator.GetService<MiracleManager>();
            if (miracleManager == null) return;

            int activeMiracles = 0;
            if (miracleManager.IsMiracleActive(MiracleType.RudraAarti)) activeMiracles++;
            if (miracleManager.IsMiracleActive(MiracleType.BhaktAakarshan)) activeMiracles++;
            if (miracleManager.IsMiracleActive(MiracleType.SevaShakti)) activeMiracles++;

            // If all three miracles are active, use saffron color
            if (activeMiracles >= 3) {
                EnableScreenEdgeGlow(new Color(1f, 0.5f, 0f)); // Saffron color
            } else if (activeMiracles >= 2) {
                // Blend colors for two active miracles
                EnableScreenEdgeGlow(Color.yellow); // Mixed effect
            }
        }

        private void UpdateScreenEdgeForRemainingMiracles() {
            var miracleManager = ServiceLocator.GetService<MiracleManager>();
            if (miracleManager == null) {
                DisableScreenEdgeGlow();
                return;
            }

            // Check which miracles are still active
            bool hasRudrasAarti = miracleManager.IsMiracleActive(MiracleType.RudraAarti);
            bool hasBhakAkarshan = miracleManager.IsMiracleActive(MiracleType.BhaktAakarshan);
            bool hasSevaShakti = miracleManager.IsMiracleActive(MiracleType.SevaShakti);

            int activeMiracles = (hasRudrasAarti ? 1 : 0) + (hasBhakAkarshan ? 1 : 0) + (hasSevaShakti ? 1 : 0);

            if (activeMiracles == 0) {
                DisableScreenEdgeGlow();
            } else if (activeMiracles >= 3) {
                EnableScreenEdgeGlow(new Color(1f, 0.5f, 0f)); // Saffron
            } else if (activeMiracles == 2) {
                EnableScreenEdgeGlow(Color.yellow); // Mixed effect
            } else if (activeMiracles == 1) {
                // Show the color of the remaining active miracle
                if (hasRudrasAarti) EnableScreenEdgeGlow(new Color(1f, 0.5f, 0f));
                else if (hasBhakAkarshan) EnableScreenEdgeGlow(Color.yellow);
                else if (hasSevaShakti) EnableScreenEdgeGlow(Color.red);
            }
        }

        private void DisableScreenEdgeGlow() {
            if (screenEdgeEffect != null) {
                if (currentFXCoroutine != null)
                    StopCoroutine(currentFXCoroutine);

                currentFXCoroutine = StartCoroutine(FadeOutScreenEdge());
            }
        }

        private IEnumerator FadeInScreenEdge() {
            float duration = 0.5f;
            float elapsed = 0f;
            float startAlpha = screenEdgeEffect.alpha;

            while (elapsed < duration) {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Lerp(startAlpha, 1f, elapsed / duration);
                screenEdgeEffect.alpha = alpha;
                yield return null;
            }

            screenEdgeEffect.alpha = 1f;
        }

        private IEnumerator FadeOutScreenEdge() {
            float duration = 0.5f;
            float elapsed = 0f;
            float startAlpha = screenEdgeEffect.alpha;

            while (elapsed < duration) {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Lerp(startAlpha, 0f, elapsed / duration);
                screenEdgeEffect.alpha = alpha;
                yield return null;
            }

            screenEdgeEffect.alpha = 0f;
        }

        private void DisableAllFX() {
            if (aaratiFX != null) aaratiFX.SetActive(false);
            if (bhajanFX != null) bhajanFX.SetActive(false);
            if (sevaShaktiFX != null) sevaShaktiFX.SetActive(false);
            if (generalTempleFX != null) generalTempleFX.SetActive(false);

            if (screenEdgeEffect != null) screenEdgeEffect.alpha = 0f;
        }

        // Public methods for manual control
        [ContextMenu("Test Aarati FX")]
        public void TestAaratiFX() {
            EnableMiracleFX(MiracleType.RudraAarti, true);
        }

        [ContextMenu("Test Bhajan FX")]
        public void TestBhajanFX() {
            EnableMiracleFX(MiracleType.BhaktAakarshan, true);
        }

        [ContextMenu("Test Seva Shakti FX")]
        public void TestSevaShaktiFX() {
            EnableMiracleFX(MiracleType.SevaShakti, true);
        }

        [ContextMenu("Disable All FX")]
        public void TestDisableAllFX() {
            DisableAllFX();
        }

#if UNITY_EDITOR
        private void OnValidate() {
            // Auto-find FX objects if not assigned
            if (aaratiFX == null) {
                aaratiFX = transform.Find("AaratiFX")?.gameObject;
            }

            if (bhajanFX == null) {
                bhajanFX = transform.Find("BhajanFX")?.gameObject;
            }
        }
#endif
        #endregion
    }
}
