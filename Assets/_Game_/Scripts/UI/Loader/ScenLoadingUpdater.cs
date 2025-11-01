using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;
using TMPro;
using Nukebox.Games.CustomYieldInstructions;

namespace Nukebox.Games.SceneManagers
{
    /// <summary>
    /// Enhanced scene loading updater that works with PlayFab splash screen controller
    /// </summary>
    public class ScenLoadingUpdater : MonoBehaviour
    {
        [Header("UI Components")]
        [SerializeField] private Image fillImage;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private TextMeshProUGUI progressText;
        [SerializeField] private GameObject loadingIndicator;

        [Header("Loading Configuration")]
        [SerializeField] private List<LoadStepData> loadStepCounter = new();
        [SerializeField] private string sceneName = "MainMenu";
        [SerializeField] private bool enableProgressAnimation = true;
        [SerializeField] private float animationSpeed = 2f;

        [Header("Status Messages")]
        [SerializeField]
        private List<StatusMessage> statusMessages = new List<StatusMessage>();

        // Internal state
        private float stepValue;
        private ISignalManager signalManager;
        private PlayfabSplashScreenUpdater splashController;
        private float targetProgress = 0f;
        private float currentProgress = 0f;
        private bool isAnimating = false;

        #region Unity Lifecycle

        private void Awake()
        {
            InitializeUI();
            InitializeSignalManager();
        }

        private void Start()
        {
            CalculateStep();
            FindSplashController();
        }

        private void Update()
        {
            if (enableProgressAnimation && isAnimating)
            {
                AnimateProgressBar();
            }
        }

        private void OnDestroy()
        {
            CleanupSignalManager();
        }

        #endregion

        #region Initialization

        private void InitializeUI()
        {
            if (fillImage != null)
            {
                fillImage.fillAmount = 0f;
            }

            if (statusText != null)
            {
                statusText.text = "Initializing...";
            }

            if (progressText != null)
            {
                progressText.text = "0%";
            }

            if (loadingIndicator != null)
            {
                loadingIndicator.SetActive(true);
            }
        }

        private void InitializeSignalManager()
        {
            signalManager = ServiceLocator.GetService<ISignalManager>();
            if (signalManager != null)
            {
                signalManager.AddListener<LoadStepCompleteSignal>(OnStepComplete);
            }
            else
            {
                Debug.LogError("[ScenLoadingUpdater] Signal manager not found in ServiceLocator!");
            }
        }

        private void FindSplashController()
        {
            splashController = FindFirstObjectByType<PlayfabSplashScreenUpdater>();
            if (splashController != null)
            {
                splashController.OnLoadingFailed += OnLoadingFailed;
            }
        }

        private void CleanupSignalManager()
        {
            if (signalManager != null)
            {
                signalManager.RemoveListener<LoadStepCompleteSignal>(OnStepComplete);
            }

            if (splashController != null)
            {
                splashController.OnLoadingFailed -= OnLoadingFailed;
            }
        }

        #endregion

        #region Progress Calculation

        public void CalculateStep()
        {
            if (loadStepCounter.Count > 0)
            {
                stepValue = 1f / loadStepCounter.Count;
            }
            else
            {
                stepValue = 0.2f; // Default fallback
            }
        }

        private void OnStepComplete(LoadStepCompleteSignal signalData)
        {
            Debug.Log($"[ScenLoadingUpdater] Received step complete signal: {signalData.stepKey}");

            // Update status text if we have a matching message
            UpdateStatusText(signalData.stepKey);

            // Handle main loading steps
            var mainStep = loadStepCounter.Find(x => x.loadStepKey == signalData.stepKey);
            if (mainStep != null)
            {
                mainStep.isComplete = true;
                var stepsCompleted = loadStepCounter.Count(x => x.isComplete == true);
                var newProgressValue = stepsCompleted * stepValue;
                UpdateProgress(newProgressValue);
            }
            //else
            //{
            //    // Handle dynamic status updates from PlayFab
            //    HandleDynamicStatusUpdate(signalData.stepKey);
            //}
        }

        private void UpdateStatusText(string stepKey)
        {
            if (statusText == null) return;

            var statusMessage = statusMessages.Find(x => x.stepKey == stepKey);
            if (statusMessage != null)
            {
                statusText.text = statusMessage.message;
            }
            else
            {
                // Handle dynamic status messages
                var dynamicMessage = GetDynamicStatusMessage(stepKey);
                if (!string.IsNullOrEmpty(dynamicMessage))
                {
                    statusText.text = dynamicMessage;
                }
            }
        }

        private string GetDynamicStatusMessage(string stepKey)
        {
            return stepKey switch
            {
                "connecting_playfab" => "Connecting to PlayFab...",
                "authenticating" => "Authenticating...",
                "authentication_success" => "Authentication successful!",
                "authentication_failed_offline" => "Proceeding offline...",
                "loading_cloud_data" => "Loading data from cloud...",
                "loading_local_data" => "Loading local data...",
                "syncing_progress" => "Syncing progress...",
                "finalizing" => "Finalizing...",
                "ready" => "Ready!",
                "complete" => "Complete!",
                _ when stepKey.StartsWith("connection_") => GetConnectionMessage(stepKey),
                _ when stepKey.StartsWith("chunk_loaded_") => "Loading player data...",
                _ => null
            };
        }

        private string GetConnectionMessage(string stepKey)
        {
            return stepKey switch
            {
                "connection_connecting" => "Connecting...",
                "connection_connected" => "Connected!",
                "connection_failed" => "Connection failed",
                "connection_disconnected" => "Disconnected",
                _ => "Connecting..."
            };
        }

        private void HandleDynamicStatusUpdate(string stepKey)
        {
            // For dynamic updates, slightly advance progress to show activity
            if (!stepKey.StartsWith("status_update_") &&
                !stepKey.StartsWith("chunk_loaded_") &&
                !stepKey.StartsWith("connection_"))
                return;

            var currentStepsCompleted = loadStepCounter.Count(x => x.isComplete);
            if (currentStepsCompleted < loadStepCounter.Count)
            {
                // Add small progress increments for activity feedback
                var baseProgress = currentStepsCompleted * stepValue;
                var activityProgress = baseProgress + (stepValue * 0.1f); // 10% of next step
                UpdateProgress(activityProgress);
            }
        }

        #endregion

        #region UI Updates

        private void UpdateProgress(float newProgressValue)
        {
            targetProgress = Mathf.Clamp01(newProgressValue);

            if (enableProgressAnimation)
            {
                isAnimating = true;
            }
            else
            {
                SetProgressImmediate(targetProgress);
            }
        }

        private void AnimateProgressBar()
        {
            currentProgress = Mathf.MoveTowards(currentProgress, targetProgress, animationSpeed * Time.deltaTime);
            SetProgressImmediate(currentProgress);

            if (currentProgress >= targetProgress)
            {
                isAnimating = false;

                // Check if we should complete loading
                if (currentProgress >= 1f)
                {
                    StartCoroutine(LoadNewScene());
                }
            }
        }

        private void SetProgressImmediate(float progress)
        {
            if (fillImage != null)
            {
                fillImage.fillAmount = progress;
            }

            if (progressText != null)
            {
                progressText.text = $"{Mathf.RoundToInt(progress * 100)}%";
            }
        }

        private void UpdateFill(float newProgressValue)
        {
            UpdateProgress(newProgressValue);
        }

        #endregion

        #region Scene Loading

        private IEnumerator LoadNewScene()
        {
            Debug.Log("[ScenLoadingUpdater] Loading complete, transitioning to next scene");

            // Ensure progress reaches 100%
            SetProgressImmediate(1.0f);

            if (statusText != null)
            {
                statusText.text = "Complete!";
            }

            yield return YieldInstructionPool.WaitForSecondsPooled(0.5f);

            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError("[ScenLoadingUpdater] Scene name cannot be null or empty");
                yield break;
            }

            // Load the scene
            SceneManager.LoadSceneAsync(sceneName);
        }

        #endregion

        #region Error Handling

        private void OnLoadingFailed(string errorMessage)
        {
            Debug.LogError($"[ScenLoadingUpdater] Loading failed: {errorMessage}");

            if (statusText != null)
            {
                statusText.text = $"Error: {errorMessage}";
            }

            if (loadingIndicator != null)
            {
                loadingIndicator.SetActive(false);
            }
        }

        private void OnRetryClicked()
        {
            Debug.Log("[ScenLoadingUpdater] Retry button clicked");

            // Reset UI
            ResetUI();

            // Tell splash controller to retry
            if (splashController != null)
            {
                splashController.RetryLoading();
            }
        }

        private void OnOfflineClicked()
        {
            Debug.Log("[ScenLoadingUpdater] Offline button clicked");

            // Tell splash controller to proceed offline
            if (splashController != null)
            {
                //splashController.ProceedOffline();
            }
            else
            {
                // Fallback: proceed directly
                StartCoroutine(LoadNewScene());
            }
        }

        private void ResetUI()
        {
            // Reset progress
            currentProgress = 0f;
            targetProgress = 0f;
            SetProgressImmediate(0f);

            // Reset status
            if (statusText != null)
            {
                statusText.text = "Initializing...";
            }

            // Reset loading steps
            foreach (var step in loadStepCounter)
            {
                step.isComplete = false;
            }

            // Show loading indicator
            if (loadingIndicator != null)
            {
                loadingIndicator.SetActive(true);
            }

            isAnimating = false;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Manually add a load step (for dynamic loading requirements)
        /// </summary>
        public void AddLoadStep(string stepKey, string displayMessage = null)
        {
            if (loadStepCounter.Find(x => x.loadStepKey == stepKey) == null)
            {
                loadStepCounter.Add(new LoadStepData { loadStepKey = stepKey, isComplete = false });

                if (!string.IsNullOrEmpty(displayMessage))
                {
                    statusMessages.Add(new StatusMessage { stepKey = stepKey, message = displayMessage });
                }

                CalculateStep(); // Recalculate step values
                Debug.Log($"[ScenLoadingUpdater] Added load step: {stepKey}");
            }
        }

        /// <summary>
        /// Manually complete a load step (for external systems)
        /// </summary>
        public void CompleteLoadStep(string stepKey)
        {
            var step = loadStepCounter.Find(x => x.loadStepKey == stepKey);
            if (step != null && !step.isComplete)
            {
                step.isComplete = true;
                var stepsCompleted = loadStepCounter.Count(x => x.isComplete);
                var newProgressValue = stepsCompleted * stepValue;
                UpdateProgress(newProgressValue);

                Debug.Log($"[ScenLoadingUpdater] Manually completed step: {stepKey}");
            }
        }

        /// <summary>
        /// Get current loading progress (0-1)
        /// </summary>
        public float GetCurrentProgress()
        {
            return currentProgress;
        }

        /// <summary>
        /// Get loading status information
        /// </summary>
        public LoadingProgressInfo GetLoadingInfo()
        {
            var completedSteps = loadStepCounter.Count(x => x.isComplete);
            return new LoadingProgressInfo
            {
                Progress = currentProgress,
                CompletedSteps = completedSteps,
                TotalSteps = loadStepCounter.Count,
                CurrentStatus = statusText?.text ?? "Unknown",
                IsComplete = currentProgress >= 1.0f
            };
        }

       
        #endregion
    }

    #region Supporting Classes

    /// <summary>
    /// Status message mapping for load steps
    /// </summary>
    [Serializable]
    public class StatusMessage
    {
        public string stepKey;
        public string message;
    }

    /// <summary>
    /// Loading progress information
    /// </summary>
    public class LoadingProgressInfo
    {
        public float Progress { get; set; }
        public int CompletedSteps { get; set; }
        public int TotalSteps { get; set; }
        public string CurrentStatus { get; set; }
        public bool IsComplete { get; set; }
    }

    #endregion
}