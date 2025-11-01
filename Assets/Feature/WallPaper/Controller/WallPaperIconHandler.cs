using System;
using Nukebox.Games.Feature.WallPaper.Firebase;
using Nukebox.Games.Feature.WallPaper.View;
using Nukebox.Games.Feature.WallPaper.WebView;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Feature.WallPaper.Controller
{
	public class WallPaperIconHandler: Singleton<WallPaperIconHandler>
	{
		[SerializeField] private WallPaperFirebaseConfig firebaseConfig;
		[SerializeField] private WallPaperIcon wallPaperIcon;

        private ISignalManager signalManager;

        private void OnEnable()
        {
            InitializeIcon();
            signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager.AddListener<OnDivinityLevelIncreased>(OnDivinityLevelUpdated);
        }

        private void OnDisable()
        {
            signalManager.RemoveListener<OnDivinityLevelIncreased>(OnDivinityLevelUpdated);
        }

        private void OnDivinityLevelUpdated(OnDivinityLevelIncreased increased)
        {
            InitializeIcon();
        }

        private void InitializeIcon()
        {
            if (!ValidateComponents())
                return;

            int currentDivinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
            bool shouldShowIcon = firebaseConfig.IsEnabled(currentDivinityLevel);

            wallPaperIcon.gameObject.SetActive(shouldShowIcon);            
        }


        public void OpenWallPaperView()
        {
            if (!ValidateComponents())
                return;


            if (SaveSystemHelper.GameData.Data == null)
            {
                Debug.LogError("Cannot open wallpaper view - game data not available");
                return;
            }

            int currentDivinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
            if (!firebaseConfig.IsEnabled(currentDivinityLevel))
            {
                Debug.LogWarning("Attempting to open wallpaper view but feature is disabled");
                return;
            }
            string wallpaperUrl = firebaseConfig.GetWallpaperUrl(currentDivinityLevel);

            if (string.IsNullOrEmpty(wallpaperUrl))
            {
                Debug.LogError("Cannot open wallpaper view - invalid URL");
                return;
            }

            Debug.Log($"Opening wallpaper URL: {wallpaperUrl}");
            WebViewOverlayController.Instance.ShowWebView(wallpaperUrl);// Application.OpenURL(wallpaperUrl);
        }

        private bool ValidateComponents()
        {
            if (firebaseConfig == null)
            {
                Debug.LogError("WallPaper Firebase Config is not assigned", this);
                return false;
            }

            if (wallPaperIcon == null)
            {
                Debug.LogError("WallPaper Icon is not assigned", this);
                return false;
            }

            return true;
        }
    }
}
