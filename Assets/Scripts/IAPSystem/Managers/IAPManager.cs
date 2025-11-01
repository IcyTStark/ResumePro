using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.IAP;
using Nukebox.Games.IAPSystem.Interfaces;
using System;
using System.Threading.Tasks;
using Unity.Services.Core;

namespace Nukebox.Games.IAPSystem.Managers
{
    public class IAPManager : IIAPManager
    {
        #region Variables
        private readonly IBillingAdapter _billingAdapter;

        public event Action<string, bool> OnPurchaseCompleted;
        public event Action<string, string> OnPurchaseFailed;
        public event Action OnPurchaseRestoredEvent;
        #endregion

        #region Contructor
        public IAPManager(IBillingAdapter billingAdapter)
        {
            _billingAdapter = billingAdapter;
        }
        #endregion

        #region Methods
        public void Initialize()
        {
            _billingAdapter.Initialize(success =>
            {
                if (success)
                {
                    UnityEngine.Debug.Log("IAP Initialized Successfully");
                    RestorePurchases();
                    ValidateAndFixPurchaseData();

                }
                else
                    UnityEngine.Debug.LogError("IAP Initialization Failed");
            });
        }

        public void Purchase(string productId)
        {
            _billingAdapter.Purchase(productId, (success, errorMessage) =>
            {
                if (success)
                    OnPurchaseCompleted?.Invoke(productId, true);
                else
                    OnPurchaseFailed?.Invoke(productId, errorMessage);
            });
        }

        public void RestorePurchases()
        {
            _billingAdapter.RestorePurchases(success =>
            {
                UnityEngine.Debug.Log(success ? "Restore Purchases Successful" : "Restore Purchases Failed");
                if (success)
                {
                    OnPurchaseRestoredEvent?.Invoke();
                    ValidateAndFixPurchaseData();
                }
            });
        }

        public string GetLocalizedPrice(string productId)
        {
            return _billingAdapter.GetLocalizedPrice(productId);
        }

        private void ValidateAndFixPurchaseData()
        {
            try
            {
                var analyticsData = SaveSystemHelper.Analytics.Data;
                var gameData = SaveSystemHelper.GameData.Data;

                bool hasReceipt = UnityIAPAdapter.hasReceipt;
                float playerLTV = analyticsData?.playerLTV ?? 0;
                int totalPurchases = gameData?.totalPurchaseDone ?? 0;

                UnityEngine.Debug.Log($"[IAP] Validating purchase data - hasReceipt: {hasReceipt}, playerLTV: {playerLTV}, totalPurchases: {totalPurchases}");

                if (gameData == null)
                {
                    UnityEngine.Debug.LogWarning("[IAP] GameData is not initialized. Cannot validate purchase data.");
                    return;
                }

                // Fix inconsistent data: if we have a receipt but no recorded purchases
                if (hasReceipt && totalPurchases == 0)
                {
                    UnityEngine.Debug.Log("[IAP] Found receipt but no recorded purchases. Fixing data...");
                    SaveSystemHelper.GameData.ModifyData(d => d.totalPurchaseDone = 1);
                    UnityEngine.Debug.Log("[IAP] Updated totalPurchaseDone to 1 based on receipt status.");
                }
                // Fix inconsistent data: if we have recorded purchases but no receipt
                else if (!hasReceipt && totalPurchases > 0)
                {
                    UnityEngine.Debug.Log("[IAP] Found recorded purchases but no receipt. This might indicate a restore issue.");
                    // Don't automatically reset - this could be a legitimate restore case
                    // Log for investigation but don't modify data
                    UnityEngine.Debug.LogWarning("[IAP] Potential data inconsistency detected. Manual investigation may be needed.");
                }
                // Normal case: both receipt and purchase count are consistent
                else if (hasReceipt && totalPurchases > 0)
                {
                    UnityEngine.Debug.Log("[IAP] Purchase data is consistent - user has valid purchases.");
                }
                // Normal case: no receipt and no purchases
                else if (!hasReceipt && totalPurchases == 0)
                {
                    UnityEngine.Debug.Log("[IAP] No purchases detected - user has not made any purchases.");
                }

                UnityEngine.Debug.Log("[IAP] Purchase data validation completed.");
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[IAP] Exception while validating purchase data: {ex.Message}");
            }
        }
        #endregion
    }
}
