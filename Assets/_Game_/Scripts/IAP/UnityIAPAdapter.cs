using System;
using Newtonsoft.Json.Linq;
using System.Net;
using Nukebox.Games.IAPSystem.Interfaces;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
using static UnityEngine.Rendering.GPUSort;
using Singular;
using Nukebox.Games.Analytics.Core;
using static UnityEngine.UISystemProfilerApi;
using Nukebox.Games.GameSaveSystem.Data;

namespace Nukebox.Games.IAP
{
    public class UnityIAPAdapter : IBillingAdapter, IDetailedStoreListener
    {
        #region Variables
        public static bool hasReceipt = false;

        private Action<bool> _initCallback;
        private Action<bool, string> _purchaseCallback;

        private IStoreController _storeController;
        private IExtensionProvider _extensionProvider;
        private string defaultPrice = "$100";
        private IAPFeatureCatalogSO _featureCatalog;
        #endregion

        #region Contructor
        public UnityIAPAdapter(IAPFeatureCatalogSO catalog)
        {
            _featureCatalog = catalog;
        }
        #endregion

        #region Methods
        public string GetLocalizedPrice(string productId)
        {
            if (_storeController == null) return "$0.00";

            var product = _storeController.products.WithID(productId);
            return product?.metadata.localizedPriceString ?? "$0.00";
        }

        public void Initialize(Action<bool> callback)
        {
            _initCallback = callback;

            var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());

            foreach (var feature in _featureCatalog.features)
            {
                foreach (var product in feature.products)
                {
                    var id = product.GetPlatformId();
                    if (string.IsNullOrEmpty(id)) continue;

                    builder.AddProduct(id, product.productType);
                    Debug.Log($"[IAP] Added {feature.featureName} product: {id}");
                }
            }

            UnityPurchasing.Initialize(this, builder);
        }

        public void Purchase(string productId, Action<bool, string> callback)
        {
            _purchaseCallback = callback;

            if (_storeController == null)
            {
                _purchaseCallback?.Invoke(false, "IAP not initialized.");
                return;
            }

            var product = _storeController.products.WithID(productId);
            if (product == null || !product.availableToPurchase)
            {
                _purchaseCallback?.Invoke(false, "Product not available.");
                return;
            }

            _storeController.InitiatePurchase(productId);
        }

        public void RestorePurchases(Action<bool> callback)
        {
            callback?.Invoke(false);
            return;
            //if (_storeController == null || _extensionProvider == null)
            //{
            //    Debug.LogWarning("Cannot restore purchases: IAP not initialized");
            //    callback?.Invoke(false);
            //    return;
            //}

            //try
            //{
            //    // Check for existing receipts first
            //    bool foundAnyReceipt = false;
            //    foreach (var productId in _productIds)
            //    {
            //        var product = _storeController.products.WithID(productId);
            //        if (product != null && product.hasReceipt)
            //        {
            //            Debug.Log($"[IAP] Found existing receipt for {productId}");
            //            foundAnyReceipt = true;

            //            // Update local state
            //            if (productId == "no_ads_1")
            //            {
            //                hasReceipt = true;
            //                // Update game data
            //                var gameData = SaveSystemHelper.GameData.Data;
            //                if (gameData.totalPurchaseDone == 0)
            //                {
            //                    gameData.totalPurchaseDone = 1;
            //                    SaveSystemHelper.SaveAllData();
            //                }
            //            }
            //        }
            //    }

            //    if (foundAnyReceipt)
            //    {
            //        Debug.Log("[IAP] Restore completed - found existing receipts");
            //        callback?.Invoke(true);
            //        return;
            //    }

            //    // If no existing receipts found, try platform-specific restore
            //    if (Application.platform == RuntimePlatform.Android)
            //    {
            //        var googlePlayExtensions = _extensionProvider.GetExtension<IGooglePlayStoreExtensions>();
            //        if (googlePlayExtensions != null)
            //        {
            //            googlePlayExtensions.RestoreTransactions((success, errorMessage) =>
            //            {
            //                Debug.Log($"[Android] Restore purchases completed. Success: {success}, Message: {errorMessage}");
            //                if (success)
            //                {
            //                    // Re-check receipts after restore
            //                    CheckAndUpdateReceiptStatus();
            //                }
            //                callback?.Invoke(success);
            //            });
            //        }
            //        else
            //        {
            //            Debug.LogWarning("Google Play Store extensions not available");
            //            callback?.Invoke(false);
            //        }
            //    }
            //    else if (Application.platform == RuntimePlatform.IPhonePlayer)
            //    {
            //        var appleExtensions = _extensionProvider.GetExtension<IAppleExtensions>();
            //        if (appleExtensions != null)
            //        {
            //            appleExtensions.RestoreTransactions((success, errorMessage) =>
            //            {
            //                Debug.Log($"[iOS] Restore purchases completed. Success: {success}, Message: {errorMessage}");
            //                if (success)
            //                {
            //                    // Re-check receipts after restore
            //                    CheckAndUpdateReceiptStatus();
            //                }
            //                callback?.Invoke(success);
            //            });
            //        }
            //        else
            //        {
            //            Debug.LogWarning("Apple App Store extensions not available");
            //            callback?.Invoke(false);
            //        }
            //    }
            //    else
            //    {
            //        // Editor or other platforms - just return current receipt status
            //        Debug.Log("Restore purchases: Checking current receipt status");
            //        callback?.Invoke(foundAnyReceipt);
            //    }
            //}
            //catch (Exception ex)
            //{
            //    Debug.LogError($"Error during restore purchases: {ex.Message}");
            //    callback?.Invoke(false);
            //}
        }

        private void CheckAndUpdateReceiptStatus()
        {
            return;
            //var product = _storeController?.products.WithID("no_ads_1");
            //if (product != null && product.hasReceipt)
            //{
            //    hasReceipt = true;
            //    Debug.Log($"[IAP] Receipt status updated: hasReceipt = true");

            //    // Update game data if needed
            //    var gameData = SaveSystemHelper.GameData.Data;
            //    if (gameData.totalPurchaseDone == 0)
            //    {
            //        gameData.totalPurchaseDone = 1;
            //        SaveSystemHelper.SaveAllData();
            //        Debug.Log("[IAP] Updated totalPurchaseDone after restore");
            //    }
            //}
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription)
        {
            _purchaseCallback?.Invoke(false, failureDescription.message);
        }

        public void OnInitializeFailed(InitializationFailureReason error)
        {
            Debug.Log($"Initialization Failuer Error:" + error);
            _initCallback?.Invoke(false);
        }

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            Debug.Log($"Initialization Failuer Error: " + error + " \n Error Message: " + message);
            _initCallback?.Invoke(false);
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs purchaseEvent)
        {
            Debug.Log($"Purchase successful: {purchaseEvent.purchasedProduct.definition.id}");

            _purchaseCallback?.Invoke(true, purchaseEvent.purchasedProduct.definition.id);

            float localPrice = (float)purchaseEvent.purchasedProduct.metadata.localizedPrice;
            float exchangeRate = FetchExchangeRate(purchaseEvent.purchasedProduct.metadata.isoCurrencyCode);

            float usdPrice = localPrice * exchangeRate;

            if (usdPrice <= 0)
            {
                string sanitizedPrice = defaultPrice.Replace("$", "");

                if (float.TryParse(sanitizedPrice, out float parsedPrice))
                {
                    usdPrice = parsedPrice;
                }
            }


            var analytics = SaveSystemHelper.Analytics.Data;
            if (analytics != null)
            {
                analytics.playerLTV += usdPrice;
            }

            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.n_iap, AnalyticsProviders.Firebase,
                new AnalyticsParameter(AnalyticsParameterNames.sku_id, purchaseEvent.purchasedProduct.definition.id),
                new AnalyticsParameter(AnalyticsParameterNames.revenue, usdPrice),
                new AnalyticsParameter(AnalyticsParameterNames.local_currency_value, localPrice));

            TriggerAnalyticsOnPurchaseSuccessful(purchaseEvent.purchasedProduct);

            return PurchaseProcessingResult.Complete;
        }

        private void TriggerAnalyticsOnPurchaseSuccessful(Product product)
        {
            Debug.Log($"[Singular] Triggering IAP Revenue event for : {product.definition.id}");
            SingularSDK.InAppPurchase(product, null);
        }

        public float FetchExchangeRate(string fromCurrency, string toCurrency = "USD")
        {
            if (fromCurrency == toCurrency)
                return 1.0f;

            string url = $"https://api.frankfurter.app/latest?from={fromCurrency}&to={toCurrency}";
            float exchangeRate = default;

            try
            {
                using (var wc = new WebClient())
                {
                    string response = wc.DownloadString(url);
                    JObject json = JObject.Parse(response);

                    var rateToken = json["rates"]?[toCurrency];
                    if (rateToken != null && float.TryParse(rateToken.ToString(), out exchangeRate))
                    {
                        return exchangeRate;
                    }
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"Exchange rate fetch failed: {ex.Message}");
            }

            return exchangeRate;
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
        {
            _purchaseCallback?.Invoke(false, failureReason.ToString());
        }

        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            _storeController = controller;
            _extensionProvider = extensions;

            //try
            //{
            //    CheckAndUpdateReceiptStatus();
            //}
            //catch (Exception ex)
            //{
            //    Debug.LogError($"[IAP] Error while checking product receipt: {ex.Message}");
            //}

            _initCallback?.Invoke(true);
        }
        #endregion
    }
}
