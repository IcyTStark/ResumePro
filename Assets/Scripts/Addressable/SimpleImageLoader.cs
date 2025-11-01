using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using AddressableManagement;

public class SimpleImageLoader : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Image displayImage;
    [SerializeField] private Button loadStringButton;
    [SerializeField] private Button loadReferenceButton;
    [SerializeField] private Button downloadFeatureButton;
    [SerializeField] private Button initializeButton; // Add this for manual init

    [Header("Progress UI")]
    [SerializeField] private Slider progressBar;
    [SerializeField] private Text progressText;
    [SerializeField] private Text statusText;

    [Header("Asset Loading")]
    [SerializeField] private string imageKey = "test_image";  // String key
    [SerializeField] private AssetReferenceSprite imageReference;  // Asset Reference
    [SerializeField] private AddressableManager addressableManager;

    [Header("Feature Download")]
    [SerializeField] private string featureLabelName = "Level1";  // Feature label to download

    private AsyncOperationHandle<Sprite> currentHandle;

    private void Start()
    {
        SetupButtons();
        InitializeUI();

        // Auto-initialize if AddressableManager is set to auto-initialize
        if (addressableManager != null && !addressableManager.IsInitialized)
        {
            UpdateStatus("Waiting for AddressableManager to initialize...");
        }
        else
        {
            UpdateStatus("Ready to load assets");
        }
    }

    private void SetupButtons()
    {
        loadStringButton.onClick.AddListener(LoadImageByString);
        loadReferenceButton.onClick.AddListener(LoadImageByReference);
        downloadFeatureButton.onClick.AddListener(DownloadFeatureAssets);

        if (initializeButton != null)
            initializeButton.onClick.AddListener(ManualInitialize);
    }

    private void InitializeUI()
    {       
        // Set initial button states
        UpdateButtonStates();
    }

    private void UpdateButtonStates()
    {
        //bool isInitialized = addressableManager != null && addressableManager.IsInitialized;

        //loadStringButton.interactable = isInitialized;
        //loadReferenceButton.interactable = isInitialized;
        //downloadFeatureButton.interactable = isInitialized;

        //if (initializeButton != null)
        //    initializeButton.interactable = !isInitialized;
    }

    // Manual initialization for testing
    private void ManualInitialize()
    {
        if (addressableManager == null)
        {
            UpdateStatus("Error: AddressableManager not assigned!");
            return;
        }

        if (addressableManager.IsInitialized)
        {
            UpdateStatus("Already initialized");
            return;
        }

        UpdateStatus("Initializing AddressableManager...");
        StartCoroutine(InitializeAndWait());
    }

    private IEnumerator InitializeAndWait()
    {
        yield return addressableManager.Initialize();

        if (addressableManager.IsInitialized)
        {
            UpdateStatus("Initialization complete!");
            UpdateButtonStates();
        }
        else
        {
            UpdateStatus("Initialization failed!");
        }
    }

    // Method 1: Load using string key (through AddressableManager)
    private void LoadImageByString()
    {
        if (!CheckInitialization()) return;

        UpdateStatus($"Loading image by string key: {imageKey}");

        StartCoroutine(addressableManager.LoadAsset<Sprite>(imageKey,
            sprite =>
            {
                displayImage.sprite = sprite;
                UpdateStatus($"✅ Loaded image by string: {imageKey}");
                Debug.Log($"Loaded image by string: {imageKey}");
            },
            error =>
            {
                UpdateStatus($"❌ Failed to load image: {error}");
                Debug.LogError($"Failed to load image: {error}");

                // Show helpful error message
                if (error.Contains("InvalidKeyException"))
                {
                    Debug.LogWarning($"Asset '{imageKey}' not found. Make sure it's marked as Addressable with this exact key.");
                }
            }));
    }

    // Method 2: Load using Asset Reference (direct Addressables API)
    private void LoadImageByReference()
    {
        if (!CheckInitialization()) return;

        if (imageReference == null || !imageReference.RuntimeKeyIsValid())
        {
            UpdateStatus("❌ Image reference is not set or invalid!");
            Debug.LogError("Image reference is not set or invalid!");
            return;
        }

        UpdateStatus($"Loading image by asset reference...");
        StartCoroutine(LoadReferenceCoroutine());
    }

    private IEnumerator LoadReferenceCoroutine()
    {
        // Release previous handle if exists
        if (currentHandle.IsValid())
        {
            Addressables.Release(currentHandle);
        }

        // Load the asset reference
        currentHandle = imageReference.LoadAssetAsync<Sprite>();
        yield return currentHandle;

        if (currentHandle.Status == AsyncOperationStatus.Succeeded)
        {
            displayImage.sprite = currentHandle.Result;
            UpdateStatus($"✅ Loaded image by reference: {imageReference.AssetGUID}");
            Debug.Log($"Loaded image by reference: {imageReference.AssetGUID}");
        }
        else
        {
            UpdateStatus($"❌ Failed to load asset reference");
            Debug.LogError($"Failed to load asset reference: {currentHandle.OperationException?.Message}");
        }
    }

    // Method 3: Download Feature Assets
    private void DownloadFeatureAssets()
    {
        if (!CheckInitialization()) return;

        if (string.IsNullOrEmpty(featureLabelName))
        {
            UpdateStatus("❌ Feature label name is empty!");
            return;
        }

        if (addressableManager.IsFeatureLabelReady(featureLabelName))
        {
            UpdateStatus($"✅ {featureLabelName} already ready");
            Debug.Log($"Feature label '{featureLabelName}' already downloaded!");
            return;
        }

        // Show progress panel and disable button
        ShowProgress();
        downloadFeatureButton.interactable = false;

        StartCoroutine(addressableManager.DownloadFeatureLabel(featureLabelName,
            progress =>
            {
                // Update progress bar
                progressBar.value = progress;
                progressText.text = $"{Mathf.RoundToInt(progress * 100)}%";
                UpdateStatus($"Downloading {featureLabelName}... {Mathf.RoundToInt(progress * 100)}%");
                Debug.Log($"Download progress: {progress:P1}");
            },
            () =>
            {
                // Download complete
                UpdateStatus($"✅ {featureLabelName} downloaded successfully!");
                Debug.Log($"Feature label '{featureLabelName}' downloaded successfully!");

                downloadFeatureButton.interactable = true;
            },
            error =>
            {
                // Download failed
                UpdateStatus($"❌ Download failed: {error}");
                Debug.LogError($"Failed to download feature label: {error}");

                downloadFeatureButton.interactable = true;
            }));
    }

    private bool CheckInitialization()
    {
        if (addressableManager == null)
        {
            UpdateStatus("❌ AddressableManager not assigned!");
            Debug.LogError("AddressableManager is not assigned in inspector!");
            return false;
        }

        if (!addressableManager.IsInitialized)
        {
            UpdateStatus("❌ AddressableManager not initialized yet!");
            Debug.LogWarning("AddressableManager not initialized yet!");
            return false;
        }

        return true;
    }

    private void ShowProgress()
    {
        // Reset progress
        if (progressBar != null)
            progressBar.value = 0f;

        if (progressText != null)
            progressText.text = "0%";

        if (statusText != null)
            statusText.text = $"Downloading {featureLabelName}...";
    }

    private void UpdateStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
        Debug.Log($"[SimpleImageLoader] {message}");
    }

    // Debug helper methods
    [ContextMenu("Log System Status")]
    private void LogSystemStatus()
    {
        if (addressableManager != null)
        {
            Debug.Log($"AddressableManager Initialized: {addressableManager.IsInitialized}");
            Debug.Log($"Critical Assets Ready: {addressableManager.AreCriticalAssetsReady}");
            Debug.Log($"Feature Label '{featureLabelName}' Ready: {addressableManager.IsFeatureLabelReady(featureLabelName)}");

            addressableManager.LogSystemInfo();
        }
        else
        {
            Debug.LogError("AddressableManager is null!");
        }
    }

    [ContextMenu("Clear Display Image")]
    private void ClearDisplayImage()
    {
        if (displayImage != null)
        {
            displayImage.sprite = null;
            UpdateStatus("Display image cleared");
        }
    }

    [ContextMenu("Test Label Names")]
    private void TestLabelNames()
    {
        Debug.Log($"Current feature label name: '{featureLabelName}'");
        Debug.Log($"Current image key: '{imageKey}'");

        if (addressableManager != null)
        {
            var criticalLabels = addressableManager.GetCriticalLabels();
            var featureLabels = addressableManager.GetFeatureLabels();

            Debug.Log($"Critical labels: {string.Join(", ", criticalLabels)}");
            Debug.Log($"Feature labels: {string.Join(", ", featureLabels)}");
        }
    }

    private void OnDestroy()
    {
        // Clean up string-loaded asset
        if (!string.IsNullOrEmpty(imageKey))
        {
            addressableManager?.UnloadAsset(imageKey);
        }

        // Clean up reference-loaded asset
        if (currentHandle.IsValid())
        {
            Addressables.Release(currentHandle);
        }
    }
}