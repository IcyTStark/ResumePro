using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using System.Collections.Generic;
using UnityEngine;

namespace Nukebox.Games.Feature.WallPaper.Firebase
{
    [CreateAssetMenu(fileName = "WallPaperFirebaseConfig", menuName = "Firebase/WallPaperFirebaseAsset", order = 1)]
    public class WallPaperFirebaseConfig : FirebaseAsset
    {
        [SerializeField] private bool isEnabled;
        [SerializeField] private int unlockAtDivinity;
        [SerializeField] private string wallPaperBaseUrl;
        [SerializeField] private string wallPaperQueryFormat;

        public bool IsEnabled(int currentDivinitLevel)
        {
            return isEnabled && currentDivinitLevel >= unlockAtDivinity;
        }

        public string GetWallpaperUrl(int divinityLevel)
        {
            if (string.IsNullOrWhiteSpace(wallPaperBaseUrl))
            {
                Debug.LogError("Wallpaper base URL is not configured");
                return string.Empty;
            }
            var queryFormat = string.Format(wallPaperQueryFormat, divinityLevel);
            return $"{wallPaperBaseUrl}{queryFormat}";
        }
    }
}