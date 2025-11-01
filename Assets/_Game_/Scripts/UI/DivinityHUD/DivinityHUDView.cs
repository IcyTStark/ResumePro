using System;
using DG.Tweening;
using NaughtyAttributes;
using Nukebox.Games.Core;
using Nukebox.Games.Facilities.Facilities;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore.Manager;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.MissionSystem;
using Nukebox.Games.MissionSystem.Core;
using Nukebox.Games.MissionSystem.Interfaces;
using Nukebox.Games.RemoteConfig;
using Nukebox.Games.Utils;
using PrimaryMeta;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.UI.DivinityHUD
{
    public class DivinityHUDView : MonoBehaviour
    {
        #region Variables
        [SerializeField] private Slider progressionSlider;
        [SerializeField] private TextMeshProUGUI progressText;
        [SerializeField] private Button renovateButton;
        [SerializeField] private DoTweenBasicConfig progressBarConfig;

        [SerializeField] private TextMeshProUGUI divinityLevelText;

        private MissionConfig missionConfig;
        private ISignalManager signalManager;
        private MissionManager<long> MissionManagerLong;
        private DivinityMissionData actionMissionPool;

        [SerializeField] private DoPunchScaleConfig levelHighlightTweenConfig;

        private TempleUpgradeManager templeUpgradeManager;
        private int totalClaimedMissions;
        public Animator renovateAnimation;
        #endregion

        #region Methods
        private void Awake()
        {
            MissionManagerLong = GameMissionListener.Instance.MissionManagerLong;
            missionConfig = FirebaseAssetManager.Instance.GetFirebaseAsset<MissionConfig>();
            signalManager = ServiceLocator.GetService<ISignalManager>();

            MissionManagerLong.OnMissionPoolChanged += OnMissionPoolChanged;
            MissionManagerLong.OnMissionRewardClaimed += OnMissionRewardClaimed;

            if (!progressText.TryGetComponent(out renovateAnimation))
            {
                Debug.Log("[DivinityHUD] Missing animation.");
            }

            //signalManager?.AddListener<OnRenovationProgress>(UpdateSlider);

            Debug.Log("[DivinityHUD] HUD View initialized.");
        }

        private void SetRenovateButtonLogic()
        {
            var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            feedbackManager.PlayUIButtonSound();

            var gameData = SaveSystemHelper.GameData.Data;

            var isGameComplete = gameData.divinityLevel >= GameManager.MAX_DIVNITY_LEVEL && totalClaimedMissions >= actionMissionPool?.missionIds.Count;

            if (!isGameComplete)
            {
                //renovateButton.onClick.AddListener(OpenMandir);
                return;
            }

            renovateButton.onClick.AddListener(ShowCongratulationsPopup);
        }

        private void OnDestroy()
        {
            MissionManagerLong.OnMissionRewardClaimed -= OnMissionRewardClaimed;
            renovateButton.onClick.RemoveAllListeners();
            MissionManagerLong.OnMissionPoolChanged -= OnMissionPoolChanged;

            Debug.Log("[DivinityHUD] HUD View destroyed and listeners removed.");
        }

        private void OnEnable()
        {
            LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += OnLanguageChange;
        }

        private void OnDisable()
        {
            LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= OnLanguageChange;
        }

        private void OnLanguageChange()
        {
            var gameData = SaveSystemHelper.GameData.Data;
            if (gameData.divinityLevel < GameManager.MAX_DIVNITY_LEVEL)
            {
                var totalProgress = $@"{totalClaimedMissions}<font=""English"">/</font>{actionMissionPool?.missionIds.Count + 1}";

                progressText.text = totalProgress;
            }
            else
            {
                var maxString = LocalizationManager.Instance.Service.Get("Upgrade_Max", progressText);
                progressText.text = !string.IsNullOrEmpty(maxString) ? maxString : "Upgrade_Max";

                var totalProgress = $@"{totalClaimedMissions}<font=""English"">/</font>{actionMissionPool?.missionIds.Count}";

                progressText.text = totalClaimedMissions == actionMissionPool?.missionIds.Count ? maxString : totalProgress;
            }
            Debug.Log("[DivinityHUD] Language changed, texts updated.");
        }

        private void Start()
        {
            templeUpgradeManager = ServiceLocator.GetService<TempleUpgradeManager>();
            actionMissionPool = missionConfig.GetDivinityMissionData();

            SetRenovateButtonLogic();
            UpdateView(true);
            UpdateDivinityLevelText(onInitialization: true);
            Debug.Log("[DivinityHUD] Started and view initialized.");
        }

        //private void UpdateSlider(OnRenovationProgress onRenovationProgress)
        //{
        //    progressionSlider.value = onRenovationProgress.progress;
        //}

        private void UpdateView(bool updateSliderInstant = false)
        {
            var gameData = SaveSystemHelper.GameData.Data;

            totalClaimedMissions = MissionManagerLong.GetTotalClaimedMissionsInActivePool();

            if (gameData.divinityLevel < GameManager.MAX_DIVNITY_LEVEL)
            {
                progressText.text = $@"{totalClaimedMissions}<font=""English"">/</font>{actionMissionPool?.missionIds.Count + 1}"; //+1 For Renovation Mission (Faking it) Hack
            }
            else
            {
                progressText.text = $@"{totalClaimedMissions}<font=""English"">/</font>{actionMissionPool?.missionIds.Count}";
            }
            Debug.Log($"[DivinityHUD] Updated progress text: {progressText.text}");
            UpdateSlider(totalClaimedMissions, actionMissionPool.missionIds.Count + 1, updateSliderInstant);

            if (totalClaimedMissions == actionMissionPool?.missionIds.Count)
            {
                if (gameData.divinityLevel < GameManager.MAX_DIVNITY_LEVEL)
                {
                    //progressText.text = LocalizationManager.Instance.Service.Get("Renovation_renovate", progressText);
                    //if (renovateAnimation)
                    //    renovateAnimation.SetBool("CTA", true);
                    PlayFTUEAsync();
                }
                else
                {
                    SetHudTextToMax();
                    UpdateSlider(totalClaimedMissions, actionMissionPool.missionIds.Count, updateSliderInstant);
                    ChangeBtnOnClickToShowGameComplete();
                }

                Debug.Log("[DivinityHUD] All missions completed, ready for renovation.");
            }
            else
            {
                //if (renovateAnimation)
                //    renovateAnimation.SetBool("CTA", false);
            }
        }

        private void ChangeBtnOnClickToShowGameComplete()
        {
            renovateButton.onClick.RemoveAllListeners();
            renovateButton.onClick.AddListener(ShowCongratulationsPopup);
        }

        [Button]
        private void ShowCongratulationsPopup()
        {
            var signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager.SendSignal(new OpenGameOverUISignal());
        }

        private void SetHudTextToMax()
        {
            var maxString = LocalizationManager.Instance.Service.Get("Upgrade_Max", progressText);
            if (!string.IsNullOrEmpty(maxString))
            {
                progressText.text = maxString;
            }
            else
            {
                progressText.text = "Max";
            }
        }

        private async System.Threading.Tasks.Task PlayFTUEAsync()
        {
            var _ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            var gameData = SaveSystemHelper.GameData.Data;

            int sequenceNumber = gameData.divinityLevel >= 1 ? 11 + gameData.divinityLevel : 7;
            sequenceNumber = Mathf.Clamp(sequenceNumber, 7, 19);
            string sequence = $"sequence{sequenceNumber}";

            await _ftueManager.StartSequenceAsync(sequence);
        }

        private void OnMissionPoolChanged()
        {
            actionMissionPool = missionConfig.GetDivinityMissionData();
            UpdateView();

            UpdateDivinityLevelText();
            Debug.Log("[DivinityHUD] Mission pool changed. View updated.");

        }


        private void OnMissionRewardClaimed(IMission<long> mission)
        {
            UpdateView();
            Debug.Log($"[DivinityHUD] Mission reward claimed for mission: {mission.Name} (ID: {mission.Id}).");
        }

        [NaughtyAttributes.Button("Test DoTween Config")]
        private void UpdateDivinityLevelText(bool onInitialization = false)
        {
            var gameData = SaveSystemHelper.GameData.Data;
            divinityLevelText.text = gameData.divinityLevel.ToString();

            Debug.Log($"[DivinityHUD] Updated divinity level: {divinityLevelText.text}");

            if (!onInitialization)
            {
                divinityLevelText.transform
                        .DOPunchScale(levelHighlightTweenConfig.PunchSettings, levelHighlightTweenConfig.Duration, levelHighlightTweenConfig.Vibrato, levelHighlightTweenConfig.Elasticity)
                        .SetEase(levelHighlightTweenConfig.EaseType);
                Debug.Log("[DivinityHUD] Applied punch scale animation on divinity level text.");
            }
        }

        private void UpdateSlider(int currentProgress, int target, bool instant = false)
        {
            if (!progressionSlider || target <= 0) return;

            float targetValue = Mathf.Clamp01((float)currentProgress / target);

            if (instant)
            {
                progressionSlider.value = targetValue;
                Debug.Log("[DivinityHUD] Set slider value instantly.");
            }
            else
            {
                progressionSlider.DOValue(targetValue, progressBarConfig.Duration)
                    .SetEase(progressBarConfig.EaseType);
                Debug.Log("[DivinityHUD] Animated slider value change.");
            }
        }

        private void OpenMandir()
        {
            if (totalClaimedMissions == actionMissionPool?.missionIds.Count)
            {
                var camera = ServiceLocator.GetService<CameraMovement>();

                var temple = ServiceLocator.GetService<Temple>();

                camera.PanCameraToTargetDestination(
                    target: temple.transform,
                    zoomLevel: temple.FacilityPrefabsBasedOnFacing.FacilityZoomLevel,
                    shouldLockCamera: true,
                    callback: () => signalManager.SendSignal<OpenMandirUpgradeUISignal>()
                    );
                Debug.Log("[DivinityHUD] Renovation button clicked, opening Mandir upgrade UI.");
            }
        }
        #endregion
    }
}
