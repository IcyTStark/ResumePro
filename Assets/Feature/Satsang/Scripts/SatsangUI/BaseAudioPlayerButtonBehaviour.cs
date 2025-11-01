using UnityEngine;
using UnityEngine.UI;

namespace Nukebox.Games.SatsangUI
{
    public class BaseAudioPlayerButtonBehaviour : MonoBehaviour
    {
        [Header("UI/Buttons")]
        [SerializeField] protected Button playButton;
        [SerializeField] protected Button pauseButton;

        protected AudioButtonState currentButtonState;

        protected virtual void Awake()
        {
            playButton.onClick.AddListener(UpdateToPauseState);
            pauseButton.onClick.AddListener(UpdateToPlayState);
        }

        protected virtual void OnDestroy()
        {
            playButton.onClick.RemoveListener(UpdateToPauseState);
            pauseButton.onClick.RemoveListener(UpdateToPlayState);
        }

        protected virtual void UpdateToPlayState()
        {
            UpdateAudioButtonState(AudioButtonState.play);
        }

        protected virtual void UpdateToPauseState()
        {
            UpdateAudioButtonState(AudioButtonState.pause);
        }

        protected void UpdateAudioButtonState(AudioButtonState state)
        {
            if (playButton == null || pauseButton == null)
                return;

            switch (state)
            {
                case AudioButtonState.play:
                    currentButtonState = AudioButtonState.play;
                    playButton?.gameObject.SetActive(true);
                    pauseButton?.gameObject.SetActive(false);
                    break;

                case AudioButtonState.pause:
                    currentButtonState = AudioButtonState.pause;
                    playButton?.gameObject.SetActive(false);
                    pauseButton?.gameObject.SetActive(true);
                    break;
            }
        }
    }
}
