using System;
using System.Collections;
using Nukebox.Games.Ads;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games.Feature.SaadhuRudraModule.Data;
using Nukebox.Games.Feature.SaadhuRudraModule.Managers;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Localization.Core;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Mission.Manager;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Feature.SaadhuRudraModule.UI {
    public class SaadhuMiracleUI : MonoBehaviour {
        private class ProgressData {
            public float remainingTime;
            public float totalTime;
            public string displayText;
        }

        #region Variables
        [Header("Icon Container")]
        [SerializeField] private TextMeshProUGUI txtHeader;
        [SerializeField] private Image imgIcon;
        [SerializeField] private Image imgMultiplier;

        [Header("Button Container")]
        [SerializeField] private Button btnWatchAds;
        [SerializeField] private Button btnWatchAdsDisabled;
        [SerializeField] private Image imgLocked;
        [SerializeField] private TextMeshProUGUI txtLocked;
        [SerializeField] private Image divinityIcon;
        [SerializeField] private TextMeshProUGUI divinityText;
        [SerializeField] private GameObject freeTextObject;
        [SerializeField] private GameObject adIconObject;
        [SerializeField] private GameObject tooltip;
        //[SerializeField] private TextMeshProUGUI tooltipText;

        [Header("Slider/Progress")]
        [SerializeField] private Image sliderBg;
        [SerializeField] private Slider progressSlider;
        [SerializeField] private TextMeshProUGUI txtCount;

        private MiracleType miracleType;
        private MiracleConfig config;
        private MiracleState currentState;
        private SaadhuRudraPopupUI parentPopup;
        private ILocalizationService localizationService;
        private Coroutine progressCoroutine;
        private TempleBoosterManager templeBoosterManager;
        private ProgressData pendingProgressData;

        public int UnlockDivinityLevel { get; set; }
        public float Duration { get; set; }
        public float Cooldown { get; set; }

        public static event Action OnAnyTooltipOpened;
        public static event Action OnAnyTooltipClosed;

        #endregion

        #region Methods
        public void Initialize(MiracleType type, MiracleConfig miracleConfig) {
            miracleType = type;
            config = miracleConfig;
            parentPopup = GetComponentInParent<SaadhuRudraPopupUI>();
            localizationService = LocalizationManager.Instance.Service;
            templeBoosterManager ??= ServiceLocator.GetService<TempleBoosterManager>();

            if (type == MiracleType.RudraAarti) {
                SetBoosterConfigValues(templeBoosterManager.AartiConfigSO.UnlockLevel, templeBoosterManager.AartiConfigSO.ActiveTimerInSeconds, templeBoosterManager.AartiConfigSO.CooldownTimeInSeconds);
            } else if (type == MiracleType.BhaktAakarshan) {
                SetBoosterConfigValues(templeBoosterManager.BhajanConfigSO.UnlockLevel, templeBoosterManager.BhajanConfigSO.ActiveTimerInSeconds, templeBoosterManager.BhajanConfigSO.CooldownTimeInSeconds);
            } else if (type == MiracleType.SevaShakti) {
                SetBoosterConfigValues(templeBoosterManager.VipDarshanConfigSO.UnlockLevel, templeBoosterManager.VipDarshanConfigSO.ActiveTimerInSeconds, templeBoosterManager.VipDarshanConfigSO.CooldownTimeInSeconds);
            }

            SetupUI();
            SetupButtonListeners();
            btnWatchAdsDisabled.interactable = true;
        }

        private void SetBoosterConfigValues(int unlockLevel, int activeTimerInSeconds, int cooldownTimeInSeconds) {
            UnlockDivinityLevel = unlockLevel;
            Duration = activeTimerInSeconds;
            Cooldown = cooldownTimeInSeconds;
        }

        private void SetupUI() {
            // Set miracle icon
            if (config.miracleIcon != null)
                imgIcon.sprite = config.miracleIcon;

            // Set miracle name
            string miracleName = localizationService?.Get(config.miracleNameKey, txtHeader) ?? GetDefaultMiracleName();
            txtHeader.text = miracleName;

            // Set multiplier display (this should show the effect percentage)
            // You might want to format this based on your design requirements
        }

        private string GetDefaultMiracleName() {
            return miracleType switch {
                MiracleType.RudraAarti => "RUDRA'S AARTI",
                MiracleType.BhaktAakarshan => "BHAKT AAKARSHAN",
                MiracleType.SevaShakti => "SEVA SHAKTI",
                _ => "MIRACLE"
            };
        }

        private void SetupButtonListeners() {
            btnWatchAds.onClick.AddListener(OnWatchAdClicked);
            btnWatchAdsDisabled.onClick.AddListener(OnDisabledButtonClicked);
            OnAnyTooltipOpened += HandleOtherTooltipOpened;
            OnAnyTooltipClosed += HandleAnyTooltipClosed;
        }

        private void OnEnable() {
            if (pendingProgressData != null) {
                progressCoroutine = StartCoroutine(UpdateProgressCoroutine(
                    pendingProgressData.remainingTime,
                    pendingProgressData.totalTime,
                    pendingProgressData.displayText));
                pendingProgressData = null; // Clear pending data
            }

            // Start checking ad availability periodically when UI is enabled
            StartCoroutine(CheckAdAvailabilityPeriodically());
        }

        private void OnDisable() {
            // Stop any running coroutines when UI is disabled
            StopAllCoroutines();
        }

        private IEnumerator CheckAdAvailabilityPeriodically() {
            while (gameObject.activeInHierarchy) {
                // Only check if we're in Available state and ad is not ready
                if (currentState == MiracleState.Available) {
                    var adPlacement = GetAdPlacement(miracleType);
                    bool isAdReady = AdsManager.Instance.IsAdReady(adPlacement);

                    // If ad availability changed, refresh UI
                    bool shouldShowEnabledButton = btnWatchAds.gameObject.activeInHierarchy;
                    if (isAdReady && !shouldShowEnabledButton) {
                        // Ad became available, refresh UI
                        SetupAvailableState();
                    } else if (!isAdReady && shouldShowEnabledButton) {
                        // Ad became unavailable, refresh UI
                        SetupAvailableState();
                    }
                }

                yield return YieldInstructionPool.WaitForSecondsPooled(2f); // Check every 2 seconds
            }
        }

        public void RefreshUI() {
            currentState = GetCurrentMiracleState();
            UpdateUIBasedOnState();
        }

        private MiracleState GetCurrentMiracleState() {
            var gameData = SaveSystemHelper.GameData.Data;

            // Check if unlocked
            if (gameData.divinityLevel < UnlockDivinityLevel)
                return MiracleState.Locked;

            // Check if currently active
            if (IsMiracleActive())
                return MiracleState.Active;

            // Check if in cooldown
            if (IsMiracleInCooldown())
                return MiracleState.Cooldown;

            // Available to use
            return MiracleState.Available;
        }

        private bool HasUsedFreeMiracle(MiracleType type)
        {
            var data = SaveSystemHelper.GameData.Data;
            string key = $"FreeMiracleUsed_{type}";

            // Migrate legacy PlayerPrefs if present
            if (PlayerPrefs.HasKey(key))
            {
                int oldValue = PlayerPrefs.GetInt(key);
                data.SetMiracleValue(key, oldValue);
                PlayerPrefs.DeleteKey(key);
                SaveSystemHelper.GameData.MarkAsDirty();
            }

            return data.GetMiracleValue(key, 0) == 1;
        }

        private void MarkFreeMiracleUsed(MiracleType type)
        {
            var data = SaveSystemHelper.GameData.Data;
            string key = $"FreeMiracleUsed_{type}";
            data.SetMiracleValue(key, 1);
        }

        //private bool HasUsedFreeMiracle(MiracleType type)
        //{
        //    if(type == MiracleType.RudraAarti && !templeBoosterManager.AartiConfigSO.FreeForFirstTime)
        //    {
        //        return true;
        //    }

        //    if (type == MiracleType.BhaktAakarshan && !templeBoosterManager.BhajanConfigSO.FreeForFirstTime)
        //    {
        //        return true;
        //    }

        //    if (type == MiracleType.SevaShakti && !templeBoosterManager.VipDarshanConfigSO.FreeForFirstTime)
        //    {
        //        return true;
        //    }

        //    return PlayerPrefs.GetInt($"FreeMiracleUsed_{type}", 0) == 1;
        //}

        //private void MarkFreeMiracleUsed(MiracleType type)
        //{
        //    PlayerPrefs.SetInt($"FreeMiracleUsed_{type}", 1);
        //    PlayerPrefs.Save();
        //}

        private bool IsMiracleActive() {
            templeBoosterManager ??= ServiceLocator.GetService<TempleBoosterManager>();

            return miracleType switch {
                MiracleType.RudraAarti => templeBoosterManager?.IsAartiActive() ?? false,
                MiracleType.BhaktAakarshan => templeBoosterManager?.IsBhajanActive() ?? false,
                MiracleType.SevaShakti => templeBoosterManager?.IsVipDarshanActive() ?? false,
                _ => false
            };
        }

        private bool IsMiracleInCooldown() {
            return miracleType switch {
                MiracleType.RudraAarti => templeBoosterManager?.IsAartiCoolDownActive() ?? false,
                MiracleType.BhaktAakarshan => templeBoosterManager?.IsBhajanCoolDownActive() ?? false,
                MiracleType.SevaShakti => templeBoosterManager?.IsVipDarshanCoolDownActive() ?? false,
                _ => false
            };
        }

        private void UpdateUIBasedOnState() {
            // Hide all states first
            btnWatchAds.gameObject.SetActive(false);
            btnWatchAdsDisabled.gameObject.SetActive(false);
            imgLocked.gameObject.SetActive(false);
            sliderBg.gameObject.SetActive(false);

            switch (currentState) {
                case MiracleState.Locked:
                    SetupLockedState();
                    break;
                case MiracleState.Available:
                    SetupAvailableState();
                    break;
                case MiracleState.Active:
                    SetupActiveState();
                    break;
                case MiracleState.Cooldown:
                    SetupCooldownState();
                    break;
            }
        }

        private void SetupLockedState() {
            imgLocked.gameObject.SetActive(true);

            var parentConfig = parentPopup.GetComponent<SaadhuRudraPopupUI>();
            string unlockText = localizationService?.Get("Booster_unlock", txtLocked) ?? "UNLOCK AT";

            txtLocked.text = unlockText;
            divinityText.text = UnlockDivinityLevel.ToString();
        }

        //private void SetupAvailableState() {
        //    // Check if ad is ready
        //    var adPlacement = GetAdPlacement(miracleType);
        //    bool isAdReady = AdsManager.Instance.IsAdReady(adPlacement);

        //    if (isAdReady) {
        //        btnWatchAds.gameObject.SetActive(true);
        //        btnWatchAdsDisabled.gameObject.SetActive(false);
        //    } else {
        //        btnWatchAds.gameObject.SetActive(false);
        //        btnWatchAdsDisabled.gameObject.SetActive(true);

        //        // Load ad for next time
        //        AdsManager.Instance.LoadAd(adPlacement);

        //        // Show "Ad unavailable" text
        //        // sliderBg.gameObject.SetActive(true);
        //        // txtCount.text = localizationService?.Get("Ad_unavailable", txtCount) ?? "AD UNAVAILABLE";
        //        progressSlider.value = 0f;
        //    }
        //}

        private void SetupAvailableState()
        {
            bool hasUsedFree = HasUsedFreeMiracle(miracleType);

            if (!hasUsedFree)
            {
                // First-time free use
                btnWatchAds.gameObject.SetActive(true);
                btnWatchAdsDisabled.gameObject.SetActive(false);

                freeTextObject.SetActive(true);
                adIconObject.SetActive(false);
            }
            else
            {
                // Normal ad-based activation
                var adPlacement = GetAdPlacement(miracleType);
                bool isAdReady = AdsManager.Instance.IsAdReady(adPlacement);

                freeTextObject.SetActive(false);
                adIconObject.SetActive(true);

                if (isAdReady)
                {
                    btnWatchAds.gameObject.SetActive(true);
                    btnWatchAdsDisabled.gameObject.SetActive(false);
                }
                else
                {
                    btnWatchAds.gameObject.SetActive(false);
                    btnWatchAdsDisabled.gameObject.SetActive(true);

                    AdsManager.Instance.LoadAd(adPlacement);
                    progressSlider.value = 0f;
                }
            }
        }

        private void SetupActiveState() {
            btnWatchAdsDisabled.gameObject.SetActive(false);
            sliderBg.gameObject.SetActive(true);

            float remainingTime = GetMiracleRemainingTime();
            float totalTime = GetMiracleTotalTime();

            StartProgressCoroutine(remainingTime, totalTime, "ACTIVE");
        }

        private void SetupCooldownState() {
            btnWatchAdsDisabled.gameObject.SetActive(false);
            sliderBg.gameObject.SetActive(true);

            float remainingCooldown = GetMiracleCooldownRemainingTime();
            float totalCooldown = GetMiracleCooldownTotalTime();

            StartProgressCoroutine(remainingCooldown, totalCooldown, "COOLDOWN");
        }

        private void StartProgressCoroutine(float remainingTime, float totalTime, string displayText) {
            if (progressCoroutine != null)
                StopCoroutine(progressCoroutine);

            if (gameObject.activeInHierarchy) {
                progressCoroutine = StartCoroutine(UpdateProgressCoroutine(remainingTime, totalTime, displayText));
            } else {
                // Store data to start later when GameObject becomes active
                pendingProgressData = new ProgressData {
                    remainingTime = remainingTime,
                    totalTime = totalTime,
                    displayText = displayText
                };
            }
        }

        private IEnumerator UpdateProgressCoroutine(float remainingTime, float totalTime, string displayText) {
            while (remainingTime > 0) {
                // Get live remaining time from TempleBoosterManager for accuracy
                if (displayText == "ACTIVE") {
                    remainingTime = GetMiracleRemainingTime();
                    totalTime = GetMiracleTotalTime();
                } else if (displayText == "COOLDOWN") {
                    remainingTime = GetMiracleCooldownRemainingTime();
                    totalTime = GetMiracleCooldownTotalTime();
                }

                if (remainingTime <= 0) break;

                float progress = remainingTime / totalTime;
                progressSlider.value = progress;

                int minutes = Mathf.FloorToInt(remainingTime / 60);
                int seconds = Mathf.FloorToInt(remainingTime % 60);
                txtCount.text = $"{minutes:00}:{seconds:00}";

                yield return YieldInstructionPool.WaitForSecondsPooled(0.1f); // Update every 0.1 seconds for smooth slider
            }

            // Timer finished, refresh UI
            progressSlider.value = 0f;
            txtCount.text = "";
            RefreshUI();
        }

        //private void OnWatchAdClicked() {
        //    if (currentState != MiracleState.Available)
        //        return;

        //    var adPlacement = GetAdPlacement(miracleType);
        //    if (!AdsManager.Instance.IsAdReady(adPlacement)) {
        //        AdsManager.Instance.LoadAd(adPlacement);
        //        Debug.Log($"Ad not ready for {miracleType}, loading...");
        //        return;
        //    }

        //    // Hide any UI hints
        //    var signalManager = ServiceLocator.GetService<ISignalManager>();
        //    signalManager?.SendSignal<HideHandTap>(null);

        //    AdsManager.Instance.ShowAd(adPlacement, (success, result) => {
        //        if (success) {
        //            OnAdWatchSuccess();
        //        } else {
        //            Debug.Log($"Ad watch failed for {miracleType}");
        //        }
        //    });
        //}

        private void OnWatchAdClicked()
        {
            if (currentState != MiracleState.Available)
                return;

            if (!HasUsedFreeMiracle(miracleType))
            {
                // First activation is free
                MarkFreeMiracleUsed(miracleType);
                OnAdWatchSuccess();
                return;
            }

            var adPlacement = GetAdPlacement(miracleType);
            if (!AdsManager.Instance.IsAdReady(adPlacement))
            {
                AdsManager.Instance.LoadAd(adPlacement);
                Debug.Log($"Ad not ready for {miracleType}, loading...");
                return;
            }

            var signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager?.SendSignal<HideHandTap>(null);

            AdsManager.Instance.ShowAd(adPlacement, (success, result) => {
                if (success)
                {
                    OnAdWatchSuccess();
                }
                else
                {
                    Debug.Log($"Ad watch failed for {miracleType}");
                }
            });
        }

        private void HandleOtherTooltipOpened()
        {
            // Hide this tooltip if another one opened
            if (tooltip.activeSelf)
                tooltip.SetActive(false);
        }

        private void HandleAnyTooltipClosed()
        {
            // Can be used if you want to respond when all are closed (optional)
        }

        private string GetAdPlacement(MiracleType miracleType) {
            return miracleType switch {
                MiracleType.RudraAarti => AdsPlacement.Aarati,
                MiracleType.BhaktAakarshan => AdsPlacement.Bhajan,
                MiracleType.SevaShakti => AdsPlacement.VIP,
                _ => AdsPlacement.Aarati
            };
        }

#if UNITY_EDITOR
        [ContextMenu("Reset Free Miracles")]
        private void ResetFreeMiracles()
        {
            PlayerPrefs.DeleteKey("FreeMiracleUsed_RudraAarti");
            PlayerPrefs.DeleteKey("FreeMiracleUsed_BhaktAakarshan");
            PlayerPrefs.DeleteKey("FreeMiracleUsed_SevaShakti");
        }
#endif

        private void OnAdWatchSuccess() {
            // Analytics
            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.AdWatch, AnalyticsProviders.Firebase,
                new AnalyticsParameter(AnalyticsParameterNames.Placement, GetAdPlacement(miracleType)));

            // Activate miracle through TempleBoosterManager
            switch (miracleType) {
                case MiracleType.RudraAarti:
                    templeBoosterManager?.ActivateAarti();
                    break;
                case MiracleType.BhaktAakarshan:
                    templeBoosterManager?.ActivateBhajan();
                    break;
                case MiracleType.SevaShakti:
                    templeBoosterManager?.ActivateVIPDarshan();
                    break;
            }

            var signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager?.SendSignal(new HideMiracleReminderSignal { miracleType = this.miracleType });

            // Update analytics data
            try {
                switch (miracleType) {
                    case MiracleType.RudraAarti:
                        SaveSystemHelper.Analytics.Data.totalAartiPerformed++;
                        break;
                    case MiracleType.BhaktAakarshan:
                        // Add analytics field if needed for bhajan
                        break;
                    case MiracleType.SevaShakti:
                        // Add analytics field if needed for vip darshan
                        break;
                }
                SaveSystemHelper.Analytics.MarkAsDirty();
            } catch (Exception ex) {
                Debug.LogException(ex);
            }

            // Close popup
            CloseParentPopup();

            Debug.Log($"Miracle {miracleType} activated successfully");
        }

        private void OnDisabledButtonClicked()
        {
            if (currentState == MiracleState.Available)
            {
                var adPlacement = GetAdPlacement(miracleType);
                bool isAdReady = AdsManager.Instance.IsAdReady(adPlacement);

                if (!isAdReady)
                {
                    Debug.Log($"Trying to load ad for {miracleType}");
                    AdsManager.Instance.LoadAd(adPlacement);

                    // Notify others to close their tooltips
                    OnAnyTooltipOpened?.Invoke();

                    // Show this instance’s tooltip
                    tooltip.SetActive(true);

                    //tooltipText.text = localizationService.Get(Application.internetReachability == NetworkReachability.NotReachable ? "" : "Ad_unavailable", tooltipText);
                    // Notify listeners that a tooltip is open (optional)
                    StartCoroutine(HideTooltipAfterDelay(3f));

                    // Refresh ad availability
                    StartCoroutine(RefreshAfterDelay(2f));
                }
            }
            else
            {
                tooltip.SetActive(false);
                OnAnyTooltipClosed?.Invoke();
            }
        }

        private IEnumerator HideTooltipAfterDelay(float delay)
        {
            yield return YieldInstructionPool.WaitForSecondsPooled(delay);
            if (tooltip.activeSelf)
            {
                tooltip.SetActive(false);
                OnAnyTooltipClosed?.Invoke();
            }
        }

        private IEnumerator RefreshAfterDelay(float delay) {
            yield return YieldInstructionPool.WaitForSecondsPooled(delay);
            if (currentState == MiracleState.Available) {
                SetupAvailableState();
            }
        }

        private void CloseParentPopup() {
            // Close the popup after successful ad watch
            var popup = GetComponentInParent<SaadhuRudraPopupUI>();
            popup?.ClosePopup();
        }

        private float GetMiracleRemainingTime() {
            return miracleType switch {
                MiracleType.RudraAarti => templeBoosterManager?.GetAartiRemainingTime() ?? 0f,
                MiracleType.BhaktAakarshan => templeBoosterManager?.GetBhajanRemainingTime() ?? 0f,
                MiracleType.SevaShakti => templeBoosterManager?.GetVIPDarshanRemainingTime() ?? 0f,
                _ => 0f
            };
        }

        private float GetMiracleTotalTime() {
            return miracleType switch {
                MiracleType.RudraAarti => templeBoosterManager?.GetAartiTotalTime() ?? Duration,
                MiracleType.BhaktAakarshan => templeBoosterManager?.GetBhajanTotalTime() ?? Duration,
                MiracleType.SevaShakti => templeBoosterManager?.GetVIPDarshanTotalTime() ?? Duration,
                _ => Duration
            };
        }

        private float GetMiracleCooldownRemainingTime() {
            return miracleType switch {
                MiracleType.RudraAarti => templeBoosterManager?.GetAartiCooldownRemainingTime() ?? 0f,
                MiracleType.BhaktAakarshan => templeBoosterManager?.GetBhajanCooldownRemainingTime() ?? 0f,
                MiracleType.SevaShakti => templeBoosterManager?.GetVIPDarshanCooldownRemainingTime() ?? 0f,
                _ => 0f
            };
        }

        private float GetMiracleCooldownTotalTime() {
            return miracleType switch {
                MiracleType.RudraAarti => templeBoosterManager?.GetAartiCooldownTotalTime() ?? Cooldown,
                MiracleType.BhaktAakarshan => templeBoosterManager?.GetBhajanCooldownTotalTime() ?? Cooldown,
                MiracleType.SevaShakti => templeBoosterManager?.GetVIPDarshanTotalTime() ?? Cooldown,
                _ => Cooldown
            };
        }
        #endregion
    }
}
