using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using Nukebox.Games.Feature.Satsang;
using Utils.ServiceLocator;
using Utils.Signals;
using System.Collections.Generic;
using Nukebox.Games.GameSaveSystem.Data;

namespace Nukebox.Games.SatsangUI
{
    [RequireComponent(typeof(AudioSource))]
    public class SatsangAudioManager : Singleton<SatsangAudioManager>
    {
        private AudioSource audioSource;
        private ISignalManager signalManager;
        private SongInfo currentSong;
        private bool isPlaying = false;
        private Coroutine loadAudioCoroutine;
        private Coroutine autoplayCoroutine;
        private FeedbackManager feedbackManager;


        protected override void Awake()
        {
            base.Awake();
            audioSource = GetComponent<AudioSource>();
            signalManager = ServiceLocator.GetService<ISignalManager>();

            signalManager.AddListener<RequestSongSignal>(OnSongRequested);
            signalManager.AddListener<PauseSongSignal>(OnPauseRequested);
            signalManager.AddListener<BroadcastAudioStateChangeSignal>(OnAudioStateChanged);
        }
        private void Start()
        {
            autoplayCoroutine = StartCoroutine(AutoplayMonitor());
            feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            Debug.Log("[SatsangAudio] Autoplay started");
        }

        private void OnDestroy()
        {
            signalManager?.RemoveListener<RequestSongSignal>(OnSongRequested);
            signalManager?.RemoveListener<PauseSongSignal>(OnPauseRequested);
            signalManager?.RemoveListener<BroadcastAudioStateChangeSignal>(OnAudioStateChanged);
        }


        private void OnSongRequested(RequestSongSignal signal)
        {
            Debug.Log($"[SatsangAudio] Song requested: {signal.songInfo.title}");
            if (currentSong != null && signal.songInfo.id == currentSong.id)
                return;
            PlaySong(signal.songInfo);
        }

        private void OnPauseRequested(PauseSongSignal signal)
        {
            Debug.Log("[SatsangAudio] Pause requested");
            PauseSong();
        }

        private void OnAudioStateChanged(BroadcastAudioStateChangeSignal signal)
        {
            // Only respond if it's for the current song
            if (currentSong == null || signal.songInfo.id != currentSong.id)
                return;

            switch (signal.audioButtonState)
            {
                case AudioButtonState.play:
                    PauseSong();
                    break;
                case AudioButtonState.pause:
                    if (currentSong.id == signal.songInfo.id && audioSource.clip != null)
                    {
                        ResumeSong();
                    }
                    else
                    {
                        PlaySong(signal.songInfo);
                    }
                    break;
            }
        }

        private IEnumerator AutoplayMonitor()
        {
            while (true)
            {
                // Check if we have a clip loaded and it has finished playing
                if (audioSource.clip != null &&
                    isPlaying &&
                    !audioSource.isPlaying)
                {
                    Debug.Log("[SatsangAudio] Song finished, playing next...");
                    isPlaying = false; // Reset the flag
                    yield return new WaitForSeconds(0.5f); // Small gap between songs
                    PlayNextInPlaylist();
                }

                yield return new WaitForSeconds(0.1f); // Check every 100ms
            }
        }

        private void PlayNextInPlaylist()
        {
            signalManager.SendSignal<RequestNextSongSignal>();
        }


        /// <summary>
        /// Play a song from the cached local file
        /// </summary>
        public void PlaySong(SongInfo songInfo)
        {
            if (songInfo == null)
            {
                Debug.LogError("[SatsangAudio] Cannot play null song");
                return;
            }

            // Check if song is downloaded - Should ideally never trigger. Added fallback
            if (!songInfo.isDownloaded)
            {
                Debug.LogWarning($"[SatsangAudio] Song not downloaded: {songInfo.title}");
                return;
            }

            // Stop current song if playing
            if (isPlaying)
            {
                StopSong();
            }

            currentSong = songInfo;

            // Load and play the audio file
            if (loadAudioCoroutine != null)
            {
                StopCoroutine(loadAudioCoroutine);
            }
            loadAudioCoroutine = StartCoroutine(LoadAndPlayAudio(songInfo.localPath));
        }


        private IEnumerator LoadAndPlayAudio(string filePath)
        {
            Debug.Log($"[SatsangAudio] Loading audio from: {filePath}");

            // Unity requires file:// protocol for local files
            string url = "file://" + filePath;

            using (UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip(url, AudioType.OGGVORBIS))
            {
                yield return www.SendWebRequest();

                if (www.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"[SatsangAudio] Failed to load audio: {www.error}");
                    yield break;
                }

                AudioClip clip = DownloadHandlerAudioClip.GetContent(www);

                if (clip == null)
                {
                    Debug.LogError("[SatsangAudio] Audio clip is null");
                    yield break;
                }

                audioSource.clip = clip;
                audioSource.Play();
                isPlaying = true;

                Debug.Log($"[SatsangAudio] Now playing: {currentSong.title}");
            }
        }

        public void PauseSong()
        {
            if (audioSource.isPlaying)
            {
                audioSource.Pause();
                isPlaying = false;
                Debug.Log("[SatsangAudio] Song paused");    
            }
        }

        public void ResumeSong()
        {
            if (!audioSource.isPlaying && audioSource.clip != null)
            {
                audioSource.UnPause();
                isPlaying = true;
                Debug.Log("[SatsangAudio] Song resumed");
            }
        }

        public void StopSong()
        {
            if (audioSource.isPlaying || audioSource.clip != null)
            {
                audioSource.Stop();
                audioSource.clip = null;
                isPlaying = false;
                Debug.Log("[SatsangAudio] Song stopped");
            }
        }

        public void Seek(float time)
        {
            if (audioSource.clip != null)
            {
                audioSource.time = Mathf.Clamp(time, 0f, audioSource.clip.length);
            }
        }

        public SongInfo GetCurrentSong()
        {
            return currentSong;
        }

        public bool IsPlaying()
        {
            return isPlaying && audioSource.isPlaying;
        }
    }    
}