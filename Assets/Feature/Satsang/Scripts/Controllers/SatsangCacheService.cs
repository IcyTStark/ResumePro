using System.IO;
using UnityEngine;

namespace Nukebox.Games.Feature.Satsang
{
    public static class SatsangCacheService
    {
        private static readonly string SATSANG_FOLDER = "Satsang";
        private static readonly string AUDIO_CACHE_FOLDER = "AudioCache";
        private static readonly string METADATA_FILE = "songs.json";

        private static string SatsangPath => Path.Combine(Application.persistentDataPath, SATSANG_FOLDER);
        private static string AudioCachePath => Path.Combine(SatsangPath, AUDIO_CACHE_FOLDER);
        private static string MetadataPath => Path.Combine(SatsangPath, METADATA_FILE);

        /// <summary>
        /// Initialize cache directories
        /// </summary>
        public static void Initialize()
        {
            // Create directories if they don't exist
            if (!Directory.Exists(SatsangPath))
            {
                Directory.CreateDirectory(SatsangPath);
                Debug.Log($"[Satsang] Created cache folder: {SatsangPath}");
            }

            if (!Directory.Exists(AudioCachePath))
            {
                Directory.CreateDirectory(AudioCachePath);
                Debug.Log($"[Satsang] Created audio cache folder: {AudioCachePath}");
            }
        }

        /// <summary>
        /// Load locally cached metadata
        /// </summary>
        public static SongMetadata LoadLocalMetadata()
        {
            if (!File.Exists(MetadataPath))
            {
                Debug.Log("[Satsang] No local metadata found");
                return null;
            }

            try
            {
                string json = File.ReadAllText(MetadataPath);
                SongMetadata metadata = JsonUtility.FromJson<SongMetadata>(json);

                // Update local paths and check if files exist
                foreach (SongInfo song in metadata.songs)
                {
                    song.localPath = GetAudioCachePath(song.id);
                    song.isDownloaded = File.Exists(song.localPath);
                }

                Debug.Log($"[Satsang] Loaded {metadata.songs.Count} songs from local cache");
                return metadata;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[Satsang] Failed to load local metadata: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// Save metadata to local cache
        /// </summary>
        public static void SaveLocalMetadata(SongMetadata metadata)
        {
            try
            {
                string json = JsonUtility.ToJson(metadata, true);
                File.WriteAllText(MetadataPath, json);
                Debug.Log($"[Satsang] Saved metadata with {metadata.songs.Count} songs");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[Satsang] Failed to save metadata: {e.Message}");
            }
        }

        /// <summary>
        /// Get full local path for a song audio file
        /// </summary>
        public static string GetAudioCachePath(string songId)
        {
            return Path.Combine(AudioCachePath, $"{songId}.ogg");
        }

        /// <summary>
        /// Check if a song is downloaded locally
        /// </summary>
        public static bool IsSongDownloaded(string songId)
        {
            string path = GetAudioCachePath(songId);
            return File.Exists(path);
        }

        /// <summary>
        /// Delete a specific song from cache
        /// </summary>
        public static void DeleteSong(string songId)
        {
            string path = GetAudioCachePath(songId);
            if (File.Exists(path))
            {
                File.Delete(path);
                Debug.Log($"[Satsang] Deleted song: {songId}");
            }
        }

        /// <summary>
        /// Clear all cached songs and metadata
        /// </summary>
        public static void ClearAllCache()
        {
            if (Directory.Exists(SatsangPath))
            {
                Directory.Delete(SatsangPath, true);
                Debug.Log("[Satsang] Cleared all cache");
            }
            Initialize();
        }

        /// <summary>
        /// Get total cache size in bytes
        /// </summary>
        public static long GetCacheSize()
        {
            if (!Directory.Exists(AudioCachePath))
                return 0;

            long totalSize = 0;
            DirectoryInfo dirInfo = new DirectoryInfo(AudioCachePath);

            foreach (FileInfo file in dirInfo.GetFiles())
            {
                totalSize += file.Length;
            }

            return totalSize;
        }
    }
}