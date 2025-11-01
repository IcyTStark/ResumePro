using System;
using Nukebox.Games.UI;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.MissionSystem.UI
{
    public class MandirDutiesPopupView : MonoBehaviour, IAndroidBackButtonReceiver
    {
        #region Variables
        [SerializeField] private GameObject mandirDutiesPopup;
        [SerializeField] private Button closeButton;

        private ISignalManager _signalManager;
        private TempleUpgradeManager templeUpgradeManager;

        public MissionProgressView MissionProgressView { get; private set; }
        #endregion

        #region Methods
        private void Awake()
        {
            templeUpgradeManager = ServiceLocator.GetService<TempleUpgradeManager>() ?? FindFirstObjectByType<TempleUpgradeManager>();

            _signalManager = ServiceLocator.GetService<ISignalManager>();
            _signalManager.AddListener<OpenMandirDutiesSignal>(OpenMandirDuties);
            closeButton.onClick.AddListener(ClosePopup);
            BackButtonDispatcher.Instance.AddReceiver(this);
        }

        private void OnDestroy()
        {
            _signalManager.RemoveListener<OpenMandirDutiesSignal>(OpenMandirDuties);
            closeButton.onClick.AddListener(ClosePopup);
            BackButtonDispatcher.Instance?.RemoveReceiver(this);
        }

        public void ClosePopup()
        {
            mandirDutiesPopup.SetActive(false);
        }

        private void OpenMandirDuties(OpenMandirDutiesSignal signal)
        {
            mandirDutiesPopup.SetActive(true);
            MissionProgressView ??= FindFirstObjectByType<MissionProgressView>();
            MissionProgressView.InitializeUI();
        }

        public void OnBackKeyPressed()
        {
            ClosePopup();
        }
        #endregion
    }

    public class OpenMandirDutiesSignal { }
}
