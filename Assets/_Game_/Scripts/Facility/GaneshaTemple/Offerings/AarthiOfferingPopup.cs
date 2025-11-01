using System;
using System.Collections.Generic;
using System.Linq;
using Nukebox.Games.Ads;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.IAP;
using Nukebox.Input;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Facility.GaneshaTemple.Offerings
{
    public class AarthiOfferingPopup : MonoBehaviour
    {
        #region Variables
        [SerializeField] private GameObject ladooVFX;
        [SerializeField] private GameObject tulsiVFX;
        [SerializeField] private GameObject sindoorVFX;
        [SerializeField] private GameObject modakVFX;
        [SerializeField] private AarthiOfferingConfigSO offeringConfigSO;

        [Header("UI Elements")]
        [SerializeField] private Button closeButton;

        [Header("Configuration")]
        [SerializeField] private List<OfferingUIElement> offeringElements;
        private bool isinitialized;
        private IOfferingService offeringService;
        private IOfferingVFXService vfxService;
        private IOfferingUIService uiService;
        private IPurchaseService purchaseService;
        private IAdService adService;
        private IAnalyticsService analyticsService;
        private IGameDataService gameDataService;
        private IUIInteractionService interactionService;

        private Dictionary<string, OfferingUIElement> offeringUIMap;
        #endregion

        #region Methods
        public void Initialize(
        IOfferingService offeringService,
        IOfferingVFXService vfxService,
        IOfferingUIService uiService,
        IPurchaseService purchaseService,
        IAdService adService,
        IAnalyticsService analyticsService,
        IGameDataService gameDataService,
        IUIInteractionService interactionService)
        {
            isinitialized = true;
            this.offeringService = offeringService;
            this.vfxService = vfxService;
            this.uiService = uiService;
            this.purchaseService = purchaseService;
            this.adService = adService;
            this.analyticsService = analyticsService;
            this.gameDataService = gameDataService;
            this.interactionService = interactionService;

            SetupUI();
        }

        private void OnEnable()
        {
            if (isinitialized)
                SetupUI();
        }

        private void SetupUI()
        {
            offeringUIMap = new Dictionary<string, OfferingUIElement>();

            foreach (var element in offeringElements)
            {
                offeringUIMap[element.offeringId] = element;
                SetupOfferingElement(element);
            }

            closeButton?.onClick.AddListener(ClosePopup);
        }

        private void SetupOfferingElement(OfferingUIElement element)
        {

            element.mainButton?.onClick.RemoveAllListeners();
            element.watchAdButton?.onClick.RemoveAllListeners();
            element.buyButton?.onClick.RemoveAllListeners();


            element.mainButton?.onClick.AddListener(() => OnOfferingClicked(element.offeringId));
            element.watchAdButton?.onClick.AddListener(() => OnWatchAdClicked(element.offeringId));
            element.buyButton?.onClick.AddListener(() => OnBuyClicked(element.offeringId));

            var offeringData = offeringConfigSO.OfferingConfigs.Find(config => config.offeringId == element.offeringId);
            if (offeringData != null && !string.IsNullOrEmpty(offeringData.skuId))
            {
                SetOfferingPrice(element, offeringData.skuId);
            }

            SetLockedStateText(element, offeringData.requiredDivinityLevel);
        }

        private void SetOfferingPrice(OfferingUIElement element, string skuId)
        {
            var iapManager = UnityIAPAdapterMono.Instance.IAPManager;
            string localizedPrice = iapManager.GetLocalizedPrice(skuId);

            // Find the price text component in the buy state
            var priceText = element.buyState?.GetComponentInChildren<Text>();
            if (priceText != null)
            {
                priceText.text = localizedPrice;
            }

            // Also try TMP_Text if using TextMeshPro
            var tmpPriceText = element.buyState?.GetComponentInChildren<TMP_Text>();
            if (tmpPriceText != null)
            {
                tmpPriceText.text = localizedPrice;
            }
        }

        private void SetLockedStateText(OfferingUIElement element, int requiredDivinityLevel)
        {
            // Find text components in locked state to show required divinity level
            var lockedTexts = element.lockedState?.GetComponentsInChildren<Text>();
            if (lockedTexts != null && lockedTexts.Length > 0)
            {
                lockedTexts[1].text = $"{requiredDivinityLevel}";
            }

            var lockedTmpTexts = element.lockedState?.GetComponentsInChildren<TMP_Text>();
            if (lockedTmpTexts != null && lockedTmpTexts.Length > 0)
            {
                lockedTmpTexts[1].text = $"{requiredDivinityLevel}";
            }
        }

        private void UpdateAdButtonAvailability(OfferingUIElement element, OfferingData config)
        {
            // Only check ad availability for offerings that support ad watching
            if (!config.isIAPOnly && element.watchAdButton != null)
            {
                bool isAdAvailable = adService.IsRewardedAdAvailable("aarati");

                // Enable/disable the button based on ad availability
                element.watchAdButton.interactable = isAdAvailable;

                // If you have a disabled state GameObject, handle it here
                if (element.watchAdDisabledState != null)
                {
                    element.watchAdDisabledState.SetActive(!isAdAvailable);
                }

                // If you want to show/hide the entire watch ad state based on availability
                if (element.watchAdState != null)
                {
                    element.watchAdState.SetActive(isAdAvailable);
                }
            }
        }

        public void ShowPopup()
        {
            gameObject.SetActive(true);
            RefreshAllOfferings();
        }

        private void RefreshAllOfferings()
        {
            int currentDivinityLevel = gameDataService.GetDivinityLevel();

            foreach (var config in offeringConfigSO.OfferingConfigs)
            {
                if (offeringUIMap.TryGetValue(config.offeringId, out var element))
                {
                    var state = DetermineOfferingState(config, currentDivinityLevel);
                    uiService.UpdateOfferingDisplay(element, state);

                    UpdateAdButtonAvailability(element, config);
                }
            }
        }

        private OfferingState DetermineOfferingState(OfferingData config, int currentDivinityLevel)
        {
            if (!offeringService.IsOfferingUnlocked(config.offeringId, currentDivinityLevel))
            {
                return OfferingState.Locked;
            }

            if (config.isIAPOnly)
                return OfferingState.UnlockedIAPOnly;  // Show only buy button
            else
                return OfferingState.UnlockedAdOnly;   // Show only ad button
        }

        private void OnOfferingClicked(string offeringId)
        {
            var config = offeringService.GetOfferingData(offeringId);
            if (config == null) return;

            int currentDivinityLevel = gameDataService.GetDivinityLevel();

            if (!offeringService.IsOfferingUnlocked(offeringId, currentDivinityLevel))
            {
                uiService.ShowMessage($"Reach Divinity Level {config.requiredDivinityLevel} to unlock this offering");
            }
        }

        private void OnWatchAdClicked(string offeringId)
        {
            var config = offeringService.GetOfferingData(offeringId);
            if (config == null) return;

            if (!adService.IsRewardedAdAvailable("aarati"))
            {
                uiService.ShowMessage("No ads available at the moment. Please try again later.");
                return;
            }

            interactionService.BlockInteractions(true);

            adService.ShowRewardedAd("aarati", (success) =>
            {
                interactionService.BlockInteractions(false);

                if (success)
                {
                    ClosePopup();
                    ProcessAdSuccess(offeringId);
                }
                else
                {
                    uiService.ShowMessage("Ad was not completed. Please try again.");
                    uiService.PlayErrorEffect();
                }
            });
        }

        private void OnBuyClicked(string offeringId)
        {
            var config = offeringService.GetOfferingData(offeringId);
            if (config == null || string.IsNullOrEmpty(config.skuId)) return;

            interactionService.BlockInteractions(true);

            purchaseService.PurchaseOffering(config.skuId, (success, message) =>
            {
                if (success)
                {
                    ProcessPurchaseSuccess(offeringId);
                }
                else
                {
                    interactionService.BlockInteractions(false);
                    ProcessPurchaseFailure(config.skuId, message);
                }
            });
        }

        private void ProcessAdSuccess(string offeringId)
        {
            ConsumeOffering(offeringId, "ad_watch");

            analyticsService.LogAdWatched("aarati", new Dictionary<string, object>
            {
                {"offering_id", offeringId}
            });
        }

        private void ProcessPurchaseSuccess(string offeringId)
        {
            gameDataService.IncrementPurchaseCount();

            ConsumeOffering(offeringId, "iap");

            analyticsService.LogOfferingConsumed(offeringId, "iap");

            ClosePopup();
        }

        private void ProcessPurchaseFailure(string skuId, string reason)
        {
            uiService.ShowMessage("Purchase failed. Please try again.");
            uiService.PlayErrorEffect();
            analyticsService.LogPurchaseFailed(skuId, reason);
        }

        private void ConsumeOffering(string offeringId)
        {
            string offeringName = offeringId switch
            {
                "0" => "laddoo",
                "1" => "tulsi",
                "2" => "sindoor",
                "3" => "modak",
                _ => "unknown"
            };

            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.Aarti, AnalyticsProviders.Firebase,
               new AnalyticsParameter(AnalyticsParameterNames.Mandir, offeringConfigSO.TempleName),
               new AnalyticsParameter(AnalyticsParameterNames.Offering, offeringName == "unknown" ? offeringId : offeringName));

            PlayOfferingVFXFromElements(offeringId);

            vfxService.PlayOfferingVFX(offeringId);

            uiService.PlaySuccessEffect();

            gameDataService.SaveData();

            offeringService.ConsumeOffering(offeringId);
        }

        private void PlayOfferingVFXFromElements(string offeringId)
        {
            // Find VFX GameObject from scene references
            var vfxElement = offeringElements?.FirstOrDefault(v => v.offeringId == offeringId);
            if (vfxElement?.vfxGameObject == null) return;

            // Get duration from config (fallback to 1.3f if not found)
            float duration = 1.3f;
            var vfxConfig = offeringConfigSO.VFXConfigs?.FirstOrDefault(v => v.offeringId == offeringId);
            if (vfxConfig != null)
            {
                duration = vfxConfig.vfxDuration;
            }

            GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(true);
            vfxElement.vfxGameObject.SetActive(true);

            StaticCoroutineScheduler.StaticCoroutineScheduler.Schedule(() =>
            {
                GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(false);
                vfxElement.vfxGameObject.SetActive(false);
            }, duration);
        }

        private void ConsumeOffering(string offeringId, string method)
        {
            ConsumeOffering(offeringId);

            // Method-specific analytics handled by caller
        }

        private void ClosePopup()
        {
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            // Cleanup
            closeButton?.onClick.RemoveAllListeners();

            foreach (var element in offeringElements)
            {
                element.mainButton?.onClick.RemoveAllListeners();
                element.watchAdButton?.onClick.RemoveAllListeners();
                element.buyButton?.onClick.RemoveAllListeners();
            }
        }
        #endregion
    }

    public class OfferingService : IOfferingService
    {
        private readonly Dictionary<string, OfferingData> offerings;

        public OfferingService()
        {
            offerings = new Dictionary<string, OfferingData>();
        }

        public bool IsOfferingUnlocked(string offeringId, int currentDivinityLevel)
        {
            if (!offerings.TryGetValue(offeringId, out var offering))
                return false;

            return currentDivinityLevel >= offering.requiredDivinityLevel;
        }

        public OfferingData GetOfferingData(string offeringId)
        {
            offerings.TryGetValue(offeringId, out var offering);
            return offering;
        }

        public void ConsumeOffering(string offeringId)
        {
            // Handle any offering-specific consumption logic
            Debug.Log($"[Offering] {offeringId} consumed");
        }

        public void UpdateConfig(List<OfferingData> offeringConfigs)
        {
            foreach (var offering in offeringConfigs)
            {
                offerings[offering.offeringId] = offering;
            }
        }
    }

    public class OfferingVFXService : IOfferingVFXService
    {
        public void PlayOfferingVFX(string offeringId)
        {
            switch (offeringId.ToLower())
            {
                case "laddoo":
                    PlayLaddooVFX();
                    break;
                case "tulsi":
                    PlayTulsiVFX();
                    break;
                case "sindoor":
                    PlaySindoorVFX();
                    break;
                case "modak":
                    PlayModakVFX();
                    break;
            }
        }

        private void PlayLaddooVFX() => Debug.Log("[VFX] Playing Laddoo offering VFX");
        private void PlayTulsiVFX() => Debug.Log("[VFX] Playing Tulsi offering VFX");
        private void PlaySindoorVFX() => Debug.Log("[VFX] Playing Sindoor offering VFX");
        private void PlayModakVFX() => Debug.Log("[VFX] Playing Modak offering VFX");
    }

    public class OfferingUIService : IOfferingUIService
    {
        public void UpdateOfferingDisplay(OfferingUIElement element, OfferingState state)
        {
            // Reset all states
            element.lockedState?.SetActive(false);
            element.watchAdState?.SetActive(false);
            element.buyState?.SetActive(false);

            switch (state)
            {
                case OfferingState.Locked:
                    element.lockedState?.SetActive(true);
                    break;
                case OfferingState.UnlockedAdOnly:
                    element.watchAdState?.SetActive(true);
                    break;
                case OfferingState.UnlockedIAPOnly:
                    element.buyState?.SetActive(true);
                    break;
            }
        }

        public void ShowMessage(string message)
        {
            Debug.Log($"[UI Message] {message}");
            // Implement your message system here
        }

        public void PlaySuccessEffect()
        {
            Debug.Log("[UI] Playing success effect");
            // Implement success feedback
        }

        public void PlayErrorEffect()
        {
            Debug.Log("[UI] Playing error effect");
            // Implement error feedback
        }
    }

    public class PurchaseService : IPurchaseService
    {
        public void PurchaseOffering(string skuId, Action<bool, string> onComplete)
        {
            UnityIAPAdapterMono.Instance.Purchase(skuId,
                (productId, status) => onComplete(true, productId),
                (productId, reason) => onComplete(false, reason));
        }
    }

    public class AdService : IAdService
    {
        public void ShowRewardedAd(string placement, Action<bool> onComplete)
        {
            AdsManager.Instance.ShowAd(AdsPlacement.Aarati, (success, result) => onComplete(success));
        }

        public bool IsRewardedAdAvailable(string placement)
        {
            // Check if rewarded ad is available for the given placement
            return AdsManager.Instance.IsAdReady(AdsPlacement.Aarati);
        }
    }

    public class AnalyticsService : IAnalyticsService
    {
        public void LogOfferingConsumed(string offeringId, string method, Dictionary<string, object> parameters = null)
        {
            var analyticsParams = new List<AnalyticsParameter>
        {
            new AnalyticsParameter("offering_id", offeringId),
            new AnalyticsParameter("method", method)
        };

            if (parameters != null)
            {
                foreach (var param in parameters)
                {
                    //  analyticsParams.Add(new AnalyticsParameter(param.Key, param.Value));
                }
            }

            //  AnalyticsManager.Instance.LogEvent("offering_consumed", AnalyticsProviders.Firebase, analyticsParams.ToArray());
        }

        public void LogAdWatched(string placement, Dictionary<string, object> parameters = null)
        {
            var analyticsParams = new List<AnalyticsParameter>
        {
            new AnalyticsParameter(AnalyticsParameterNames.Placement, placement)
        };

            if (parameters != null)
            {
                foreach (var param in parameters)
                {
                    //   analyticsParams.Add(new AnalyticsParameter(param.Key, param.Value));
                }
            }

            // AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.AdWatch, AnalyticsProviders.Firebase, analyticsParams.ToArray());
        }

        public void LogPurchaseFailed(string productId, string reason)
        {
            //AnalyticsManager.Instance.LogEvent("offering_purchase_failed", AnalyticsProviders.Firebase,
            //    new AnalyticsParameter("product_id", productId),
            //    new AnalyticsParameter("reason", reason));
        }
    }

    public class UIInteractionService : IUIInteractionService
    {
        public void BlockInteractions(bool block)
        {
            GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(block);
        }
    }

    public class GameDataService : IGameDataService
    {
        public int GetDivinityLevel()
        {
            var gameData = SaveSystemHelper.GameData.Data;
            return gameData.divinityLevel;
        }

        public int GetDivinityPoints()
        {
            var gameData = SaveSystemHelper.GameData.Data;
            return 1;
        }

        public void SpendDivinityPoints(int amount)
        {
            var gameData = SaveSystemHelper.GameData.Data;
            // gameData.divinityPoints -= amount;
        }

        public void IncrementPurchaseCount()
        {
            var gameData = SaveSystemHelper.GameData.Data;
            gameData.totalPurchaseDone++;
        }

        public void SaveData()
        {
            //  SaveSystemHelper.GameData.SaveData();
        }
    }
}
