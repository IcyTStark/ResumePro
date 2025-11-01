using Nukebox.Games.Feature.WallPaper.WebView;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Feedback
{
    public class FeedbackFormIconHandler : Singleton<FeedbackFormIconHandler>
    {
        #region Variables
        [SerializeField] private FeedbackFormFirebaseConfig firebaseConfig;
        [SerializeField] private FeedbackFormIcon feedbackFormIcon;
        private ISignalManager signalManager;
        #endregion

        #region Methods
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
            feedbackFormIcon.gameObject.SetActive(shouldShowIcon);
        }

        public void OpenFeedbackFormView()
        {
            if (!ValidateComponents())
                return;

            if (SaveSystemHelper.GameData.Data == null)
            {
                Debug.LogError("Cannot open feedback form view - game data not available");
                return;
            }

            int currentDivinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;

            if (!firebaseConfig.IsEnabled(currentDivinityLevel))
            {
                Debug.LogWarning("Attempting to open feedback form view but feature is disabled");
                return;
            }

            string feedbackFormUrl = firebaseConfig.GetFeedbackFormUrl(SaveSystemHelper.Preferences?.Data?.savedLanguage ?? Localization.Core.Language.English);

            if (string.IsNullOrEmpty(feedbackFormUrl))
            {
                Debug.LogError("Cannot open feedback form view - invalid URL");
                return;
            }

            Debug.Log($"Opening feedback form URL: {feedbackFormUrl}");
            WebViewOverlayController.Instance.ShowWebView(feedbackFormUrl);
        }

        private bool ValidateComponents()
        {
            if (firebaseConfig == null)
            {
                Debug.LogError("Feedback Form Firebase Config is not assigned", this);
                return false;
            }

            if (feedbackFormIcon == null)
            {
                Debug.LogError("Feedback Form Icon is not assigned", this);
                return false;
            }

            return true;
        }
        #endregion
    }
}
