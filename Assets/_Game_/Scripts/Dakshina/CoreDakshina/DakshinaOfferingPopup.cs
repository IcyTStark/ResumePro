using Nukebox.Games.Analytics.Core;
using System.Collections.Generic;
using Nukebox.Games.Dakshina.Nukebox.Games.Facility.Core.OfferingSystem;
using Nukebox.Games.Facility.GaneshaTemple.Offerings;
using UnityEngine;
using UnityEngine.UI;

namespace Nukebox.Games.Dakshina.CoreDakshina
{
    public class DakshinaOfferingPopup : BaseOfferingPopup<DakshinaData, DakshinaOfferingConfigSO>
    {
        [Header("Dakshina Specific UI")]
        [SerializeField] private List<DakshinaUIElement> dakshinaElements;

        protected override string PopupTitle => "Dakshina";
        protected override string PopupDescription => "Make a donation to Lord Ganesha";
        protected override string AdPlacementName => "dakshina";
        protected override string AnalyticsEventName => AnalyticsEventNames.Dakshina;

        protected override List<BaseOfferingUIElement> GetOfferingElements()
        {
            return new List<BaseOfferingUIElement>(dakshinaElements);
        }

        public void Initialize(
            IBaseOfferingService<DakshinaData> offeringService,
            IBaseVFXService vfxService,
            IBaseUIService<BaseOfferingUIElement> uiService,
            IPurchaseService purchaseService,
            IAdService adService,
            IAnalyticsService analyticsService,
            IGameDataService gameDataService,
            IUIInteractionService interactionService,
            DakshinaAnimationPopup animationPopup)
        {
            isInitialized = true;
            this.offeringService = offeringService;
            this.vfxService = vfxService;
            this.uiService = uiService;
            this.purchaseService = purchaseService;
            this.adService = adService;
            this.analyticsService = analyticsService;
            this.gameDataService = gameDataService;
            this.interactionService = interactionService;
            this.animationPopup = animationPopup;

            SetupUI();
        }

        protected override void SetOfferingText(BaseOfferingUIElement element, DakshinaData data)
        {
            base.SetOfferingText(element, data);

            // Add currency symbol if enabled
            if (offeringConfigSO.ShowCurrencySymbol && data.donationAmount > 0)
            {
                var textComponent = element.offeringButton?.GetComponentInChildren<Text>();
                if (textComponent != null)
                    textComponent.text = $"{data.currencySymbol}{data.donationAmount}";
            }
        }
    }
}
