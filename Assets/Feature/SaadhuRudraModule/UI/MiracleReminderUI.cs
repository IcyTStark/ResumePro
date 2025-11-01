using System;
using System.Collections;
using DG.Tweening;
using Nukebox.Games.Ads;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Feature.SaadhuRudraModule.Data;
using Nukebox.Games.Localization.Core;
using Nukebox.Games.Localization.Implementation;
using Nukebox.Games.Localization.Mono;
using PrimaryMeta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Feature.SaadhuRudraModule.UI {
    public class MiracleReminderUI : MonoBehaviour {
        #region Variables
        [Header("UI References - Based on Hierarchy")]
        [SerializeField] private GameObject parentRudraAlert;
        [SerializeField] private GameObject imgContainer;
        [SerializeField] private Image imgBg;
        [SerializeField] private Image imgBorder;
        [SerializeField] private Image imgIconContainer;
        [SerializeField] private Image imgIcon;
        [SerializeField] private Image imgMultiplier;
        [SerializeField] private TextMeshProUGUI txtHeaderSecondary; // The one in ImgContainer

        [Header("Progress/Timeout UI")]
        [SerializeField] private Image sliderBg;
        [SerializeField] private Slider timeoutSlider;
        [SerializeField] private Image sliderFill;
        [SerializeField] private Image imgWatchAds;
        [SerializeField] private Button btnWatchAds;

        [Header("Animation Settings")]
        [SerializeField] private float slideInDuration = 0.5f;
        [SerializeField] private float slideOutDuration = 0.3f;
        [SerializeField] private Vector2 hiddenPosition = new Vector2(300f, 0f);
        [SerializeField] private Vector2 visiblePosition = new Vector2(-20f, 0f);

        [Header("Pulse Animation")]
        [SerializeField] private float pulseScale = 1.1f;
        [SerializeField] private float pulseDuration = 1f;

        private ISignalManager signalManager;
        private MiracleType currentMiracleType;
        private bool isVisible = false;
        private Coroutine timeoutCoroutine;
        private Tween currentTween;
        private Tween pulseAnimation;

        private RectTransform rectTransform;
        private ILocalizationService localizationService;
        private CameraMovement cameraMovement;

        private ShowMiracleReminderSignal signalRef;
        #endregion

        #region Methods
        #region Unity Methods
        private void Awake() {
            Initialize();
        }

        private void Start() {
            SetupInitialState();
        }

        private void OnDestroy() {
            Cleanup();
        }
        #endregion

        #region Initialization
        private void Initialize() {
            signalManager = ServiceLocator.GetService<ISignalManager>();
            cameraMovement = ServiceLocator.GetService<CameraMovement>();
            rectTransform = imgContainer.GetComponent<RectTransform>();

            localizationService = LocalizationManager.Instance.Service;

            SetupSignalListeners();
            SetupButtonListeners();
        }

        private void OnEnable() {
            LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += OnLanguageChange;
        }

        private void OnLanguageChange() {
            if (txtHeaderSecondary != null && signalRef != null) {
                txtHeaderSecondary.text = localizationService.Get(signalRef.miracleConfig.miracleNameKey, txtHeaderSecondary); ;
            }
        }

        private void OnDisable() {
            LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= OnLanguageChange;
        }

        private void SetupSignalListeners() {
            signalManager?.AddListener<HideMiracleReminderSignal>(OnHideMiracleReminder);
            signalManager?.AddListener<ShowMiracleReminderSignal>(OnShowReminder);
            signalManager?.AddListener<HideMiracleReminderSignal>(OnHideReminder);
        }

        private void SetupButtonListeners() {
            if (btnWatchAds != null) {
                btnWatchAds.onClick.AddListener(OnWatchAdClicked);
            }

            // Make the entire container clickable to take camera to Saadhu Rudra
            var containerButton = imgContainer.GetComponent<Button>();
            if (containerButton == null) {
                containerButton = imgContainer.AddComponent<Button>();
            }
            containerButton.onClick.AddListener(OnReminderClicked);
        }

        private void SetupInitialState() {
            // Hide the reminder initially
            parentRudraAlert.SetActive(false);

            if (rectTransform != null) {
                rectTransform.anchoredPosition = hiddenPosition;
            }

            // Initialize slider
            if (timeoutSlider != null) {
                timeoutSlider.value = 1f;
            }

            isVisible = false;
        }

        private void Cleanup() {
            signalManager?.RemoveListener<HideMiracleReminderSignal>(OnHideMiracleReminder);
            signalManager?.RemoveListener<ShowMiracleReminderSignal>(OnShowReminder);
            signalManager?.RemoveListener<HideMiracleReminderSignal>(OnHideReminder);

            StopAllCoroutinesAndTweens();
        }

        private void StopAllCoroutinesAndTweens() {
            if (timeoutCoroutine != null) {
                StopCoroutine(timeoutCoroutine);
                timeoutCoroutine = null;
            }

            currentTween?.Kill();
            pulseAnimation?.Kill();
        }
        #endregion

        #region Signal Handlers
        private void OnShowReminder(ShowMiracleReminderSignal signal) {
            if (isVisible) {
                // Hide current reminder first
                HideReminderImmediate();
            }

            ShowReminder(signal);
        }

        private void OnHideReminder(HideMiracleReminderSignal signal) {
            HideReminder();
        }

        private void OnHideMiracleReminder(HideMiracleReminderSignal signal) {
            if (signal.miracleType == currentMiracleType && isVisible) {
                Debug.Log($"[MiracleReminderUI] Hiding reminder for {currentMiracleType} due to ad watch from popup");
                HideReminderImmediate();
            }
        }
        #endregion

        #region Show/Hide Logic
        private void ShowReminder(ShowMiracleReminderSignal signal) {
            signalRef = signal;

            currentMiracleType = signal.miracleType;

            // Set up UI elements
            SetupReminderUI(signal);

            // Show the parent
            parentRudraAlert.SetActive(true);

            // Animate in
            AnimateIn(() => {
                // Start timeout timer
                StartTimeoutTimer(signal.timeoutDuration);

                // Start pulse animation
                StartPulseAnimation();

                isVisible = true;
            });

            Debug.Log($"[MiracleReminderUI] Showing reminder for {signal.miracleType}");
        }

        private void HideReminder() {
            if (!isVisible) return;

            StopAllCoroutinesAndTweens();

            AnimateOut(() => {
                parentRudraAlert.SetActive(false);
                isVisible = false;
            });

            Debug.Log($"[MiracleReminderUI] Hiding reminder for {currentMiracleType}");
        }

        private void HideReminderImmediate() {
            StopAllCoroutinesAndTweens();

            parentRudraAlert.SetActive(false);
            isVisible = false;

            if (rectTransform != null) {
                rectTransform.anchoredPosition = hiddenPosition;
            }
        }

        private void SetupReminderUI(ShowMiracleReminderSignal signal) {
            // Set header text
            //if (txtHeader != null)
            //{
            //    txtHeader.text = signal.headerText;
            //}

            if (txtHeaderSecondary != null) {
                txtHeaderSecondary.text = localizationService.Get(signalRef.miracleConfig.miracleNameKey, txtHeaderSecondary); ;
            }

            // Set icon
            if (imgIcon != null && signal.iconSprite != null) {
                imgIcon.sprite = signal.iconSprite;
                imgIcon.color = Color.white;
            }

            // Set multiplier
            if (imgMultiplier != null && signal.multiplierSprite != null) {
                imgMultiplier.sprite = signal.multiplierSprite;
                imgMultiplier.gameObject.SetActive(true);
            } else if (imgMultiplier != null) {
                imgMultiplier.gameObject.SetActive(false);
            }

            // Reset slider
            if (timeoutSlider != null) {
                timeoutSlider.value = 1f;
            }

            // Ensure watch ads button is visible and interactable
            if (imgWatchAds != null) {
                imgWatchAds.color = Color.white;
            }

            if (btnWatchAds != null) {
                btnWatchAds.interactable = true;
            }
        }
        #endregion

        #region Animations
        private void AnimateIn(System.Action onComplete = null) {
            if (rectTransform == null) {
                onComplete?.Invoke();
                return;
            }

            currentTween?.Kill();

            // Set initial position
            rectTransform.anchoredPosition = hiddenPosition;

            // Animate to visible position
            currentTween = rectTransform.DOAnchorPos(visiblePosition, slideInDuration)
                .SetEase(Ease.OutBack)
                .OnComplete(() => onComplete?.Invoke());
        }

        private void AnimateOut(System.Action onComplete = null) {
            if (rectTransform == null) {
                onComplete?.Invoke();
                return;
            }

            currentTween?.Kill();

            // Animate to hidden position
            currentTween = rectTransform.DOAnchorPos(hiddenPosition, slideOutDuration)
                .SetEase(Ease.InBack)
                .OnComplete(() => onComplete?.Invoke());
        }

        private void StartPulseAnimation() {
            if (imgIcon == null) return;

            pulseAnimation?.Kill();

            pulseAnimation = imgIcon.transform.DOScale(pulseScale, pulseDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        }

        private void StopPulseAnimation() {
            pulseAnimation?.Kill();

            if (imgIcon != null) {
                imgIcon.transform.localScale = Vector3.one;
            }
        }
        #endregion

        #region Timeout Logic
        private void StartTimeoutTimer(float duration) {
            if (timeoutCoroutine != null) {
                StopCoroutine(timeoutCoroutine);
            }

            timeoutCoroutine = StartCoroutine(TimeoutCoroutine(duration));
        }

        private IEnumerator TimeoutCoroutine(float duration) {
            float elapsed = 0f;

            while (elapsed < duration) {
                elapsed += Time.deltaTime;
                float progress = 1f - (elapsed / duration);

                // Update slider
                if (timeoutSlider != null) {
                    timeoutSlider.value = progress;
                }

                // Fade watch ads button as it gets closer to timeout
                if (imgWatchAds != null && progress < 0.3f) {
                    float alpha = progress / 0.3f;
                    imgWatchAds.color = new Color(1f, 1f, 1f, alpha);
                }

                yield return null;
            }

            // Timeout reached
            OnReminderTimeout();
        }

        private void OnReminderTimeout() {
            // Send timeout signal
            signalManager?.SendSignal(new MiracleReminderTimeoutSignal { miracleType = currentMiracleType });

            // Hide the reminder
            HideReminder();
        }
        #endregion

        #region Button Handlers
        private void OnWatchAdClicked() {
            if (!isVisible) return;

            string adPlacement = GetAdPlacement(currentMiracleType);

            if (!AdsManager.Instance.IsAdReady(adPlacement)) {
                Debug.Log($"[MiracleReminderUI] Ad not ready for {currentMiracleType}");
                // Try to load ad for next time
                AdsManager.Instance.LoadAd(adPlacement);
                return;
            }

            // Disable button to prevent multiple clicks
            if (btnWatchAds != null) {
                btnWatchAds.interactable = false;
            }

            // Send ad clicked signal
            signalManager?.SendSignal(new MiracleReminderAdClickedSignal { miracleType = currentMiracleType });

            // Show ad
            AdsManager.Instance.ShowAd(adPlacement, (success, result) => {
                if (success) {
                    OnAdWatchSuccess();
                } else {
                    OnAdWatchFailed();
                }
            });

            // Analytics
            AnalyticsManager.Instance?.LogEvent("miracle_reminder_ad_click", AnalyticsProviders.Firebase,
                new AnalyticsParameter("miracle_type", currentMiracleType.ToString()),
                new AnalyticsParameter("placement", adPlacement));
        }

        private void OnReminderClicked() {
            if (!isVisible) return;

            // Take camera to Saadhu Rudra and open popup
            if (cameraMovement != null) {
                // You may need to adjust this based on your camera system
                // This should move camera to Saadhu Rudra's position
                var saadhuInteractable = FindFirstObjectByType<SaadhuRudraInteractable>();
                if (saadhuInteractable != null) {
                    // Move camera to Saadhu Rudra
                    cameraMovement.MoveCameraToTransform(saadhuInteractable.transform, true);
                }
            }

            // Open Saadhu Rudra popup
            signalManager?.SendSignal(new OpenSaadhuRudraPopupSignal());

            // Analytics
            //AnalyticsManager.Instance?.LogEvent("miracle_reminder_clicked", AnalyticsProviders.Firebase,
            //    new AnalyticsParameter("miracle_type", currentMiracleType.ToString()));

            Debug.Log($"[MiracleReminderUI] Reminder clicked for {currentMiracleType}");
        }

        private void OnAdWatchSuccess() {
            // Activate the miracle through the booster manager
            var boosterManager = ServiceLocator.GetService<TempleBoosterManager>();
            if (boosterManager != null) {
                switch (currentMiracleType) {
                    case MiracleType.RudraAarti:
                        boosterManager.ActivateAarti();
                        break;
                    case MiracleType.SevaShakti:
                        boosterManager.ActivateVIPDarshan();
                        break;
                    case MiracleType.BhaktAakarshan:
                        boosterManager.ActivateBhajan();
                        break;
                }
            }

            HideReminderImmediate();
            // Analytics
            AnalyticsManager.Instance?.LogEvent(AnalyticsEventNames.AdWatch, AnalyticsProviders.Firebase,
                new AnalyticsParameter(AnalyticsParameterNames.Placement, GetAdPlacement(currentMiracleType)),
                new AnalyticsParameter("source", "miracle_reminder"));

            Debug.Log($"[MiracleReminderUI] Ad watch successful for {currentMiracleType}");
        }

        private void OnAdWatchFailed() {
            // Re-enable button
            if (btnWatchAds != null) {
                btnWatchAds.interactable = true;
            }

            HideReminderImmediate();
            Debug.Log($"[MiracleReminderUI] Ad watch failed for {currentMiracleType}");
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

        #region Public Methods
        public bool IsReminderVisible() {
            return isVisible;
        }

        public MiracleType GetCurrentMiracleType() {
            return currentMiracleType;
        }

        public void ForceHide() {
            HideReminderImmediate();
        }
        #endregion

        #region Debug Methods
        [ContextMenu("Test Show Rudra's Aarti")]
        public void TestShowRudrasAarti() {
            var signal = new ShowMiracleReminderSignal {
                miracleType = MiracleType.RudraAarti,
                headerText = "Now Available!",
                titleText = "PUNYA PRAKASH",
                timeoutDuration = 15f
            };
            OnShowReminder(signal);
        }

        [ContextMenu("Test Hide Reminder")]
        public void TestHideReminder() {
            HideReminder();
        }
        #endregion
        #endregion
    }

    public class HideMiracleReminderSignal {
        public MiracleType miracleType;
    }
}
