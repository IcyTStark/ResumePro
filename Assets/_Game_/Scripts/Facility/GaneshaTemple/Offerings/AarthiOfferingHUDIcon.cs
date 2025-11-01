using Nukebox.Games.Analytics.Core;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;

namespace Nukebox.Games.Facility.GaneshaTemple.Offerings
{
    public class AarthiOfferingHUDIcon : MonoBehaviour
    {
        #region Variables
        [Header("UI References")]
        [SerializeField] private Button iconButton;

        [Header("Configuration")]
        [SerializeField] private AarthiOfferingConfigSO config; // New SO reference

        // Dependencies
        private IGameDataService gameDataService;
        private AarthiOfferingPopup iapPopup;
        #endregion

        #region Methods
        public void Initialize(IGameDataService gameDataService, AarthiOfferingPopup iapPopup)
        {
            this.gameDataService = gameDataService;
            this.iapPopup = iapPopup;

            SetupIcon();
        }

        private void SetupIcon()
        {
            iconButton?.onClick.AddListener(OnIconClicked);
            RefreshIconVisibility();
        }

        public void RefreshIconVisibility()
        {
            if (config == null)
            {
                Debug.LogWarning("[AarthiOfferingHUDIcon] Config SO is missing!");
                gameObject.SetActive(false);
                return;
            }

            if (config.KillSwitch)
            {
                gameObject.SetActive(false);
                return;
            }

            int currentDivinityLevel = gameDataService.GetDivinityLevel();
            bool shouldShow = currentDivinityLevel >= config.UnlockDivinityLevel;

            gameObject.SetActive(shouldShow);
        }

        private void OnIconClicked()
        {
            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.UiButtonClick, AnalyticsProviders.Firebase, new AnalyticsParameter("pop_up", config.TempleName));

            var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            feedbackManager?.PlayUIButtonSound();

            iapPopup?.ShowPopup();
        }

        private void OnDestroy()
        {
            iconButton?.onClick.RemoveAllListeners();
        }
        #endregion
    }
}
