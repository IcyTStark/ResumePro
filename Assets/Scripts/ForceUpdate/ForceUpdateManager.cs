using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.ForceUpdate
{
    public class ForceUpdateManager :  MonoBehaviour
    {
        #region Variables
        [Header("Popup UI Elements")]
        [SerializeField] private GameObject popupPanel;
        [SerializeField] private Button updateButton;
        private ISignalManager signalManager;
        private string updateUrl;

        #endregion

        #region Methods
        private void Awake()
        {
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            updateButton.onClick.AddListener(OnUpdateClicked);
            signalManager.AddListener<ForceUpdateSignal>(UpdateURL);

            popupPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            signalManager.RemoveListener<ForceUpdateSignal>(UpdateURL);
        }

        private void UpdateURL(ForceUpdateSignal signal)
        {
            updateUrl = signal.updateUrl;
            ShowPopup();
        }

        private void ShowPopup()
        {
            popupPanel.SetActive(true);
            Time.timeScale = 0f;
        }

        private void OnUpdateClicked()
        {
            if (!string.IsNullOrEmpty(updateUrl))
                Application.OpenURL(updateUrl);
        }
        #endregion
    }
}