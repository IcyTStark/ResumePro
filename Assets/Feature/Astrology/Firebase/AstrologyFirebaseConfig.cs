using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using System.Collections.Generic;
using UnityEngine;

namespace Nukebox.Games.Feature.Astrology.Firebase
{
    [CreateAssetMenu(fileName = "AstrologyFirebaseConfig", menuName = "Firebase/AstrologyFirebaseAsset", order = 1)]
    public class AstrologyFirebaseConfig : FirebaseAsset
    {
        [SerializeField] private bool isEnabled;
        [SerializeField] private int unlockAtDivinity;
        [SerializeField] private string astrologyBaseUrl;

        public bool IsEnabled(int currentDivinitLevel)
        {
            return isEnabled && currentDivinitLevel >= unlockAtDivinity;
        }

        public string GetAstrologyUrl()
        {
            if (string.IsNullOrWhiteSpace(astrologyBaseUrl))
            {
                Debug.LogError("Astrology base URL is not configured");
                return string.Empty;
            }
            return astrologyBaseUrl;
        }
    }
}