using System;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.IAPSystem.Managers;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Mission.Manager;
using Nukebox.Games.UI;
using Nukebox.Input;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.IAP
{
    public class IAPView : MonoBehaviour, IAndroidBackButtonReceiver
    {
        #region Variables
#if UNITY_IOS
        [SerializeField] private string skuId = "No_ads_1";
#else
        [SerializeField] private string skuId = "no_ads_1";
#endif
        [SerializeField] private Button purchaseButton, closeButton;
        [SerializeField] private TextMeshProUGUI priceText;
        private ISignalManager signalManager;
        private IAPManager _iapManager;

        public const string PopupName = "no-ads";

        private bool isFromInterstitalScreen = false;

#endregion

        #region Methods
        private void Awake()
        {
            BackButtonDispatcher.Instance.AddReceiver(this);

            signalManager = ServiceLocator.GetService<ISignalManager>();
            _iapManager = UnityIAPAdapterMono.Instance.IAPManager;
            purchaseButton.onClick.AddListener(Purchase);
            closeButton.onClick.AddListener(ClosePopup);
            signalManager.AddListener<ClosePopupIfOpen>(CloseIfStartingFtue);
            UpdateText();
        }

        public void ShowPopUp(bool isFromInterstitalScreen = false)
        {
            this.isFromInterstitalScreen = isFromInterstitalScreen;

            gameObject.SetActive(true);
        }

        private void OnEnable()
        {
            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.UIPopup, AnalyticsProviders.Firebase,
                    new AnalyticsParameter(AnalyticsParameterNames.Popup, PopupName));
            signalManager.SendSignal<HideHandTap>(null);
        }

        private void OnDisable()
        {
            if (BackButtonDispatcher.Instance != null)
            {
                BackButtonDispatcher.Instance.RemoveReceiver(this);
            }
        }

        private void OnDestroy()
        {
            signalManager.RemoveListener<ClosePopupIfOpen>(CloseIfStartingFtue);
            purchaseButton.onClick.RemoveListener(Purchase);
            closeButton.onClick.RemoveListener(ClosePopup);
        }

        private void ClosePopup()
        {
            signalManager?.SendSignal(new ShowIAPHUDIconSignal { });
            var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            feedbackManager.PlayUIButtonSound(true);

            if(this.isFromInterstitalScreen)
            {
                signalManager?.SendSignal(new OnNoAdsPopUpClosedSignal { isNoAdsPurchased = false });
            }

            gameObject.SetActive(false);
        }

        private void CloseIfStartingFtue(ClosePopupIfOpen open)
        {
            if (!gameObject.activeSelf)
                return;
            ClosePopup();
        }

        private void Purchase()
        {
            var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(true);
            feedbackManager.PlayUIButtonSound();
            UnityIAPAdapterMono.Instance.Purchase(skuId, OnPurchaseSuccess, OnPurchaseFail);
        }

        private void OnPurchaseFail(string productId, string reason)
        {
            Debug.Log("[IAP] Failuer Reason:" + reason);
            GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(false);
            signalManager?.SendSignal(new OnPurchaseUnsuccessful { productId = productId });
        }

        private void OnPurchaseSuccess(string productId, bool status)
        {
            Debug.Log("[IAP] Purchase Success:" + productId);
            GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(false);

            if (this.isFromInterstitalScreen)
            {
                signalManager?.SendSignal(new OnNoAdsPopUpClosedSignal { isNoAdsPurchased = true });
                //Send a Signal back to Interstitial PopUp
            }

            gameObject.SetActive(false);
            signalManager?.SendSignal(new OnPurchaseSuccessful { productId = productId });

            GameData gameData = SaveSystemHelper.GameData.Data;
            gameData.totalPurchaseDone++;

            AdsManager.Instance.HideBanner();

            SaveData();
        }

        private void SaveData()
        {
            SaveSystemHelper.SaveAllData();
        }

        private void UpdateText()
        {
            bool hasReceipt = UnityIAPAdapter.hasReceipt;
            priceText.text = hasReceipt ? LocalizationManager.Instance.Service.Get("Restore_Purchase", priceText) : _iapManager.GetLocalizedPrice(skuId);
        }

        public void OnBackKeyPressed()
        {
            ClosePopup();
        }
#endregion
    }

    public class OnPurchaseSuccessful { public string productId; }
    public class OnPurchaseUnsuccessful { public string productId; }

    public class ShowIAPHUDIconSignal { }

    public class ClosePopupIfOpen { }
}
