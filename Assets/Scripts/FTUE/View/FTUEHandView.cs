using System;
using Nukebox.Games.FTUE.Controller;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.FTUE.View
{
    public class FTUEHandView : MonoBehaviour
    {
        #region Variables
        public GameObject handObject;
        public GameObject handTransformObject;
        public Image overlayImage;
        public Animator tapAnimation;
        private ISignalManager signalManager;
        #endregion

        #region Methods
        private void Awake()
        {
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            signalManager?.AddListener<FTUEHandInitSignal>(ShowFtueHand);
        }

        private void OnDestroy()
        {
            signalManager?.RemoveListener<FTUEHandInitSignal>(ShowFtueHand);
        }

        private void ShowFtueHand(FTUEHandInitSignal signal)
        {
            handObject.SetActive(signal.canShow);
            handTransformObject.transform.localPosition = signal.handPosition;
            tapAnimation.SetTrigger("ClickOrTap");
           // overlayImage.enabled = signal.canShowOverlay;
        }
        #endregion
    }
}
