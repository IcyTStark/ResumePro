using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Nukebox.Games.IAPSystem.Managers;
using Nukebox.Games.IAP;
using System;
using Nukebox.Input;
using UnityEditor;
using Nukebox.Games.GameSaveSystem.Data;

namespace Nukebox.Games.Dakshina
{
    public class DakshinaPopup : MonoBehaviour
    {
        [System.Serializable]
        private struct OfferingUI
        {
            public Button button;
            public Text priceText; // Reference to TxtRenovate
            public string skuId;
        }

        [Header("UI References")]
        [SerializeField] private OfferingUI[] offerings;
        [SerializeField] private Button btnNotNow;
        [SerializeField] private Button btnClose;
        [SerializeField] private IAPFeatureCatalogSO iAPFeatureCatalogSO;

        private IAPManager iapManager;

        private void Awake()
        {
            iapManager = UnityIAPAdapterMono.Instance.IAPManager;
            int i = 0;
            // Bind buttons
            foreach (var offering in offerings)
            {
                string skuId = GetSkuIdForIndex(i);
                offering.button.onClick.AddListener(() => OnOfferingClicked(skuId));
                i++;
            }

            btnNotNow.onClick.AddListener(ClosePopup);
            btnClose.onClick.AddListener(ClosePopup);
        }

        private void OnEnable()
        {
            int i = 0;
            // Refresh localized prices whenever popup is shown
            foreach (var offering in offerings)
            {
                string skuId = GetSkuIdForIndex(i);
                string price = iapManager.GetLocalizedPrice(skuId);
                if (offering.priceText != null)
                    offering.priceText.text = price;
                i++;
            }
        }

        private void OnOfferingClicked(string skuId)
        {
            string localizedPrice = iapManager.GetLocalizedPrice(skuId);
            Debug.Log($"Purchasing {skuId} for {localizedPrice}");

            UnityIAPAdapterMono.Instance.Purchase(skuId,
                (string skuId, bool status) => OnPurchaseSuccess(skuId),
                (string productId, string reason) => OnPurchaseFail(productId));
        }

        private string GetSkuIdForIndex(int index)
        {
            var iapData = Array.Find(iAPFeatureCatalogSO.features, x => x.featureName == "AaratiDakshina");
            return iapData.products[index].GetPlatformId();
        }

        private void OnPurchaseSuccess(string skuId)
        {
            Debug.Log($"Purchase Success: {skuId}");
            ClosePopup();
        }

        private void OnPurchaseFail(string skuId)
        {
            Debug.LogWarning($"Purchase Failed: {skuId}");
        }

        private void ClosePopup()
        {
            gameObject.SetActive(false);
        }
    }
}
