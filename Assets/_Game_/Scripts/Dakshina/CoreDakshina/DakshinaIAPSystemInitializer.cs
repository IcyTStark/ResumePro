using System.Collections.Generic;
using Nukebox.Games.Facility.GaneshaTemple.Offerings;
using UnityEngine;
using Utils.ServiceLocator;

namespace Nukebox.Games.Dakshina.CoreDakshina
{
    public interface IDakshinaOfferingService : IBaseOfferingService<DakshinaData> { }
    public interface IDakshinaVFXService : IBaseVFXService { }
    public interface IDakshinaUIService : IBaseUIService<BaseOfferingUIElement> { }

    public class DakshinaIAPSystemInitializer : BaseOfferingSystemInitializer<DakshinaData, DakshinaOfferingConfigSO, DakshinaOfferingPopup, DakshinaOfferingHUDIcon, DakshinaAnimationPopup>
    {
        private IDakshinaOfferingService dakshinaOfferingService;
        private IDakshinaVFXService dakshinaVFXService;
        private IDakshinaUIService dakshinaUIService;
        private IPurchaseService purchaseService;
        private IAdService adService;
        private IAnalyticsService analyticsService;
        private IGameDataService gameDataService;
        private IUIInteractionService interactionService;

        protected override void InitializeServices()
        {
            dakshinaOfferingService = new DakshinaOfferingService(offeringConfigSO.OfferingConfigs);
            dakshinaVFXService = new DakshinaVFXService();
            dakshinaUIService = new DakshinaUIService();
            purchaseService = new PurchaseService();
            adService = new AdService();
            analyticsService = new AnalyticsService();
            gameDataService = new GameDataService();
            interactionService = new UIInteractionService();

            // Register services
            ServiceLocator.RegisterService(dakshinaOfferingService);
            ServiceLocator.RegisterService(dakshinaVFXService);
            ServiceLocator.RegisterService(dakshinaUIService);
            ServiceLocator.RegisterService(purchaseService);
            ServiceLocator.RegisterService(adService);
            ServiceLocator.RegisterService(analyticsService);
            ServiceLocator.RegisterService(gameDataService);
            ServiceLocator.RegisterService(interactionService);
        }

        protected override void InitializeComponents()
        {
            if (offeringPopup != null)
            {
                offeringPopup.Initialize(
                    dakshinaOfferingService,
                    dakshinaVFXService,
                    dakshinaUIService,
                    purchaseService,
                    adService,
                    analyticsService,
                    gameDataService,
                    interactionService,
                    animationPopup
                );
            }

            if (hudIcon != null)
            {
                hudIcon.Initialize(gameDataService, offeringPopup);
            }

            if (animationPopup != null)
            {
                animationPopup.Initialize(dakshinaVFXService);
            }
        }
    }

    public class DakshinaOfferingService : IDakshinaOfferingService
    {
        private readonly Dictionary<string, DakshinaData> offerings;

        public DakshinaOfferingService(List<DakshinaData> configs)
        {
            offerings = new Dictionary<string, DakshinaData>();
            foreach (var offering in configs)
                offerings[offering.offeringId] = offering;
        }

        public bool IsOfferingUnlocked(string offeringId, int currentDivinityLevel)
        {
            if (!offerings.TryGetValue(offeringId, out var offering))
                return false;
            return currentDivinityLevel >= offering.requiredDivinityLevel;
        }

        public DakshinaData GetOfferingData(string offeringId)
        {
            offerings.TryGetValue(offeringId, out var offering);
            return offering;
        }

        public void ConsumeOffering(string offeringId)
        {
            Debug.Log($"[Dakshina] {offeringId} consumed - Hand animation will play");
        }
    }

    public class DakshinaVFXService : IDakshinaVFXService
    {
        public void PlayOfferingVFX(string offeringId)
        {
            Debug.Log($"[DakshinaVFX] Playing additional VFX for dakshina: {offeringId}");
        }

        public void PlayAnimationVFX()
        {
            Debug.Log("[DakshinaVFX] Hand animation VFX started");
        }

        public void StopAllVFX()
        {
            Debug.Log("[DakshinaVFX] Stopping all VFX");
        }
    }

    public class DakshinaUIService : IDakshinaUIService
    {
        public void UpdateOfferingDisplay(BaseOfferingUIElement element, BaseOfferingState state)
        {
            if (element == null) return;

            element.overlay?.SetActive(false);
            element.shineEffect?.SetActive(false);

            switch (state)
            {
                case BaseOfferingState.Locked:
                    element.overlay?.SetActive(true);
                    element.offeringButton.interactable = false;
                    break;
                case BaseOfferingState.UnlockedAdOnly:
                case BaseOfferingState.UnlockedIAPOnly:
                    element.offeringButton.interactable = true;
                    break;
                case BaseOfferingState.Processing:
                    element.offeringButton.interactable = false;
                    break;
            }
        }

        public void ShowMessage(string message)
        {
            Debug.Log($"[Dakshina UI] {message}");
        }

        public void PlaySuccessEffect()
        {
            Debug.Log("[Dakshina UI] Playing success effect - dakshina complete!");
        }

        public void PlayErrorEffect()
        {
            Debug.Log("[Dakshina UI] Playing error effect");
        }
    }
}
