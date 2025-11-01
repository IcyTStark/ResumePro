using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace AddressableManagement
{
    public class DownloadManager : IDownloadManager
    {
        private const string LOG_TAG = "[ADDRESSABLES]";

        private HashSet<string> downloadedLabels = new HashSet<string>();
        private Dictionary<string, AsyncOperationHandle> activeDownloads = new Dictionary<string, AsyncOperationHandle>();
        private AddressableConfig config;

        public void Initialize(AddressableConfig configData)
        {
            config = configData;
        }

        public IEnumerator DownloadLabels(List<string> labels,
            Action<string, float> onProgress,
            Action onComplete,
            Action<string> onError)
        {
            if (labels == null || labels.Count == 0)
            {
                onError?.Invoke("Labels list is null or empty");
                yield break;
            }

            Debug.Log($"{LOG_TAG} [DOWNLOAD] Starting download of {labels.Count} labels");

            int completedLabels = 0;
            bool hasError = false;
            string errorMessage = "";

            foreach (string label in labels)
            {
                if (hasError) break;

                yield return DownloadLabel(label,
                    progress => onProgress?.Invoke(label, progress),
                    () =>
                    {
                        completedLabels++;
                        Debug.Log($"{LOG_TAG} [DOWNLOAD] ✅ '{label}' completed ({completedLabels}/{labels.Count})");
                    },
                    error =>
                    {
                        hasError = true;
                        errorMessage = $"Failed to download label '{label}': {error}";
                    });
            }

            if (hasError)
            {
                onError?.Invoke(errorMessage);
            }
            else
            {
                Debug.Log($"{LOG_TAG} [DOWNLOAD] ✅ All {labels.Count} labels downloaded successfully");
                onComplete?.Invoke();
            }
        }

        public IEnumerator DownloadLabel(string label,
            Action<float> onProgress,
            Action onComplete,
            Action<string> onError)
        {
            if (string.IsNullOrEmpty(label))
            {
                onError?.Invoke("Label cannot be null or empty");
                yield break;
            }

            if (IsLabelDownloaded(label))
            {
                Debug.Log($"{LOG_TAG} [DOWNLOAD] '{label}' already downloaded");
                onProgress?.Invoke(1.0f);
                onComplete?.Invoke();
                yield break;
            }

            Debug.Log($"{LOG_TAG} [DOWNLOAD] Downloading label: '{label}'");

            // Check download size first
            var sizeOp = Addressables.GetDownloadSizeAsync(label);
            yield return sizeOp;

            if (sizeOp.Status != AsyncOperationStatus.Succeeded)
            {
                string error = $"Failed to get download size for label '{label}': {sizeOp.OperationException?.Message}";
                Debug.LogError($"{LOG_TAG} [DOWNLOAD] {error}");
                onError?.Invoke(error);
                Addressables.Release(sizeOp);
                yield break;
            }

            long downloadSize = sizeOp.Result;
            Addressables.Release(sizeOp);

            if (downloadSize == 0)
            {
                Debug.Log($"{LOG_TAG} [DOWNLOAD] '{label}' already cached or empty");
                downloadedLabels.Add(label);
                onProgress?.Invoke(1.0f);
                onComplete?.Invoke();
                yield break;
            }

            Debug.Log($"{LOG_TAG} [DOWNLOAD] '{label}' size: {downloadSize / (1024 * 1024):F2} MB");

            // Start download
            var downloadOp = Addressables.DownloadDependenciesAsync(label);
            activeDownloads[label] = downloadOp;

            // Track progress
            yield return TrackDownloadProgress(downloadOp, onProgress);

            activeDownloads.Remove(label);

            if (downloadOp.Status == AsyncOperationStatus.Succeeded)
            {
                downloadedLabels.Add(label);
                onProgress?.Invoke(1.0f);
                onComplete?.Invoke();
                Debug.Log($"{LOG_TAG} [DOWNLOAD] ✅ '{label}' downloaded successfully");
            }
            else
            {
                string error = $"Download failed for label '{label}': {downloadOp.OperationException?.Message}";
                Debug.LogError($"{LOG_TAG} [DOWNLOAD] {error}");
                onError?.Invoke(error);
            }

            Addressables.Release(downloadOp);
        }

        public bool IsLabelDownloaded(string label)
        {
            return !string.IsNullOrEmpty(label) && downloadedLabels.Contains(label);
        }

        public IEnumerator IsLabelCached(string label, System.Action<bool> onResult)
        {
            if (string.IsNullOrEmpty(label))
            {
                onResult?.Invoke(false);
                yield break;
            }

            // Check session tracking first
            if (downloadedLabels.Contains(label))
            {
                onResult?.Invoke(true);
                yield break;
            }

            // Check actual Unity cache
            var sizeOp = Addressables.GetDownloadSizeAsync(label);
            yield return sizeOp;

            bool isCached = false;
            if (sizeOp.Status == AsyncOperationStatus.Succeeded)
            {
                isCached = sizeOp.Result == 0;

                if (isCached)
                {
                    downloadedLabels.Add(label);
                }
            }

            Addressables.Release(sizeOp);
            onResult?.Invoke(isCached);
        }

        public void ClearDownloadCache()
        {
            Debug.Log($"{LOG_TAG} [DOWNLOAD] Clearing download cache");

            // Cancel active downloads
            foreach (var kvp in activeDownloads.ToList())
            {
                if (kvp.Value.IsValid())
                {
                    Addressables.Release(kvp.Value);
                }
            }
            activeDownloads.Clear();

            // Clear tracking
            downloadedLabels.Clear();
        }

        private IEnumerator TrackDownloadProgress(AsyncOperationHandle downloadOp, Action<float> onProgress)
        {
            float lastReportedProgress = 0f;

            while (!downloadOp.IsDone)
            {
                float currentProgress = downloadOp.PercentComplete;

                if (currentProgress != lastReportedProgress)
                {
                    onProgress?.Invoke(currentProgress);
                    lastReportedProgress = currentProgress;
                }

                yield return new WaitForSeconds(config.progressUpdateInterval);
            }

            onProgress?.Invoke(downloadOp.PercentComplete);
        }

        public long GetDownloadSize(string label)
        {
            var sizeOp = Addressables.GetDownloadSizeAsync(label);

            while (!sizeOp.IsDone)
            {
                // Wait for completion
            }

            long size = sizeOp.Status == AsyncOperationStatus.Succeeded ? sizeOp.Result : 0;
            Addressables.Release(sizeOp);

            return size;
        }

        public List<string> GetDownloadedLabels()
        {
            return new List<string>(downloadedLabels);
        }

        public bool HasActiveDownloads()
        {
            return activeDownloads.Count > 0;
        }

        public void LogDownloadInfo()
        {
            Debug.Log($"{LOG_TAG} [DOWNLOAD] Labels: {downloadedLabels.Count} | Active: {activeDownloads.Count}");
        }

        private void OnDestroy()
        {
            ClearDownloadCache();
        }
    }
}