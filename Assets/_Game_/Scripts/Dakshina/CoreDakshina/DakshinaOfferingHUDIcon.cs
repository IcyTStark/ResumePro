using Nukebox.Games.Facility.GaneshaTemple.Offerings;
using UnityEngine;
using Utils.ServiceLocator;

namespace Nukebox.Games.Dakshina.CoreDakshina
{
    public class DakshinaOfferingHUDIcon : BaseOfferingHUDIcon<DakshinaOfferingConfigSO>
    {
        private DakshinaOfferingPopup dakshinaPopup;

        public void Initialize(IGameDataService gameDataService, DakshinaOfferingPopup popup)
        {
            this.dakshinaPopup = popup;
            base.Initialize(gameDataService);
        }

        public override void RefreshIconVisibility()
        {
            if (config == null)
            {
                Debug.LogWarning("[DakshinaOfferingHUDIcon] Config SO is missing!");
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

        protected override void OnIconClicked()
        {
            var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            feedbackManager?.PlayUIButtonSound();

            dakshinaPopup?.ShowPopup();
        }
    }
}
