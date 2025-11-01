using System;
using Nukebox.Games.Core;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.IAP
{
    public class RemoveAdsIAPPopupView : MonoBehaviour
    {
        #region Variables
        private ISignalManager signalManager;

        [SerializeField] private IAPView popup;
        #endregion

        #region Methods
        private void Awake()
        {
            signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager?.AddListener<ShowRemoveAdsIAP>(Show);
        }

        private void OnDestroy()
        {
            signalManager?.RemoveListener<ShowRemoveAdsIAP>(Show);
        }

        private void Show(ShowRemoveAdsIAP iAP)
        {
            var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            if (ftueManager.IsRunning)
            {
                ftueManager.OnFTUEFinished += ShowPopup;
            }
            else
            {
                if(iAP != null)
                {
                    popup.ShowPopUp(iAP.isFromInterstitalPopUpView);
                }
                else
                {
                    popup.ShowPopUp();
                }
            }
        }

        private void ShowPopup()
        {
            var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            ftueManager.OnFTUEFinished -= ShowPopup;

            popup.ShowPopUp();
        }
        #endregion
    }

    public class ShowRemoveAdsIAP
    {
        public bool isFromInterstitalPopUpView;
    }
}
