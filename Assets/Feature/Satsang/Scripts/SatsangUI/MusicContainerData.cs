using UnityEngine;
using TMPro;
using Nukebox.Games.Feature.Satsang;
using Utils.ServiceLocator;
using Utils.Signals;
using System;
using Nukebox.Games.GameSaveSystem.Data;

namespace Nukebox.Games.SatsangUI
{
    public class MusicContainerData : BaseAudioPlayerButtonBehaviour
    {
        [SerializeField] private TextMeshProUGUI songTitle;
        [SerializeField] private TextMeshProUGUI unlockLevel;
        [SerializeField]private SongInfo songInfo;
        [SerializeField] private GameObject disableOverlay;
        private ISignalManager signalManager;

        protected override void Awake()
        {
            base.Awake();
            signalManager ??= ServiceLocator.GetService<ISignalManager>();

            signalManager.AddListener<BroadcastAudioStateChangeSignal>(OnAudioStateChanged);
            signalManager.AddListener<OnDivinityLevelIncreased>(RefreshButtonOnDivinityLevelIncreased);
        }

		private void OnAudioStateChanged(BroadcastAudioStateChangeSignal signal)
        {
            if (signal.songInfo.id != songInfo.id)
                return;
            UpdateAudioButtonState(signal.audioButtonState);
        }

		private void RefreshButtonOnDivinityLevelIncreased(OnDivinityLevelIncreased increased)
        {
			if(songInfo == null) {
                Debug.LogError($"[Satsang] Current songInfo not found hence not updating");
                return;
            }

            CheckAndEnableSong(songInfo);
		}

		public void InitSongData(SongInfo songInfo)
        {
            Debug.Log($"[Satsang] Initing song container with info : {songInfo.title}");
            this.songInfo = songInfo;
            songTitle.text = songInfo.title;
            unlockLevel.text = songInfo.unlockLevel.ToString();

            CheckAndEnableSong(songInfo);
        }

        private void CheckAndEnableSong(SongInfo songInfo)
        {
            var canUnlock = songInfo.unlockLevel > SaveSystemHelper.GameData.Data.divinityLevel;
            disableOverlay.SetActive(canUnlock);
        }

        protected override void UpdateToPlayState()
        {
            base.UpdateToPlayState();
            
            signalManager.SendSignal<PauseSongSignal>();
        }

        protected override void UpdateToPauseState()
        {
            base.UpdateToPauseState();
            var signal = new RequestSongSignal();
            signal.songInfo = songInfo;
            signalManager.SendSignal(signal);
        }

		private void OnDestroy()
        {
			signalManager.RemoveListener<BroadcastAudioStateChangeSignal>(OnAudioStateChanged);
			signalManager.RemoveListener<OnDivinityLevelIncreased>(RefreshButtonOnDivinityLevelIncreased);
		}
	}
}
