using System;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Ads
{
    public class AdCountdownLauncher : MonoBehaviour
    {
        #region Variables
        private ISignalManager signalManager;
        public AdCountdown AdCountdown { get; private set; }

        [SerializeField] private GameObject adCountdownTimerObject;

        [SerializeField] private int adShowTimeInSeconds = 5;
        #endregion

        #region Methods
        private void Start()
        {
            AdCountdown = adCountdownTimerObject.GetComponent<AdCountdown>();
            signalManager = ServiceLocator.GetService<ISignalManager>();

            signalManager.AddListener<AdCountdownLaunchSignal>(ShowAddCountdown);
        }

        private void ShowAddCountdown(AdCountdownLaunchSignal signal)
        {
            adCountdownTimerObject.SetActive(true);
            AdCountdown.StartCountdown(adShowTimeInSeconds, signal.callback);
        }

        private void OnDestroy()
        {
            signalManager.RemoveListener<AdCountdownLaunchSignal>(ShowAddCountdown);
        }
        #endregion
    }

    public class AdCountdownLaunchSignal {

        public Action callback;
    }
}
