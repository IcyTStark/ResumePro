using System;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Feature.Astrology.Controller;
using Nukebox.Games.Feature.WallPaper.WebView;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Feature.Astrology.View
{
	public class AstrologyIcon : MonoBehaviour
	{
        [Header("UI References")]
        [SerializeField] private GameObject notificationIcon;
        private ISignalManager signalManager;

        private void OnEnable()
        {
            Init();
            signalManager.AddListener<OnDivinityLevelIncreased>(OnDivinityLevelUpdated);
        }

        private void OnDisable()
        {
            signalManager.RemoveListener<OnDivinityLevelIncreased>(OnDivinityLevelUpdated);
        }

        private void OnDivinityLevelUpdated(OnDivinityLevelIncreased increased)
        {
            UpdateNotificationIcon();
        }

        private void Init()
        {
            UpdateNotificationIcon();
            signalManager = ServiceLocator.GetService<ISignalManager>();
        }

        private void UpdateNotificationIcon()
        {
            if (notificationIcon == null)
            {
                Debug.LogError($"Notification icon is not assigned on {gameObject.name}", this);
                return;
            }

            if (SaveSystemHelper.GameData.Data == null)
            {
                Debug.LogWarning("SaveManager or game data is not available", this);
                notificationIcon.SetActive(false);
                return;
            }

            // Notification icon is always on when feature is available
            notificationIcon.SetActive(true);
        }

        public void OnIconClick()
        {
            var gameData = SaveSystemHelper.GameData.Data;

            if (gameData == null)
            {
                Debug.LogWarning("Cannot access astrology - game data not available", this);
                return;
            }

            FeedbackManager.Instance.PlayUIButtonSound();
            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.UiButtonClick, AnalyticsProviders.Firebase, new AnalyticsParameter("pop_up", "astrology"));

            AstrologyIconHandler.Instance?.OpenAstrologyView();
        }
    }
}