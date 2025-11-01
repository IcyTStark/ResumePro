using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using Nukebox.Games.Localization.Core;
using UnityEngine;

namespace Nukebox.Games.Feedback
{
    [CreateAssetMenu(fileName = "FeedbackFormFirebaseConfig", menuName = "Firebase/FeedbackFormFirebaseAsset", order = 1)]
    public class FeedbackFormFirebaseConfig : FirebaseAsset
    {
        #region Variables
        [SerializeField] private bool isEnabled;
        [SerializeField] private int unlockMinDivinity;
        [SerializeField] private int unlockMaxDivinity;
        [SerializeField] private string feedbackFormBaseUrlEnglish;
        [SerializeField] private string feedbackFormBaseUrlHindi;
        #endregion

        #region Methods
        public bool IsEnabled(int currentDivinityLevel)
        {
            if (!isEnabled) return false;

            // If max is less than min, treat it as "no upper limit"
            if (unlockMaxDivinity <= unlockMinDivinity)
            {
                return currentDivinityLevel >= unlockMinDivinity;
            }

            return currentDivinityLevel >= unlockMinDivinity && currentDivinityLevel <= unlockMaxDivinity;
        }

        public string GetFeedbackFormUrl(Language language)
        {
            var feedbackFormBaseUrl = language == Language.English ? feedbackFormBaseUrlEnglish : feedbackFormBaseUrlHindi;
            if (string.IsNullOrWhiteSpace(feedbackFormBaseUrl))
            {
                Debug.LogError("Feedback form base URL is not configured");
                return string.Empty;
            }

            return feedbackFormBaseUrl;
        }
        #endregion
    }
}
