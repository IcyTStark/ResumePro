using System;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Feature.WallPaper.Controller;
using Nukebox.Games.Feature.WallPaper.WebView;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Feature.WallPaper.View
{
	public class WallPaperIcon : MonoBehaviour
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

            if (SaveSystemHelper.WallPaper.Data == null)
            {
                Debug.LogWarning("SaveManager or game data is not available", this);
                notificationIcon.SetActive(false);
                return;
            }

            var gameData = SaveSystemHelper.GameData.Data;
            var wallPaperSaveData = SaveSystemHelper.WallPaper.Data;

            int currentDivinityLevel = gameData.divinityLevel;
            int lastInteractedDivinity = wallPaperSaveData?.lastInteractedDivinity ?? 0;

            bool shouldShowNotification = currentDivinityLevel > lastInteractedDivinity;
            notificationIcon.SetActive(shouldShowNotification);
        }

        public void OnIconClick()
        {
            var gameData = SaveSystemHelper.GameData.Data;
            var wallPaperSaveData = SaveSystemHelper.WallPaper.Data;

            if (wallPaperSaveData == null)
            {
                Debug.LogWarning("Cannot update wallpaper save data - SaveManager not available", this);
                return;
            }

            FeedbackManager.Instance.PlayUIButtonSound();
            wallPaperSaveData.lastInteractedDivinity = gameData.divinityLevel;
            UpdateNotificationIcon();
            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.UiButtonClick, AnalyticsProviders.Firebase, new AnalyticsParameter("pop_up", "wallpaper"));

            WallPaperIconHandler.Instance?.OpenWallPaperView();
        }
    }
}
