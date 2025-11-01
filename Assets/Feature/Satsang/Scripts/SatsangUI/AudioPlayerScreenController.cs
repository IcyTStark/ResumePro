using System;
using UnityEngine;
using TMPro;
using Nukebox.Games.Feature.Satsang;
using System.Collections.Generic;
using Utils.ServiceLocator;
using Utils.Signals;
using UnityEngine.UI;
using Nukebox.Games.GameSaveSystem.Data;

namespace Nukebox.Games.SatsangUI
{
    public class AudioPlayerScreenController : BaseAudioPlayerButtonBehaviour
    {
        [SerializeField] private GameObject audioPlayerPrefab;
        [SerializeField] private GameObject musicContainerData;
        [SerializeField] private Transform parentContainer;

        [Header("UI/Buttons")]
        [SerializeField] private Button rewindButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private TextMeshProUGUI mainSongTitle;

        private List<SongInfo> cachedSongs = new();
        private ISignalManager signalManager;
        private SongInfo currentSongInfo;
        private bool isScreenUpdated;

        protected override void Awake()
        {
            base.Awake();
            signalManager ??= ServiceLocator.GetService<ISignalManager>();

            signalManager.AddListener<EnableAudioPlayerSignal>(OnEnterClicked);
            signalManager.AddListener<RequestSongSignal>(OnSongPlayRequested);
            signalManager.AddListener<PauseSongSignal>(OnSongPaused);
            signalManager.AddListener<RefreshSatsangAudioPlayerUI>(OnRefreshScreenRequested);
            signalManager.AddListener<RequestNextSongSignal>(OnNextSongRequested);
            closeButton.onClick.AddListener(ClosePopup);


            nextButton.onClick.AddListener(PlayNextSong);
            rewindButton.onClick.AddListener(OnRewindSong);

            GetCachedData();
        }

        private void GetCachedData()
        {
            Debug.Log("[Satsang] Loading cached songs for UI");
            var metaData = SatsangCacheService.LoadLocalMetadata();
            cachedSongs = metaData.songs;
            if(cachedSongs.Count !=0)
                currentSongInfo = cachedSongs[0];
            Debug.Log($"[Satsang] Loaded {cachedSongs.Count} songs in memory");
        }

        private void RefreshCacheData()
        {
            Debug.Log("[Satsang] Reloading cached songs for UI");
            cachedSongs.Clear();
            GetCachedData();
        }

        protected override void OnDestroy()
        {
            signalManager.RemoveListener<EnableAudioPlayerSignal>(OnEnterClicked);
            signalManager.RemoveListener<RequestSongSignal>(OnSongPlayRequested);
            signalManager.RemoveListener<PauseSongSignal>(OnSongPaused);
            signalManager.RemoveListener<RefreshSatsangAudioPlayerUI>(OnRefreshScreenRequested);
            closeButton.onClick.RemoveListener(ClosePopup);
            signalManager.RemoveListener<RequestNextSongSignal>(OnNextSongRequested);

            nextButton.onClick.RemoveListener(PlayNextSong);
            rewindButton.onClick.RemoveListener(OnRewindSong);

            ClearCurrentMusicContainers();
        }

        private void OnEnable()
        {
            UpdateAudioButtonState(AudioButtonState.play); // is paused initially, hence set to (must)play state
        }

        private void OnEnterClicked(EnableAudioPlayerSignal signal)
        {
            audioPlayerPrefab.SetActive(true);
            UpdateScreen();
        }

        private void OnRefreshScreenRequested(RefreshSatsangAudioPlayerUI signal)
        {
            RefreshCacheData();
            isScreenUpdated = false;
        }

        private void UpdateScreen()
        {
            if (isScreenUpdated)
                return;

            Debug.Log("[Satsang][UpdateScreen] Updating the screen");
            
            ClearCurrentMusicContainers();
            PopuplateUI();
            UpdateSongName(currentSongInfo);
            BroadcastPlaybackState(currentButtonState);
            isScreenUpdated = true;
        }

        private void PopuplateUI()
        {
            foreach (var songInfo in cachedSongs)
            {
                if (!songInfo.isDownloaded)
                    continue;
                var obj = Instantiate(musicContainerData, parentContainer);
                var musicContainer = obj.GetComponent<MusicContainerData>();
                musicContainer.InitSongData(songInfo);
            }
        }

        private void OnNextSongRequested(RequestNextSongSignal signal)
        {
            PlayNextSong();
        }

        protected override void UpdateToPauseState()
        {
            base.UpdateToPauseState();// request song here
            var signal = new RequestSongSignal();
            signal.songInfo = currentSongInfo;
            signalManager.SendSignal(signal);
        }

        protected override void UpdateToPlayState()
        {
            base.UpdateToPlayState();
            BroadcastPlaybackState(AudioButtonState.play);
        }

        private void OnSongPlayRequested(RequestSongSignal signaldata)
        {
            UpdateAudioButtonState(AudioButtonState.play);
            BroadcastPlaybackState(AudioButtonState.play);


            currentSongInfo = signaldata.songInfo;
            UpdateSongName(currentSongInfo);
            UpdateAudioButtonState(AudioButtonState.pause);
            BroadcastPlaybackState(AudioButtonState.pause);
        }

        private void OnSongPaused(PauseSongSignal signal)
        {
            UpdateAudioButtonState(AudioButtonState.play);
            BroadcastPlaybackState(AudioButtonState.play);
        }

        private void BroadcastPlaybackState(AudioButtonState audioButtonState)
        {
            var signal = new BroadcastAudioStateChangeSignal();
            signal.audioButtonState = audioButtonState;
            signal.songInfo = currentSongInfo;
            signalManager.SendSignal(signal);
        }

        private void ClearCurrentMusicContainers()
        {
            foreach (Transform child in parentContainer)
                Destroy(child.gameObject);
        }

        public void UpdateSongName(SongInfo songInfo)
        {
            mainSongTitle.text = songInfo.title;
        }

        private void PlayNextSong()
        {
            if (cachedSongs == null || cachedSongs.Count == 0)
            {
                Debug.LogError("[Satsang] No songs available");
                return;
            }

            int currentIndex = cachedSongs.FindIndex(song => song.id == currentSongInfo.id);

            if (currentIndex == -1)
            {
                Debug.LogWarning("[Satsang] Current song not found in list");
                return;
            }

            var nextPlayableSong = GetValidNextSongIndex(currentIndex);
            SendRequestToPlaySong(nextPlayableSong);

        }

        private int GetValidNextSongIndex(int currentIndex)
        {
            int checkedCount = 0;
            int nextIndex = currentIndex;

            while (checkedCount < cachedSongs.Count)
            {
                nextIndex = (nextIndex + 1) % cachedSongs.Count;

                if (cachedSongs[nextIndex].unlockLevel <= SaveSystemHelper.GameData.Data.divinityLevel)
                    return nextIndex;

                checkedCount++;
            }

            // No valid song found - return current index or handle error
            Debug.LogWarning("[Satsang] No playable songs found. Staying on current song.");
            return currentIndex;
        }

        private void SendRequestToPlaySong(int index)
        {
            var signal = new RequestSongSignal();
            signal.songInfo = cachedSongs[index];
            signalManager.SendSignal(signal);
        }

        private void OnRewindSong()
        {
            SatsangAudioManager.Instance.Seek(0f);
            Debug.Log("[Satsang] Rewinding current song to beginning");
        }

        private void ClosePopup()
        {
            audioPlayerPrefab.SetActive(false);
        }
    }

    public class RequestNextSongSignal
    {
        
    }
}
