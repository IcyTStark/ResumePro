using System;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.IAPSystem.Interfaces;
using Nukebox.Games.IAPSystem.Managers;
using Unity.Services.Core;

namespace Nukebox.Games.IAP
{
    public class UnityIAPAdapterMono : Singleton<UnityIAPAdapterMono>
    {
        #region Variables
        private IAPManager _iapManager;
        public IAPManager IAPManager => _iapManager;

        private Action<string, bool> successCallback;
        private Action<string, string> failCallback;
        public Action onPurchaseRestoredEvent;

        public Action<string, bool> SuccessCallback
        {
            get
            {
                return successCallback;
            }
            set
            {
                successCallback += value;
            }
        }

        [UnityEngine.SerializeField] private IAPFeatureCatalogSO _featureCatalog;
        #endregion

        #region Methods
        protected override void Awake()
        {
            base.Awake();
            IBillingAdapter billingAdapter = new UnityIAPAdapter(_featureCatalog);
            _iapManager = new IAPManager(billingAdapter);
        }

        private async void Start()
        {
            await UnityServices.InitializeAsync();
            _iapManager.OnPurchaseRestoredEvent += OnPurchaseRestored;
            _iapManager.OnPurchaseCompleted += OnPurchaseSuccessful;
            _iapManager.OnPurchaseFailed += OnPurchaseUnsuccessful;
            _iapManager.Initialize();
        }

        private void OnDestroy()
        {
            _iapManager.OnPurchaseRestoredEvent -= OnPurchaseRestored;
            _iapManager.OnPurchaseCompleted -= OnPurchaseSuccessful;
            _iapManager.OnPurchaseFailed -= OnPurchaseUnsuccessful;
        }

        private void OnPurchaseRestored()
        {
            onPurchaseRestoredEvent?.Invoke();
            //GameData gameData = SaveSystemHelper.GameData.Data;
            //gameData.totalPurchaseDone++;
        }

        public void Purchase(string productId, Action<string, bool> successCallback, Action<string, string> failCallback)
        {
            this.successCallback = successCallback;
            this.failCallback = failCallback;
            _iapManager.Purchase(productId);
        }

        private void OnPurchaseSuccessful(string status, bool productId)
        {
            successCallback?.Invoke(status, productId);
            //if (successCallback == null)
            //{
            //    GameData gameData = SaveSystemHelper.GameData.Data;
            //    gameData.totalPurchaseDone++;
            //}
        }

        private void OnPurchaseUnsuccessful(string productId, string reason)
        {
            failCallback?.Invoke(productId, reason);
        }
        #endregion
    }
}
