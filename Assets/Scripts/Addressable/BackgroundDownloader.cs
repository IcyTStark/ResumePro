
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using AddressableManagement;
using Utils.Signals;
using Utils.ServiceLocator;

namespace Nukebox.Games.Addressable
{
    public class BackgroundDownloader : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float startDelay = 5f; // Wait 5 seconds after scene loads
        [SerializeField] private bool logProgress = false;

        private AddressableManager addressableManager;
        private bool isDownloading = false;
        private List<string> featuresToDownload = new List<string>();
        private ISignalManager signalManager;


        private void Start()
        {
            // Find AddressableManager
            addressableManager = AddressableManager.Instance;

            if (addressableManager == null)
            {
                Debug.LogWarning("[BackgroundDownloader] AddressableManager not found");
                return;
            }

            // Check if critical assets are ready, then start
            if (addressableManager.AreCriticalAssetsReady)
            {
                StartCoroutine(StartDownloadAfterDelay());
            }
            else
            {
                // Wait for critical assets to be ready
                addressableManager.OnCriticalAssetsReady += OnCriticalAssetsReady;
            }

            signalManager ??= ServiceLocator.GetService<ISignalManager>();

        }

        private void OnCriticalAssetsReady()
        {
            StartCoroutine(StartDownloadAfterDelay());
        }

        private IEnumerator StartDownloadAfterDelay()
        {
            Debug.Log("[BackgroundDownloader] Waiting before starting feature downloads...");
            yield return new WaitForSeconds(startDelay);

            StartBackgroundDownload();
        }

        private void StartBackgroundDownload()
        {
            if (isDownloading) return;

            // Get feature labels from config
            var featureLabels = addressableManager.GetFeatureLabels();

            if (featureLabels == null || featureLabels.Count == 0)
            {
                Debug.Log("[BackgroundDownloader] No feature labels to download");
                return;
            }

            // Filter out already downloaded features
            featuresToDownload.Clear();
            foreach (string feature in featureLabels)
            {
                if (!addressableManager.IsFeatureLabelReady(feature))
                {
                    featuresToDownload.Add(feature);
                }
            }

            if (featuresToDownload.Count == 0)
            {
                Debug.Log("[BackgroundDownloader] All features already downloaded");
                return;
            }

            Debug.Log($"[BackgroundDownloader] Starting download of {featuresToDownload.Count} features: {string.Join(", ", featuresToDownload)}");

            isDownloading = true;
            StartCoroutine(DownloadFeaturesSequentially());
        }

        private IEnumerator DownloadFeaturesSequentially()
        {
            int completed = 0;
            int total = featuresToDownload.Count;

            foreach (string feature in featuresToDownload)
            {
                // Skip if already downloaded
                if (addressableManager.IsFeatureLabelReady(feature))
                {
                    completed++;
                    continue;
                }

                Debug.Log($"[BackgroundDownloader] Downloading {feature}... ({completed + 1}/{total})");

                bool downloadComplete = false;

                yield return addressableManager.DownloadFeatureLabel(feature,
                    onProgress: (progress) =>
                    {
                        if (logProgress)
                        {
                            Debug.Log($"[BackgroundDownloader] {feature}: {progress:P0}");
                        }
                    },
                    onComplete: () =>
                    {
                        downloadComplete = true;
                        completed++;
                        signalManager.SendSignal(new OnDownloadComplete(feature));
                        Debug.Log($"[BackgroundDownloader] ✅ {feature} completed ({completed}/{total})");
                    },
                    onError: (error) =>
                    {
                        downloadComplete = true;
                        completed++;
                        Debug.LogWarning($"[BackgroundDownloader] ❌ {feature} failed: {error} ({completed}/{total})");
                    });

                yield return new WaitUntil(() => downloadComplete);
                // Small delay between downloads to not overwhelm the system
                yield return new WaitForSeconds(0.1f);
            }

            isDownloading = false;
            Debug.Log($"[BackgroundDownloader] Background downloads completed! {completed}/{total} processed");
        }

        // Public methods for external control
        public bool IsDownloading()
        {
            return isDownloading;
        }

        public void ForceStartDownload()
        {
            if (!isDownloading)
            {
                StartBackgroundDownload();
            }
        }

        private void OnDestroy()
        {
            if (addressableManager != null)
            {
                addressableManager.OnCriticalAssetsReady -= OnCriticalAssetsReady;
            }
        }
    }
}

public class OnDownloadComplete
{
    public string labelKey;
    public OnDownloadComplete(string labelKey)
    {
        this.labelKey = labelKey;
    }
}
