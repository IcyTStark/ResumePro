using System.Collections.Generic;
using UnityEngine;
using Utils.ServiceLocator;

namespace Nukebox.Games.Facility.GaneshaTemple.Offerings
{
    public class AarthiIAPSystemInitializer :  MonoBehaviour
    {
        #region Variables
        [Header("UI Components")]
        [SerializeField] private AarthiOfferingPopup iapPopup;
        [SerializeField] private AarthiOfferingHUDIcon hudIcon;

        [Header("Configuration")]
        [SerializeField] private AarthiOfferingConfigSO offeringConfigSO;

        private IOfferingService offeringService;
        private IOfferingVFXService vfxService;
        private IOfferingUIService uiService;
        private IPurchaseService purchaseService;
        private IAdService adService;
        private IAnalyticsService analyticsService;
        private IGameDataService gameDataService;
        private IUIInteractionService interactionService;
        #endregion

        #region Methods
        private void Awake()
        {
            InitializeServices();
        }

        private void OnEnable()
        {
            InitializeComponents();
        }

        private void InitializeServices()
        {
            // Create service instances
            offeringService ??= new OfferingService();
            vfxService ??= new OfferingVFXService();
            uiService ??= new OfferingUIService();
            purchaseService ??= new PurchaseService();
            adService ??= new AdService();
            analyticsService ??= new AnalyticsService();
            gameDataService ??= new GameDataService();
            interactionService ??= new UIInteractionService();

            offeringService.UpdateConfig(offeringConfigSO.OfferingConfigs);

            // Register services with ServiceLocator if needed
            ServiceLocator.RegisterService(offeringService);
            ServiceLocator.RegisterService(vfxService);
            ServiceLocator.RegisterService(uiService);
            ServiceLocator.RegisterService(purchaseService);
            ServiceLocator.RegisterService(adService);
            ServiceLocator.RegisterService(analyticsService);
            ServiceLocator.RegisterService(gameDataService);
            ServiceLocator.RegisterService(interactionService);


        }

        private void InitializeComponents()
        {
            // Initialize popup
            if (iapPopup != null)
            {
                iapPopup.Initialize(
                    offeringService,
                    vfxService,
                    uiService,
                    purchaseService,
                    adService,
                    analyticsService,
                    gameDataService,
                    interactionService
                );
            }

            // Initialize HUD icon
            if (hudIcon != null)
            {
                hudIcon.Initialize(gameDataService, iapPopup);
            }
        }
        #endregion
    }
}
