using Nukebox.Games.Feature.Satsang.Firebase;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.SatsangUI
{
    public class SatsangButtonController: MonoBehaviour
    {
        [SerializeField] private GameObject satsangButtonParent;
        [SerializeField] private Button satsangEnterButton;

        private ISignalManager signalManager;

        private void Awake()
        {
            var isEnabled = SatsangDataController.Instance.IsEnabled;
            UpdateButtonState(isEnabled);

            satsangEnterButton.onClick.AddListener(OpenAudioPlayer);
        }

        private void Start()
        {
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
        }

        private void OnDestroy()
        {
            satsangEnterButton.onClick.RemoveListener(OpenAudioPlayer);
        }

        private void UpdateButtonState(bool shouldShow)
        {
            Debug.Log($"[Satsang] Setting the enter button to : {shouldShow}");
            satsangButtonParent.SetActive(shouldShow);
        }

        [NaughtyAttributes.Button]
        private void OpenAudioPlayer()
        {
            signalManager.SendSignal<EnableAudioPlayerSignal>();
        }

        
    }
}
