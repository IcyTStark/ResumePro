using System;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.IAP
{
    public class NoAdsHUDButtonView : MonoBehaviour
    {
        #region Variables
        private ISignalManager signalManager;
        #endregion

        #region Methods

        private void Awake()
        {
            signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager?.AddListener<ShowIAPHUDIconSignal>(EnableNoAdButton);
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            signalManager?.RemoveListener<ShowIAPHUDIconSignal>(EnableNoAdButton);
        }

        private void EnableNoAdButton(ShowIAPHUDIconSignal signal)
        {
            GameData gameData = SaveSystemHelper.GameData.Data;

            gameObject.SetActive(!UnityIAPAdapter.hasReceipt);
        }

        private void Start()
        {
            GameData gameData = SaveSystemHelper.GameData.Data;
            gameObject.SetActive(gameData.totalPurchaseDone == 0);

            if (gameObject.activeSelf)
            {
                signalManager?.AddListener<OnPurchaseSuccessful>(DisableObject);
            }
        }

        private void DisableObject(OnPurchaseSuccessful successful)
        {
            signalManager?.RemoveListener<OnPurchaseSuccessful>(DisableObject);
            gameObject.SetActive(false);
        }
        #endregion
    }
}
