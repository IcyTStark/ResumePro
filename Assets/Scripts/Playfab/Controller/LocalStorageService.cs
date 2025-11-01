using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections;
using UnityEngine;

namespace Nukebox.Games.Playfab.Controller
{
    public static class LocalStorageService
    {
        private const string DATA_FOLDER = "PlayerData";
        private const string FILE_EXTENSION = ".json";

        private static string _cachedPersistentDataPath;
        private static readonly object _pathLock = new object();
        private static bool _isInitialized = false;
        private const bool USE_ENCRYP = true;

        #region Initialization

        public static void Initialize()
        {
            lock (_pathLock)
            {
                if (_isInitialized) return;

                try
                {
                    _cachedPersistentDataPath = Application.persistentDataPath;
                    _isInitialized = true;
                    Debug.Log($"[LocalStorageService] Initialized with path: {_cachedPersistentDataPath}");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[LocalStorageService] Failed to initialize: {ex.Message}");
                    throw;
                }
            }
        }

        private static string GetCachedPersistentDataPath()
        {
            lock (_pathLock)
            {
                if (!_isInitialized)
                {
                    Initialize();
                }
                return _cachedPersistentDataPath;
            }
        }

        private static string GetDataFilePath(string key)
        {
            string basePath = GetCachedPersistentDataPath();
            string folder = Path.Combine(basePath, DATA_FOLDER);

            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }
            return Path.Combine(folder, key + FILE_EXTENSION);
        }

        #endregion

        #region Async File Operations (Background Thread)

        public static async Task<bool> SaveDataAsync(string key, string jsonData)
        {
            try
            {
                await Task.Run(() =>
                {
                    string filePath = GetDataFilePath(key);
                    string encryptedData = USE_ENCRYP ? EncryptionUtility.Encrypt(jsonData) : jsonData;
                    File.WriteAllText(filePath, encryptedData);
                });
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LocalStorageService] Failed to save data for key {key}: {ex.Message}");
                return false;
            }
        }

        public static async Task<string> LoadDataAsync(string key)
        {
            try
            {
                return await Task.Run(() =>
                {
                    string filePath = GetDataFilePath(key);
                    var data = File.Exists(filePath) ? File.ReadAllText(filePath) : string.Empty;
                    string decryptedData = string.Empty;

                    if (!string.IsNullOrEmpty(data))
                    {
                        if (USE_ENCRYP)
                        {
                            try
                            {
                                decryptedData = EncryptionUtility.Decrypt(data);
                            }
                            catch (FormatException)
                            {
                                Debug.LogWarning($"[LocalStorageService] Data for {key} is not valid Base64. Returning raw content.");
                                decryptedData = data;
                            }
                        }
                        else
                        {
                            decryptedData = data;
                        }
                    }

                    return decryptedData;
                });
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LocalStorageService] Failed to load data for key {key}: {ex.Message}");
                return null;
            }
        }


        public static async Task<bool> DeleteDataAsync(string key)
        {
            try
            {
                await Task.Run(() =>
                {
                    string filePath = GetDataFilePath(key);
                    if (File.Exists(filePath))
                    {
                        File.Delete(filePath);
                    }
                });
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LocalStorageService] Failed to delete data for key {key}: {ex.Message}");
                return false;
            }
        }

        #endregion

        #region Coroutine Wrappers (Main Thread)

        public static IEnumerator SaveDataCoroutine(string key, string jsonData, Action<bool> onComplete)
        {
            bool completed = false;
            bool result = false;

            SaveDataAsync(key, jsonData).ContinueWith(task =>
            {
                result = task.Result;
                completed = true;
            });

            while (!completed)
            {
                yield return null;
            }

            onComplete?.Invoke(result);
        }

        public static IEnumerator LoadDataCoroutine(string key, Action<string> onComplete)
        {
            bool completed = false;
            string result = null;

            LoadDataAsync(key).ContinueWith(task =>
            {
                result = task.Result;
                completed = true;
            });

            while (!completed)
            {
                yield return null;
            }

            onComplete?.Invoke(result);
        }

        public static IEnumerator DeleteDataCoroutine(string key, Action<bool> onComplete)
        {
            bool completed = false;
            bool result = false;

            DeleteDataAsync(key).ContinueWith(task =>
            {
                result = task.Result;
                completed = true;
            });

            while (!completed)
            {
                yield return null;
            }

            onComplete?.Invoke(result);
        }

        #endregion

        #region Utility Methods

        public static bool HasData(string key)
        {
            try
            {
                string filePath = GetDataFilePath(key);
                return File.Exists(filePath);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LocalStorageService] Failed to check data existence for key {key}: {ex.Message}");
                return false;
            }
        }

        public static List<string> GetAllDataKeys()
        {
            try
            {
                string basePath = GetCachedPersistentDataPath();
                string folder = Path.Combine(basePath, DATA_FOLDER);
                if (!Directory.Exists(folder))
                    return new List<string>();

                var files = Directory.GetFiles(folder, "*" + FILE_EXTENSION);
                return files.Select(file => Path.GetFileNameWithoutExtension(file)).ToList();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LocalStorageService] Failed to get data keys: {ex.Message}");
                return new List<string>();
            }
        }

        public static async Task<bool> ClearAllDataAsync()
        {
            try
            {
                await Task.Run(() =>
                {
                    string basePath = GetCachedPersistentDataPath();
                    string dataFolder = Path.Combine(basePath, DATA_FOLDER);
                    if (Directory.Exists(dataFolder))
                    {
                        Directory.Delete(dataFolder, true);
                    }
                });

                Debug.Log("[LocalStorageService] Cleared all local data");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LocalStorageService] Failed to clear all data: {ex.Message}");
                return false;
            }
        }

        #endregion

        #region Legacy Support

        public static bool SaveData(string key, string jsonData)
        {
            try
            {
                var task = SaveDataAsync(key, jsonData);
                task.Wait();
                return task.Result;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LocalStorageService] Sync save failed for key {key}: {ex.Message}");
                return false;
            }
        }

        public static string LoadData(string key)
        {
            try
            {
                var task = LoadDataAsync(key);
                task.Wait();
                return task.Result;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LocalStorageService] Sync load failed for key {key}: {ex.Message}");
                return null;
            }
        }

        #endregion
    }
}