using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using NaughtyAttributes;
using UnityEngine.UI;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.UI;
using Nukebox.Input;
using Utils.Signals;

using TMPro;
using Utils.ServiceLocator;
using Nukebox.Games.Ads;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.Analytics.Core;
using System;

public class WatchAdWorldOverlayController : MonoBehaviour
{
    [ReadOnly][SerializeField]
    private Button watchAdButton;

    [SerializeField]
    private TextMeshProUGUI speedUpText;
    [SerializeField]
    private GaneshUnlockConfigSO ganeshUnlockConfigSO;
    [SerializeField] private GameObject toolTip;

    private TempleUpgradeManager templeUpgradeManager;
    private GaneshaRenovationManager ganeshaRenovationManager;

    private SpecialMandirSpawnManager specialMandirSpawnManager;

    [SerializeField] private bool isSpecialMandir;
    [SerializeField] private FacilityTypes facility;

    private void Awake()
    {
        watchAdButton ??= GetComponent<Button>();

        watchAdButton.onClick.AddListener(() =>
        {
            if (isSpecialMandir)
            {
                specialMandirSpawnManager ??= ServiceLocator.GetService<SpecialMandirSpawnManager>();

                if (!AdsManager.Instance.IsAdReady(AdsPlacement.SpeedUp))
                {
                    ShowToolTip();
                    return;
                }

                AdsManager.Instance.ShowAd(AdsPlacement.SpeedUp, (success, result) =>
                {
                    if (success)
                    {
                        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.AdWatch, AnalyticsProviders.Firebase,
                            new AnalyticsParameter(AnalyticsParameterNames.Placement, AdsPlacement.SpeedUp));

                        specialMandirSpawnManager.SkipTimeWithAd(facility);
                    }
                });
            }
            else
            {
                templeUpgradeManager ??= ServiceLocator.GetService<TempleUpgradeManager>();
                ganeshaRenovationManager ??= ServiceLocator.GetService<GaneshaRenovationManager>();

                if (!AdsManager.Instance.IsAdReady(AdsPlacement.SpeedUp))
                {
                    ShowToolTip();
                    return;
                }

                AdsManager.Instance.ShowAd(AdsPlacement.SpeedUp, (success, result) =>
                {
                    if (success)
                    {
                        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.AdWatch, AnalyticsProviders.Firebase,
                            new AnalyticsParameter(AnalyticsParameterNames.Placement, AdsPlacement.SpeedUp));

                        if (ganeshaRenovationManager.CurrentStatus == GaneshaRenovationStatus.IN_PROGRESS)
                        {
                            ganeshaRenovationManager.DeductTimeAsync(ganeshUnlockConfigSO.SpeedUpTimeInSeconds);
                        }

                        if (templeUpgradeManager.TempleCurrentStatus == TempleStatus.RENOVATING)
                        {
                            templeUpgradeManager.DeductTimeAsync(templeUpgradeManager.TempleUpgradeTimeConfig.SpeedUpTimeInSeconds);
                        }
                    }
                });
            }
        });
    }

    private void ShowToolTip()
    {
        if (toolTip == null)
        {
            Debug.LogWarning("Tooltip GameObject is not assigned.");
            return;
        }

        // Only show if not already active
        if (!toolTip.activeSelf)
        {
            toolTip.SetActive(true);

            // Hide it after 2 seconds
            CancelInvoke(nameof(HideToolTip));
            Invoke(nameof(HideToolTip), 2f);
        }
    }

    private void HideToolTip()
    {
        if (toolTip != null && toolTip.activeSelf)
            toolTip.SetActive(false);
    }


    private void OnEnable()
    {
        //SetLocaText();

        //Language Listeners
        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += OnLanguageChange;
    }

    private void Start()
    {
        SetLocaText();
    }

    private void SetLocaText()
    {
        if (isSpecialMandir)
        {
            var specialMandirSpawnManager = ServiceLocator.GetService<SpecialMandirSpawnManager>();

            if (!specialMandirSpawnManager.FacilityConfigs.TryGetValue(facility, out var config))
            {
                Debug.LogError($"[SpecialMandirSpawnManager] No config found for facility: {facility}");
                return;
            }

            int speedUpTimeSec = Mathf.CeilToInt(config.GetSpeedUpTimeInSeconds());

            int speedUpTimeMin = Mathf.CeilToInt(speedUpTimeSec / 60f);

            string speedUpLocalization = LocalizationManager.Instance.Service.Get("Renovation_Speed_UP", speedUpText);
            speedUpLocalization = SafeFormatter.TryFormat(speedUpLocalization, $"{speedUpTimeMin}");

            speedUpText.text = speedUpLocalization;
        }
        else
        {
            // Ensure templeUpgradeManager is fetched if not already
            templeUpgradeManager ??= ServiceLocator.GetService<TempleUpgradeManager>();
            if (templeUpgradeManager == null)
            {
                Debug.LogError("TempleUpgradeManager is not available.");
                return;
            }

            // Ensure speedUpText is assigned
            if (speedUpText == null)
            {
                Debug.LogError("SpeedUpText is not assigned.");
                return;
            }

            // Ensure LocalizationManager is available
            if (LocalizationManager.Instance?.Service == null)
            {
                Debug.LogError("LocalizationManager Service is not available.");
                return;
            }

            // Determine time in minutes
            int speedUpTimeSeconds = Mathf.CeilToInt(ganeshUnlockConfigSO != null
                ? ganeshUnlockConfigSO.SpeedUpTimeInSeconds
                : templeUpgradeManager.TempleUpgradeTimeConfig?.SpeedUpTimeInSeconds ?? 0);

            if (speedUpTimeSeconds <= 0)
            {
                Debug.LogWarning("Speed up time is not valid.");
                return;
            }

            int speedUpTimeMinutes = Mathf.CeilToInt(speedUpTimeSeconds / 60f);

            // Get localized text and format it
            string speedUpLoca = LocalizationManager.Instance.Service.Get("Renovation_Speed_UP", speedUpText);
            speedUpLoca = SafeFormatter.TryFormat(speedUpLoca, $"{speedUpTimeMinutes}");

            // Apply to UI
            speedUpText.text = speedUpLoca;
        }
    }

    private void OnLanguageChange()
    {
        SetLocaText();
    }

    private void OnDisable()
    {
        //Language Listeners
        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= OnLanguageChange;
    }

}