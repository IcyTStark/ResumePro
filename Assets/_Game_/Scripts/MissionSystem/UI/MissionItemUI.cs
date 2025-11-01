using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Nukebox.Games.MissionSystem.Interfaces;
using Nukebox.Games.MissionSystem.Core;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;
using Utils.Signals;
using Utils.ServiceLocator;
using Nukebox.Games.FTUE.Controller;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Actions;
using System.Linq;
using System;
using PrimaryMeta;
using System.Collections;
using Nukebox.Games.Core;
using Nukebox.Games.Mission.Manager;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Feature.SaadhuRudraModule.Data;
using Nukebox.Games.Utils;
using System.Threading.Tasks;
using Nukebox.Games.CustomYieldInstructions;

namespace Nukebox.Games.MissionSystem.UI
{
    public class MissionItemUI : MonoBehaviour
    {
        private const string CardAnimatorParameter = "Highlight";

        [Header("New UI Elements")]
        [SerializeField] public Button tasksIconButton;
        [SerializeField] public GameObject alertIndicator;

        [Header("Component References: ")]
        [SerializeField] private TextMeshProUGUI progressText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private GameObject completedEffect;
        [SerializeField] public GameObject claimTickGameObject;
        [SerializeField] public Button claimReward;
        [SerializeField] private Animator animator;
        [SerializeField] private bool isDebugCompletion = false;

        private IMission<long> mission;
        private MissionManager<long> missionManagerLong;
        private GameObject missionCompleteSpawnedEffect;
        private ISignalManager signalManager;
        private OnMissionCompleteSignal missionCompletedSignal;
        private Button button;
        private FacilityPlacementManager facilityPlacementManager;

        public bool isMissionEnabled;

        private string[] keywordsForBoosterMissions = new[]
        {
            "Aarti",
            "Bhajan",
            "VIP Darshan"
        };

        private string[] keywordsForPunyaMissions = new[]
        {
            "Earn Punya"
        };

        private string[] keywordsForDevoteesMissions = new[]
        {
            "Serve Devotees"
        };

        private string[] keywordsForDonationMissions = new[]
        {
            "Donation"
        };

        private static float lastMissionClaimTime = -10f;
        private DonationBoxUnlockUI donationBoxUnlockUI;
        private static readonly string[] missionIdsRequiringDelay = { "7897", "4855" };


        public IMission<long> Mission => mission;
        public bool IsCompleted { get; private set; } = false;
        public bool Available { get; private set; } = true;

        private void Awake()
        {
            TryGetComponent(out button);
            button.onClick.AddListener(OnCardClicked);
        }

        private void OnEnable()
        {
            LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += UpdateAllText;
            isDebugCompletion = false;
        }

        private void OnDisable()
        {
            LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= UpdateAllText;
        }

        private void Start()
        {
            claimReward.onClick.AddListener(OnClaimRewardButtonClicked);
            if (tasksIconButton)
                tasksIconButton.onClick.AddListener(OnTasksIconClicked);
        }

        private void OnTasksIconClicked()
        {
            // Open Mandir Duties popup
            signalManager?.SendSignal<OpenMandirDutiesSignal>(null);
        }

        private IEnumerator ResetDebugFlagNextFrame()
        {
            yield return new WaitForEndOfFrame();
            isDebugCompletion = false;
        }

        private void OnCardClicked()
        {
#if SANDBOX_BUILD || UNITY_EDITOR
            if (DebugMenu.skipMissionOnClick && !IsCompleted)
            {
                isDebugCompletion = true;
                GameMissionListener.Instance.MissionManagerLong.ForceCompleteSpecificMission(mission);
                StartCoroutine(ResetDebugFlagNextFrame());
                return;
            }

            if (DebugGameModifiers.skipMissionOnClick && !IsCompleted)
            {
                isDebugCompletion = true;
                GameMissionListener.Instance.MissionManagerLong.ForceCompleteSpecificMission(mission);
                StartCoroutine(ResetDebugFlagNextFrame());
                return;
            }
#endif
            var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();

            var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;

            if (ftueManager.IsRunning && divinityLevel > 0)
                return;

            signalManager?.SendSignal(new CloseRathyatraBottomHUDSignal());

            if (mission != null && !mission.IsCompleted)
            {
                facilityPlacementManager ??= FindFirstObjectByType<FacilityPlacementManager>();
                var missionConfig = GameMissionListener.Instance.MissionConfig;

                var mission = missionConfig.Missions.Find(m => m.Id == this.mission.Id);

                if (!string.IsNullOrEmpty(mission.facilityType))
                {
                    if (System.Enum.TryParse(mission.facilityType, out FacilityTypes facilityType))
                    {
                        var ganeshaTemple = ServiceLocator.GetService<GaneshaTemple>();
                        var temple = ServiceLocator.GetService<Temple>();

                        var facilityButtons = facilityPlacementManager.GetDynamicFacilityMapping().GetFacilityUnlockButtons();
                        var facilityButton = facilityButtons.Find(x => x.FacilityType == facilityType);

                        GameObject facilityObject = facilityType switch
                        {
                            FacilityTypes.GANESHTEMPLE => ganeshaTemple.gameObject,
                            FacilityTypes.TEMPLE => temple.gameObject,
                            _ => facilityButton?.gameObject
                        };

                        if (facilityObject != null)
                        {
                            var camera = ServiceLocator.GetService<PrimaryMeta.CameraMovement>();

                            var facilityManager = ServiceLocator.GetService<FacilityManager>();
                            var availableFacility = facilityManager?.AvailableFacilities?.FirstOrDefault(x => x.FacilityType == facilityType && x.FacilityInstanceCount == (mission.facilityInstance + 1)) ?? null;

                            var zoomLevel = 0f;

                            if (availableFacility != null)
                            {
                                zoomLevel = availableFacility.FacilityPrefabsBasedOnFacing.FacilityZoomLevel;
                            }
                            else
                            {
                                zoomLevel = 15;
                            }

                            camera.PanCameraToTargetDestination(availableFacility ? availableFacility.transform : facilityObject.transform, zoomLevel, true, () =>
                            {
                                if (availableFacility != null)
                                {
                                    if (availableFacility is Karthikeya || availableFacility is Temple)
                                    {
                                        camera.HandleCameraLockState(false);
                                        return;
                                    }

                                    signalManager?.SendSignal(new OpenFacilityUpgradeUISignal
                                    {
                                        facilityToUpgrade = availableFacility
                                    });
                                }
                                else
                                {
                                    if (facilityObject.TryGetComponent<GaneshaTemple>(out _))
                                    {
                                        signalManager?.SendSignal(new OnGaneshaFacilityClickedSignal());
                                        return;
                                    }
                                }

                                FTUEIdentifier fTUEIdentifier = null;
                                if (availableFacility == null)
                                {
                                    fTUEIdentifier = facilityObject.AddComponent<FTUEIdentifier>();
                                    fTUEIdentifier.ElementId = "UnlockFacility";
                                }

                                MissionFingerTapController.Instance.ShowFingerTapForMission(this.mission);

                                if (fTUEIdentifier != null)
                                {
                                    StaticCoroutineScheduler.StaticCoroutineScheduler.Schedule(() =>
                                    {
                                        Destroy(fTUEIdentifier);
                                    }, 2f);
                                }

                                signalManager.SendSignal<EnablePanZoomSignal>();
                            });
                        }
                        else
                        {
                            Debug.LogWarning($"Facility object not found for type: {facilityType}");
                            MissionFingerTapController.Instance.ShowFingerTapForMission(this.mission);
                        }
                    }
                }
                else
                {
                    MissionFingerTapController.Instance.ShowFingerTapForMission(this.mission);
                }

                if (ContainsAnyKeyword(mission.Name, keywordsForBoosterMissions))
                {
                    var camera = ServiceLocator.GetService<CameraMovement>();

                    var temple = ServiceLocator.GetService<Temple>();

                    camera.PanCameraToTargetDestination(
                        target: temple.transform,
                        zoomLevel: temple.FacilityPrefabsBasedOnFacing.FacilityZoomLevel,
                        shouldLockCamera: true,
                        callback: () => signalManager.SendSignal<OpenSaadhuRudraPopupSignal>()
                        );
                }

                if (ContainsAnyKeyword(mission.Name, keywordsForPunyaMissions))
                {
                    signalManager.SendSignal<ShowPunyaInfoSignal>(null);
                }

                if (ContainsAnyKeyword(mission.Name, keywordsForDevoteesMissions))
                {
                    signalManager.SendSignal<ShowDevoteeSpawnInfoSignal>(null);
                }

                if (ContainsAnyKeyword(mission.Name, keywordsForDonationMissions))
                {
                    var camera = ServiceLocator.GetService<CameraMovement>();

                    var donationBox = DonationBoxUnlockUI.Instance.IconImage;

                    camera.PanCameraToTargetDestination(
                        target: donationBox.transform,
                        zoomLevel: 20,
                        shouldLockCamera: false,
                        callback: () =>
                        {
                            donationBoxUnlockUI ??= FindFirstObjectByType<DonationBoxUnlockUI>();
                            FTUEIdentifier fTUEIdentifier = null;
                            if (donationBoxUnlockUI != null)
                            {
                                fTUEIdentifier = donationBoxUnlockUI.gameObject.AddComponent<FTUEIdentifier>();
                                fTUEIdentifier.ElementId = "UnlockFacility";
                            }

                            var signalManager = ServiceLocator.GetService<ISignalManager>();

                            if (signalManager != null)
                            {
                                OpenDonationBoxUISignal signal = new OpenDonationBoxUISignal
                                {
                                    donationBox = FindFirstObjectByType<DonationBox>()
                                };

                                signalManager.SendSignal(signal);
                            }

                            MissionFingerTapController.Instance.ShowFingerTapForMission(this.mission);
                        });
                }
            }
        }

        public bool ContainsAnyKeyword(string input, string[] keywordsForBoosterMissions)
        {
            foreach (var keyword in keywordsForBoosterMissions)
            {
                if (input.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        public bool ContainsAnyKeyword(string input)
        {
            foreach (var keyword in keywordsForBoosterMissions)
            {
                if (input.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        internal void SetMissionData(IMission<long> mission)
        {
            RemoveListeners();
            this.mission = mission;
            AddListeners();
            UpdateUI();
        }

        private void AddListeners()
        {
            mission.OnMissionProgressed += OnMissionProgressed;
            mission.OnMissionCompleted += OnMissionComplete;
        }

        private void RemoveListeners()
        {
            if (mission != null)
            {
                mission.OnMissionProgressed -= OnMissionProgressed;
                mission.OnMissionCompleted -= OnMissionComplete;
            }
        }

        internal void Init()
        {
            button ??= GetComponent<Button>();

            missionManagerLong ??= GameMissionListener.Instance.MissionManagerLong;
            signalManager ??= ServiceLocator.GetService<ISignalManager>();

            Reset();
            IsCompleted = mission.IsCompleted;

            Show();
            StaticCoroutineScheduler.StaticCoroutineScheduler.Schedule(() => PlayFtueAsync(), 0.01f);
        }

        private void OnMissionProgressed(IMission<long> mission)
        {
            UpdateUI();
        }

        private void OnMissionComplete(IMission<long> mission)
        {
            StaticCoroutineScheduler.StaticCoroutineScheduler.Schedule(() => PlayFtueAsync(), 0.01f);
            IsCompleted = true;
            animator.SetBool(CardAnimatorParameter, true);
            isMissionEnabled = true;
            UpdateUI();
            // StartCoroutine(DisableAfterAnimation(true));
        }

        private async Task PlayFtueAsync()
        {
            //if (mission.Id == "M006" && mission.IsCompleted && !mission.IsClaimed)
            //{
            //    var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            //    await ftueManager.StartSequenceAsync("sequence9");
            //}

            if (mission.Id == "M008" && mission.IsCompleted && !mission.IsClaimed)
            {
                var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
                await ftueManager.StartSequenceAsync("sequence26");
            }
        }

        private IEnumerator DisableAfterAnimation(bool activeStatus)
        {
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            yield return YieldInstructionPool.WaitForSecondsPooled(stateInfo.length);
            gameObject.SetActive(activeStatus);
        }

        /// <summary>
        /// Updates all UI elements (description, progress, tick, etc) to reflect the current mission state.
        /// </summary>
        private void UpdateUI()
        {
            if (mission == null) return;
            // Description
            string value = !string.IsNullOrEmpty(mission.TitleLocalizationKey) ? LocalizationManager.Instance.Service.Get(mission.TitleLocalizationKey, descriptionText) : mission.Name;
            if (value.Contains("{0}")) value = value.Replace("{0}", mission.TargetValue.ToString());
            descriptionText.text = $"{value} <font=\"English\">- ({mission.CurrentProgress}/{mission.TargetValue})</font>";
            // Progress
            //if (progressText)
            //    progressText.text = $"{mission.CurrentProgress}/{mission.TargetValue}";
            // Tick
            // if (claimTickGameObject != null)
            //     claimTickGameObject.SetActive(mission.IsCompleted);
        }

        private void OnClaimRewardButtonClicked()
        {
            if (mission == null || (IsCompleted && mission.IsClaimed))
                return;
            if (isDebugCompletion)
                return;

            if (missionIdsRequiringDelay.Contains(mission.Id))
            {
                float currentTime = Time.time;
                float timeSinceLastClaim = currentTime - lastMissionClaimTime;

                if (timeSinceLastClaim < 1f) // 1–2 sec window
                {
                    Debug.Log($"[Mission System] Please wait before claiming another reward. Waited only {timeSinceLastClaim:F2}s.");
                    return;
                }

                lastMissionClaimTime = currentTime;
            }

            if (IsCompleted)
            {
                signalManager.RemoveListener<OnMissionCompletePunyaRewardClaimedSignal>(OnMissionRewardClaimed);
                signalManager.AddListener<OnMissionCompletePunyaRewardClaimedSignal>(OnMissionRewardClaimed);

                var facility = ServiceLocator.GetService<FacilityUpgradeHandler>() ?? FindFirstObjectByType<FacilityUpgradeHandler>(FindObjectsInactive.Include);
                var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();

                if (facility != null && !ftueManager.IsRunning)
                {
                    facility.CloseFacilityUI();
                }

                missionCompleteSpawnedEffect ??= Instantiate(completedEffect, transform.position, Quaternion.identity);
                missionCompleteSpawnedEffect.SetActive(true);
                missionCompleteSpawnedEffect.transform.position = transform.position;

                missionCompleteSpawnedEffect.transform.SetParent(transform);
                missionCompleteSpawnedEffect.transform.localScale = new Vector3(72, 72, 1);

                var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
                feedbackManager.PlayAudioClip("Punya");
            }
            else
            {
                // Debug.LogWarning("[Mission System] Mission not completed. Reward cannot be claimed.");
            }
        }

        private void OnMissionRewardClaimed(OnMissionCompletePunyaRewardClaimedSignal signal = null)
        {
            if (signal.instanceID != missionCompleteSpawnedEffect.GetInstanceID())
                return;

            if (missionCompleteSpawnedEffect == null)
                return;

            signalManager.RemoveListener<OnMissionCompletePunyaRewardClaimedSignal>(OnMissionRewardClaimed);

            missionCompleteSpawnedEffect.SetActive(false);

            int compltedActiveMissionCount = missionManagerLong.ActiveMissions.Select(x => x.IsClaimed == true).Count();
            int isSpecialMissionCompleted = (missionManagerLong.SpecialMission != null && missionManagerLong.SpecialMission.IsClaimed ? 1 : 0);
            var MissionCompletedForCurrDivCount = compltedActiveMissionCount + isSpecialMissionCompleted;

            if (mission != null && mission.Id == "")
            {
                Debug.Log("[Missing ID] Mission ID: " + mission.Name);
            }

            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.TaskComplete, AnalyticsProviders.Firebase,
                new AnalyticsParameter(AnalyticsParameterNames.TaskID, string.IsNullOrEmpty(mission.Id) ? mission.Name : mission.Id),
                new AnalyticsParameter(AnalyticsParameterNames.DivinityStep, MissionCompletedForCurrDivCount),
                new AnalyticsParameter(AnalyticsParameterNames.PunyaEarned, mission.RewardAmount));

            EconomyManager.Instance.AddCurrency(CurrencyType.punya, mission.RewardAmount);
            missionManagerLong.ClaimReward(mission.Id);

            missionCompletedSignal ??= new OnMissionCompleteSignal();
            signalManager?.SendSignal(missionCompletedSignal);
            signalManager?.SendSignal<FTUEActionListenerSignal>(null);
            animator.SetBool(CardAnimatorParameter, false);
            isMissionEnabled = false;
            //StartCoroutine(DisableAfterAnimation(false));
        }

        private void Show()
        {
            gameObject.SetActive(true);
            isMissionEnabled = true;

            if (IsCompleted)
            {
                StartCoroutine(TriggerCompletedAnimationDelayed());
            }
        }

        private IEnumerator TriggerCompletedAnimationDelayed()
        {
            // Wait a frame to ensure the animator is properly initialized
            yield return new WaitForEndOfFrame();

            // Reset the animation state first
            animator.SetBool(CardAnimatorParameter, false);
            isMissionEnabled = false;

            //     StartCoroutine(DisableAfterAnimation(false));
            // Wait another frame
            yield return new WaitForEndOfFrame();

            // Now trigger the highlight animation
            animator.SetBool(CardAnimatorParameter, true);
            isMissionEnabled = true;
            //  StartCoroutine(DisableAfterAnimation(true));
        }

        private void Reset()
        {
            animator.SetBool(CardAnimatorParameter, false);
            isMissionEnabled = false;
            //StartCoroutine(DisableAfterAnimation(false));
        }

        private void OnDestroy()
        {
            claimReward.onClick.RemoveListener(OnClaimRewardButtonClicked);
            RemoveListeners();
            button.onClick.RemoveListener(OnCardClicked);
        }

        public void SetAlertIndicator(bool show)
        {
            if (alertIndicator != null)
                alertIndicator.SetActive(show);
        }

        private void UpdateAllText()
        {
            UpdateUI();
        }
    }
}

public class OnMissionCompletePunyaRewardClaimedSignal
{
    public int instanceID;
}
