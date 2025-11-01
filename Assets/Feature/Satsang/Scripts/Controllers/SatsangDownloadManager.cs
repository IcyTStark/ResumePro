using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Nukebox.Games.SatsangUI;
using UnityEngine;
using UnityEngine.Networking;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Feature.Satsang
{
    public class SatsangDownloadManager : Singleton<SatsangDownloadManager>
    {
        public bool IsDownloadComplete { get; private set; }
        private ISignalManager signalManager;

        public void StartDownload()
        {
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            StartCoroutine(SyncSongsInBackground());
        }

        private IEnumerator SyncSongsInBackground()
        {
            // Check internet connectivity
            if (Application.internetReachability == NetworkReachability.NotReachable)
            {
                Debug.Log("[Satsang] No internet, using cached songs only");
                yield break;
            }

            // Get catalog URL from config
            string catalogURL = Firebase.SatsangDataController.Instance.SongsCatalogURL;

            if (string.IsNullOrEmpty(catalogURL))
            {
                Debug.LogError("[Satsang] SongsCatalogURL is not configured!");
                yield break;
            }

            // Fetch remote metadata
            SongMetadata remoteMetadata = null;
            yield return FetchRemoteMetadata(catalogURL, (metadata) => remoteMetadata = metadata);

            if (remoteMetadata == null)
            {
                Debug.LogError("[Satsang] Failed to fetch remote metadata");
                yield break;
            }

            // Load local metadata
            SongMetadata localMetadata = SatsangCacheService.LoadLocalMetadata();

            // Determine songs to download
            List<SongInfo> songsToDownload = GetSongsToDownload(remoteMetadata, localMetadata);

            if (songsToDownload.Count == 0)
            {
                Debug.Log("[Satsang] All songs are up to date");
                //Destroy(gameObject);
                IsDownloadComplete = true;
                signalManager.SendSignal<RefreshSatsangAudioPlayerUI>();
                yield break;
            }

            Debug.Log($"[Satsang] Downloading {songsToDownload.Count} new songs in background");

            // Download songs one by one
            foreach (SongInfo song in songsToDownload)
            {
                yield return DownloadSong(song);
            }

            // Update local metadata with all songs from remote
            UpdateLocalMetadata(remoteMetadata);

            Debug.Log("[Satsang] Background download complete");
            //Destroy(gameObject);
            IsDownloadComplete = true;
            signalManager.SendSignal<RefreshSatsangAudioPlayerUI>();
        }

        private IEnumerator FetchRemoteMetadata(string url, System.Action<SongMetadata> callback)
        {
            using (UnityWebRequest www = UnityWebRequest.Get(url))
            {
                yield return www.SendWebRequest();

                if (www.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        string json = www.downloadHandler.text;
                        SongMetadata metadata = JsonUtility.FromJson<SongMetadata>(json);
                        callback?.Invoke(metadata);
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError($"[Satsang] Failed to parse metadata: {e.Message}");
                        callback?.Invoke(null);
                    }
                }
                else
                {
                    Debug.LogError($"[Satsang] Failed to fetch metadata: {www.error}");
                    callback?.Invoke(null);
                }
            }
        }

        private List<SongInfo> GetSongsToDownload(SongMetadata remote, SongMetadata local)
        {
            if (local == null || local.songs == null)
            {
                // No local cache, download everything
                return remote.songs;
            }

            // Get IDs of locally cached songs
            HashSet<string> localIds = new HashSet<string>(local.songs.Select(s => s.id));

            // Find songs that are in remote but not in local
            return remote.songs.Where(s => !localIds.Contains(s.id)).ToList();
        }

        private IEnumerator DownloadSong(SongInfo song)
        {
            string localPath = SatsangCacheService.GetAudioCachePath(song.id);

            Debug.Log($"[Satsang] Downloading: {song.title}");

            using (UnityWebRequest www = UnityWebRequest.Get(song.url))
            {
                yield return www.SendWebRequest();

                if (www.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        System.IO.File.WriteAllBytes(localPath, www.downloadHandler.data);
                        Debug.Log($"[Satsang] Downloaded: {song.title}");
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError($"[Satsang] Failed to save {song.title}: {e.Message}");
                    }
                }
                else
                {
                    Debug.LogError($"[Satsang] Failed to download {song.title}: {www.error}");
                }
            }
        }

        private void UpdateLocalMetadata(SongMetadata remoteMetadata)
        {
            // Update local paths and download status
            foreach (SongInfo song in remoteMetadata.songs)
            {
                string localPath = SatsangCacheService.GetAudioCachePath(song.id);
                song.localPath = localPath;
                song.isDownloaded = System.IO.File.Exists(localPath);
            }

            // Save to local cache
            SatsangCacheService.SaveLocalMetadata(remoteMetadata);
        }
    }
}