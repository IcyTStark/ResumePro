using PrimaryMeta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.MissionSystem.UI
{
    public class MissionProgressView : MonoBehaviour
    {
        #region Variables
        [Header("Progress UI References")]
        [SerializeField] private GameObject progressContainer;
        [SerializeField] private Slider missionProgressSlider;
        [SerializeField] private TextMeshProUGUI progressPercentageText;
        [SerializeField] private TextMeshProUGUI progressDescriptionText;

        [Header("Completion UI References")]
        [SerializeField] private GameObject completionContainer;
        [SerializeField] private GameObject completionTextObject;
        [SerializeField] private Button goToMandirButton;
        [SerializeField] private TextMeshProUGUI completionText;

        private ISignalManager signalManager;
        private TempleUpgradeManager templeUpgradeManager;

        private const int PERCENTAGE_MULTIPLIER = 100;
        #endregion

        #region Methods
        private void Awake()
        {
            signalManager = ServiceLocator.GetService<ISignalManager>();
            templeUpgradeManager = ServiceLocator.GetService<TempleUpgradeManager>();

            SetupButtonListeners();
        }

        private void OnEnable()
        {
            signalManager?.AddListener<OnMissionDataUpdatedSignal>(UpdateMissionProgress);
            signalManager?.AddListener<OnMissionCompleteSignal>(UpdateMissionProgress);

            UpdateMissionProgress((OnMissionDataUpdatedSignal)null);
        }

        private void OnDisable()
        {
            signalManager?.RemoveListener<OnMissionDataUpdatedSignal>(UpdateMissionProgress);
            signalManager?.RemoveListener<OnMissionCompleteSignal>(UpdateMissionProgress);
        }

        private void SetupButtonListeners()
        {
            goToMandirButton?.onClick.AddListener(() =>
            {
                OnGoToMandirClicked();
            });
        }

        private void UpdateMissionProgress(OnMissionDataUpdatedSignal signal)
        {
            if (templeUpgradeManager == null)
            {
                Debug.LogWarning("[MissionProgressUIHandler] TempleUpgradeManager is null");
                return;
            }

            int completedMissions = templeUpgradeManager.GetClaimedMissionCount();
            int totalMissions = templeUpgradeManager.GetTotalMissionCount();

            float progressPercentage = totalMissions > 0 ? completedMissions / (float)totalMissions : 0f;
            bool allMissionsCompleted = completedMissions >= totalMissions && totalMissions > 0;

            UpdateProgressUI(progressPercentage, completedMissions, totalMissions);
            UpdateCompletionUI(allMissionsCompleted);
        }

        private void UpdateMissionProgress(OnMissionCompleteSignal signal)
        {
            UpdateMissionProgress((OnMissionDataUpdatedSignal)null);
        }

        private void UpdateProgressUI(float progressPercentage, int completedMissions, int totalMissions)
        {
            if (missionProgressSlider != null)
            {
                missionProgressSlider.value = progressPercentage;
            }

            if (progressPercentageText != null)
            {
                progressPercentageText.text = $"{Mathf.RoundToInt(progressPercentage * PERCENTAGE_MULTIPLIER)}%";
            }

            //if (progressDescriptionText != null)
            //{
            //    progressDescriptionText.text = $"Complete duties to renovate the temple and bring glory to Sanatan Dharm! ({completedMissions}/{totalMissions})";
            //}

            // Show/hide progress container based on completion status
            bool showProgress = completedMissions < totalMissions;
            progressContainer?.SetActive(showProgress);
        }

        private void UpdateCompletionUI(bool allMissionsCompleted)
        {
            completionContainer?.SetActive(allMissionsCompleted);
            completionTextObject.SetActive(allMissionsCompleted);
        }

        private void OnGoToMandirClicked()
        {
            var mandirDutiesPopup = GetComponent<MandirDutiesPopupView>();
            if (!mandirDutiesPopup)
                return;

            mandirDutiesPopup.ClosePopup();

            
            var camera = ServiceLocator.GetService<CameraMovement>();

            var temple = ServiceLocator.GetService<Temple>();

            camera.PanCameraToTargetDestination(
                target: temple.transform,
                zoomLevel: temple.FacilityPrefabsBasedOnFacing.FacilityZoomLevel,
                shouldLockCamera: false,
                callback: () => signalManager.SendSignal<OpenMandirUpgradeUISignal>()
                );
        }

        // Public method to manually refresh the UI
        public void RefreshUI()
        {
            UpdateMissionProgress((OnMissionDataUpdatedSignal)null);
        }

        // Public method to set up the UI when opened
        public void InitializeUI()
        {
            if (templeUpgradeManager == null)
            {
                templeUpgradeManager = ServiceLocator.GetService<TempleUpgradeManager>();
            }

            UpdateMissionProgress((OnMissionDataUpdatedSignal)null);
        }
        #endregion
    }
}
