using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.IAP;
using Nukebox.Games.SevaId.Data;
using Nukebox.Games.SevaId.Data.Enum;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.SevaId.Controllers
{
    public class GameSevaIdIntegration : MonoBehaviour
    {
        [SerializeField] private SevaIdConfigSO sevaIdConfig;

        [Header("Debug")]
        [SerializeField] private bool showDebugLogs = true;

        private SevaIdManager sevaIdManager;
        private ISignalManager signalManager;

        #region Unity Lifecycle
        void Start()
        {
            InitializeSevaIdIntegration();
            SetupSignalListeners();
            //  SetupIAPCallbacks();
        }

        void OnDestroy()
        {
            CleanupSignalListeners();
            //CleanupIAPCallbacks();
        }
        #endregion

        #region Initialization
        private void InitializeSevaIdIntegration()
        {
            // Find SevaIdManager directly
            sevaIdManager = FindFirstObjectByType<SevaIdManager>();

            if (sevaIdManager == null)
            {
                Debug.LogError("[SevaIdIntegration] SevaIdManager not found in scene!");
                return;
            }

            if (sevaIdManager == null)
            {
                Debug.LogError("[SevaIdIntegration] SevaIdManager not found on Canvas_SanID!");
                return;
            }

            // Get SignalManager from ServiceLocator
            signalManager = ServiceLocator.GetService<ISignalManager>();

            if (signalManager == null)
            {
                Debug.LogError("[SevaIdIntegration] ISignalManager not found in ServiceLocator!");
                return;
            }

            LogDebug("SevaId integration initialized successfully");
        }

        #endregion

        #region Divinity Milestone Integration

        private void SetupSignalListeners()
        {
            if (signalManager == null) return;

            try
            {
                // Listen to temple upgrade completion signal
                //StaticCoroutineScheduler.StaticCoroutineScheduler.Schedule(() => OnDivinityUpdated(null), 0.4f);
                signalManager.AddListener<OnRenovationCompletePopupClosed>(OnDivinityUpdated);
                LogDebug("Signal listener added for OnTempleUpgradeAnimationCompleteSignal");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[SevaIdIntegration] Failed to add signal listener: {ex.Message}");
            }
        }

        private void CleanupSignalListeners()
        {
            if (signalManager == null) return;

            try
            {
                signalManager.RemoveListener<OnRenovationCompletePopupClosed>(OnDivinityUpdated);
                LogDebug("Signal listener removed for OnTempleUpgradeAnimationCompleteSignal");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[SevaIdIntegration] Failed to remove signal listener: {ex.Message}");
            }
        }

        /// <summary>
        /// Called when temple upgrade animation completes (divinity milestone reached)
        /// </summary>
        private void OnDivinityUpdated(OnRenovationCompletePopupClosed signal)
        {
            if (!sevaIdConfig.enableSevaIdTriggers)
            {
                LogDebug("Seva ID triggers disabled - skipping divinity check");
                return;
            }

            LogDebug($"Temple upgrade animation complete signal received");

            // Check if we should show Seva ID for divinity milestone
            if (ShouldTriggerSevaIdForDivinity())
            {
                TriggerSevaIdForDivinity();
            }
        }

        private bool ShouldTriggerSevaIdForDivinity()
        {
            // Don't show if Seva ID already exists
            if (SevaIdDataManager.IsSevaIdCreated())
            {
                LogDebug("Seva ID already exists - skipping divinity trigger");
                return false;
            }

            // Check if player has reached divinity milestone
            // You might need to get current divinity from your game systems
            int currentDivinity = GetCurrentDivinityLevel();

            bool shouldTrigger = currentDivinity >= sevaIdConfig.divinityMilestoneThreshold;

            if (shouldTrigger)
            {
                LogDebug($"Divinity milestone reached: {currentDivinity} >= {sevaIdConfig.divinityMilestoneThreshold}");
            }
            else
            {
                LogDebug($"Divinity milestone not reached yet: {currentDivinity} < {sevaIdConfig.divinityMilestoneThreshold}");
            }

            return shouldTrigger;
        }

        private void TriggerSevaIdForDivinity()
        {
            if (sevaIdManager == null) return;

            LogDebug("🌟 Triggering Seva ID creation for divinity milestone");
            sevaIdManager.TriggerSevaIdCreation(TriggerType.DivinityMilestone);
        }

        /// <summary>
        /// Get current divinity level from your game systems
        /// Replace this with your actual divinity tracking system
        /// </summary>
        private int GetCurrentDivinityLevel()
        {
            return SaveSystemHelper.GameData.Data.divinityLevel;
        }

        #endregion

        #region IAP Integration

        private void SetupIAPCallbacks()
        {
            try
            {
                // Subscribe to IAP success callback
                if (UnityIAPAdapterMono.Instance.SuccessCallback != null)
                {
                    UnityIAPAdapterMono.Instance.SuccessCallback = OnIAPPurchaseSuccess;
                    LogDebug("IAP success callback subscribed");
                }
                else
                {
                    Debug.LogWarning("[SevaIdIntegration] UnityIAPAdapterMono.SuccessCallback is null");
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[SevaIdIntegration] Failed to setup IAP callbacks: {ex.Message}");
            }
        }

        private void CleanupIAPCallbacks()
        {
            try
            {
                // Unsubscribe from IAP success callback
                if (UnityIAPAdapterMono.Instance.SuccessCallback != null)
                {
                    UnityIAPAdapterMono.Instance.SuccessCallback = OnIAPPurchaseSuccess;
                    LogDebug("IAP success callback unsubscribed");
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[SevaIdIntegration] Failed to cleanup IAP callbacks: {ex.Message}");
            }
        }

        /// <summary>
        /// Called when IAP purchase succeeds
        /// </summary>
        /// <param name="productId">The purchased product ID</param>
        /// <param name="success">Whether the purchase was successful</param>
        private void OnIAPPurchaseSuccess(string productId, bool success)
        {
            if (!sevaIdConfig.enableSevaIdTriggers)
            {
                LogDebug("Seva ID triggers disabled - skipping IAP check");
                return;
            }

            if (!success)
            {
                LogDebug($"IAP purchase failed for product: {productId}");
                return;
            }

            LogDebug($"💰 IAP purchase successful: {productId}");

            // Always trigger Seva ID for IAP (even if already exists, for donation registration)
            TriggerSevaIdForIAP(productId);
        }

        private void TriggerSevaIdForIAP(string productId)
        {
            if (sevaIdManager == null) return;

            // Get product details for display
            float productPrice = GetProductPrice(productId);
            string productName = GetProductDisplayName(productId);

            LogDebug($"💰 Triggering Seva ID creation for IAP: {productName} (${productPrice:F2})");
            sevaIdManager.TriggerSevaIdCreationForIAP(productId, productPrice, productName);
        }

        /// <summary>
        /// Get product price for display
        /// Replace with your actual product pricing system
        /// </summary>
        private float GetProductPrice(string productId)
        {
            // TODO: Replace with your actual IAP price lookup
            // Examples:
            // return IAPManager.GetProductPrice(productId);
            // return ServiceLocator.GetService<IIAPService>().GetPrice(productId);

            // Placeholder pricing
            return productId switch
            {
                "premium_package" => 9.99f,
                "divinity_boost" => 4.99f,
                "temple_upgrade" => 2.99f,
                _ => 1.99f
            };
        }

        /// <summary>
        /// Get product display name
        /// Replace with your actual product naming system
        /// </summary>
        private string GetProductDisplayName(string productId)
        {
            // TODO: Replace with your actual product name lookup
            // Examples:
            // return IAPManager.GetProductName(productId);
            // return ServiceLocator.GetService<IIAPService>().GetDisplayName(productId);

            // Placeholder names
            return productId switch
            {
                "premium_package" => "Premium Package",
                "divinity_boost" => "Divinity Boost",
                "temple_upgrade" => "Temple Upgrade",
                _ => productId
            };
        }

        #endregion

        #region Public Methods (for manual testing/debugging)

        /// <summary>
        /// Manual trigger for divinity milestone (for testing)
        /// </summary>
        [ContextMenu("Test Divinity Trigger")]
        public void TestDivinityTrigger()
        {
            LogDebug("Manual divinity trigger test");
            TriggerSevaIdForDivinity();
        }

        /// <summary>
        /// Manual trigger for IAP (for testing)
        /// </summary>
        [ContextMenu("Test IAP Trigger")]
        public void TestIAPTrigger()
        {
            LogDebug("Manual IAP trigger test");
            TriggerSevaIdForIAP("test_product");
        }

        /// <summary>
        /// Check if Seva ID integration is working
        /// </summary>
        public bool IsSevaIdIntegrationReady()
        {
            bool ready = sevaIdManager != null && signalManager != null;
            LogDebug($"Seva ID integration ready: {ready}");
            return ready;
        }

        #endregion

        #region Utility

        private void LogDebug(string message)
        {
            if (showDebugLogs)
            {
                Debug.Log($"[SevaIdIntegration] {message}");
            }
        }

        #endregion
    }
}
