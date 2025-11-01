using System.Collections.Generic;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Facility.GaneshaTemple.Offerings;
using Nukebox.Games.IAP;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nukebox.Games.Dakshina
{
    namespace Nukebox.Games.Facility.Core.OfferingSystem
    {
        public abstract class BaseOfferingPopup<TData, TConfig> : MonoBehaviour
            where TData : BaseOfferingData
            where TConfig : BaseOfferingConfigSO<TData>
        {
            #region Variables
            [Header("Common UI References")]
            [SerializeField] protected Button closeButton;
            [SerializeField] protected TMP_Text titleText;
            [SerializeField] protected TMP_Text descriptionText;
            [SerializeField] protected Button notNowButton;

            [Header("Configuration")]
            [SerializeField] protected TConfig offeringConfigSO;

            protected bool isInitialized;
            protected Dictionary<string, BaseOfferingUIElement> offeringUIMap;

            // Services - to be injected by derived classes
            protected IBaseOfferingService<TData> offeringService;
            protected IBaseVFXService vfxService;
            protected IBaseUIService<BaseOfferingUIElement> uiService;
            protected IPurchaseService purchaseService;
            protected IAdService adService;
            protected IAnalyticsService analyticsService;
            protected IGameDataService gameDataService;
            protected IUIInteractionService interactionService;
            protected BaseAnimationPopup animationPopup;
            #endregion

            #region Abstract Properties
            protected abstract string PopupTitle { get; }
            protected abstract string PopupDescription { get; }
            protected abstract string AdPlacementName { get; }
            protected abstract string AnalyticsEventName { get; }
            protected abstract List<BaseOfferingUIElement> GetOfferingElements();
            #endregion

            #region Initialization
            protected virtual void OnEnable()
            {
                if (isInitialized)
                    SetupUI();
            }

            protected virtual void SetupUI()
            {
                offeringUIMap = new Dictionary<string, BaseOfferingUIElement>();

                // Setup UI text
                if (titleText != null)
                    titleText.text = PopupTitle;

                if (descriptionText != null)
                    descriptionText.text = PopupDescription;

                // Setup offering elements
                var elements = GetOfferingElements();
                foreach (var element in elements)
                {
                    offeringUIMap[element.offeringId] = element;
                    SetupOfferingElement(element);
                }

                // Setup common buttons
                closeButton?.onClick.AddListener(ClosePopup);
                notNowButton?.onClick.AddListener(ClosePopup);
            }

            protected virtual void SetupOfferingElement(BaseOfferingUIElement element)
            {
                var offeringData = offeringConfigSO.OfferingConfigs.Find(config => config.offeringId == element.offeringId);
                if (offeringData != null)
                {
                    element.offeringButton?.onClick.AddListener(() => OnOfferingClicked(element.offeringId));

                    if (!string.IsNullOrEmpty(offeringData.skuId))
                    {
                        SetOfferingPrice(element, offeringData.skuId);
                    }

                    SetOfferingText(element, offeringData);
                }
            }

            protected virtual void SetOfferingPrice(BaseOfferingUIElement element, string skuId)
            {
                var iapManager = UnityIAPAdapterMono.Instance.IAPManager;
                string localizedPrice = iapManager.GetLocalizedPrice(skuId);

                var priceText = element.offeringButton?.GetComponentInChildren<Text>();
                if (priceText != null)
                    priceText.text = localizedPrice;

                var tmpPriceText = element.offeringButton?.GetComponentInChildren<TMP_Text>();
                if (tmpPriceText != null)
                    tmpPriceText.text = localizedPrice;
            }

            protected virtual void SetOfferingText(BaseOfferingUIElement element, TData data)
            {
                var textComponent = element.offeringButton?.GetComponentInChildren<Text>();
                if (textComponent != null && !string.IsNullOrEmpty(data.displayText))
                    textComponent.text = data.displayText;

                var tmpTextComponent = element.offeringButton?.GetComponentInChildren<TMP_Text>();
                if (tmpTextComponent != null && !string.IsNullOrEmpty(data.displayText))
                    tmpTextComponent.text = data.displayText;
            }
            #endregion

            #region Public Methods
            public virtual void ShowPopup()
            {
                gameObject.SetActive(true);
                RefreshAllOfferings();
            }

            protected virtual void RefreshAllOfferings()
            {
                int currentDivinityLevel = gameDataService.GetDivinityLevel();

                foreach (var config in offeringConfigSO.OfferingConfigs)
                {
                    if (offeringUIMap.TryGetValue(config.offeringId, out var element))
                    {
                        bool isUnlocked = currentDivinityLevel >= config.requiredDivinityLevel;

                        element.offeringButton.interactable = isUnlocked;
                        element.overlay?.SetActive(!isUnlocked);
                        element.shineEffect?.SetActive(isUnlocked && config.hasSpecialEffect);
                    }
                }
            }
            #endregion

            #region Offering Interaction
            protected virtual void OnOfferingClicked(string offeringId)
            {
                var config = offeringService.GetOfferingData(offeringId);
                if (config == null) return;

                int currentDivinityLevel = gameDataService.GetDivinityLevel();

                if (!offeringService.IsOfferingUnlocked(offeringId, currentDivinityLevel))
                {
                    uiService.ShowMessage($"Reach Divinity Level {config.requiredDivinityLevel} to unlock this offering");
                    return;
                }

                if (config.isIAPOnly)
                {
                    PurchaseOffering(offeringId);
                }
                else
                {
                    ShowAdForOffering(offeringId);
                }
            }

            protected virtual void PurchaseOffering(string offeringId)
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

            protected virtual void ShowAdForOffering(string offeringId)
            {
                if (!adService.IsRewardedAdAvailable(AdPlacementName))
                {
                    uiService.ShowMessage("No ads available at the moment. Please try again later.");
                    return;
                }

                interactionService.BlockInteractions(true);

                adService.ShowRewardedAd(AdPlacementName, (success) =>
                {
                    interactionService.BlockInteractions(false);

                    if (success)
                    {
                        ProcessAdSuccess(offeringId);
                    }
                    else
                    {
                        uiService.ShowMessage("Ad was not completed. Please try again.");
                        uiService.PlayErrorEffect();
                    }
                });
            }
            #endregion

            #region Success/Failure Processing
            protected virtual void ProcessPurchaseSuccess(string offeringId)
            {
                gameDataService.IncrementPurchaseCount();
                ConsumeOffering(offeringId, "iap");
                analyticsService.LogOfferingConsumed(offeringId, "iap");
            }

            protected virtual void ProcessAdSuccess(string offeringId)
            {
                ConsumeOffering(offeringId, "ad_watch");
                analyticsService.LogAdWatched(AdPlacementName, new Dictionary<string, object>
            {
                {"offering_id", offeringId}
            });
            }

            protected virtual void ProcessPurchaseFailure(string skuId, string reason)
            {
                uiService.ShowMessage("Purchase failed. Please try again.");
                uiService.PlayErrorEffect();
                analyticsService.LogPurchaseFailed(skuId, reason);
            }

            protected virtual void ConsumeOffering(string offeringId, string method)
            {
                // Log analytics
               // LogOfferingConsumption(offeringId, method);

                // Close main popup first
                ClosePopup();

                // ALWAYS show animation regardless of method (IAP or Ad)
                animationPopup?.ShowAnimation(offeringId, () =>
                {
                    // Animation complete callback
                    OnAnimationComplete(offeringId);

                    // Unblock interactions after everything is complete
                    interactionService.BlockInteractions(false);
                });

                // Mark offering as consumed
                offeringService.ConsumeOffering(offeringId);
            }

            protected virtual void LogOfferingConsumption(string offeringId, string method)
            {
                AnalyticsManager.Instance.LogEvent(AnalyticsEventName, AnalyticsProviders.Firebase,
                   new AnalyticsParameter(AnalyticsParameterNames.Mandir, "Ganesh"),
                   new AnalyticsParameter(AnalyticsParameterNames.Offering, offeringId),
                   new AnalyticsParameter("method", method));
            }

            protected virtual void OnAnimationComplete(string offeringId)
            {
                var config = offeringService.GetOfferingData(offeringId);
                if (config != null && config.rewardAmount > 0)
                {
                    gameDataService.SaveData();
                }

                vfxService.PlayOfferingVFX(offeringId);
                uiService.PlaySuccessEffect();
            }
            #endregion

            #region Cleanup
            protected virtual void ClosePopup()
            {
                gameObject.SetActive(false);
            }

            protected virtual void OnDestroy()
            {
                closeButton?.onClick.RemoveAllListeners();
                notNowButton?.onClick.RemoveAllListeners();

                if (offeringUIMap != null)
                {
                    foreach (var element in offeringUIMap.Values)
                    {
                        element.offeringButton?.onClick.RemoveAllListeners();
                    }
                }
            }
            #endregion
        }
    }
}
