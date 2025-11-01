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
using Nukebox.Games.CurrencyManager.Utilities;
using System.Reflection;

namespace Nukebox.Games.MissionSystem.UI
{
    public class SpecialMissionAsCard : MonoBehaviour
    {
        private const string CardAnimatorParameter = "Highlight";

        [Header("Card Container")]
        [SerializeField] private GameObject missionCardParent; // The whole MissionCardParent GameObject

        [Header("UI Elements from Hierarchy")]
        [SerializeField] private Button cardButton; // MissionCardParent (Button)
        [SerializeField] private TextMeshProUGUI txtDesc; // TxtDesc
        [SerializeField] private TextMeshProUGUI txtCount; // TxtCount 
        [SerializeField] private Button imgIconParent; // ImgIconParent (Button) - acts as tasks icon button
        [SerializeField] private Image imgIcon; // ImgIcon - for mission icon
        [SerializeField] private GameObject tickIcon; // TickIcon - completion indicator
        [SerializeField] private GameObject imgCountBg; // ImgCountBg - reward count background
        [SerializeField] private Animator animator; // Animator component (if any)

        [Header("Effects")]
        [SerializeField] private GameObject completedEffect; // Prefab for completion effect
        [SerializeField] private GameObject fxMissionReward_1; // FxMissionReward_1 from hierarchy
        [SerializeField] private GameObject fxMissionReward_2; // FxMissionReward_2 from hierarchy
        [SerializeField] private GameObject fTUEHand; // FTUEHand for guidance

        [Header("Special Mission Styling")]
        [SerializeField] private GameObject specialMissionIndicator; // Optional special visual element
        [SerializeField] private Color specialMissionColor = Color.yellow;
        [SerializeField] private bool showSpecialPrefix = true; // Whether to show "★ SPECIAL:" prefix

        // Alert indicator (you might need to add this to your hierarchy)
        [Header("Optional Elements")]
        [SerializeField] private GameObject alertIndicator; // Alert indicator if you add one

        private IMission<long> specialMission;
        private MissionManager<long> missionManagerLong;
        private GameObject missionCompleteSpawnedEffect;
        private ISignalManager signalManager;
        private OnMissionCompleteSignal missionCompletedSignal;
        private FacilityPlacementManager facilityPlacementManager;
        private bool isDebugCompletion = false;

        // Same keywords as regular mission card for consistency
        private string[] keywordsForBoosterMissions = new[]
        {
            "Aarti",
            "Bhajans",
            "VIP Darshans"
        };

        // Mission claim delay handling (same as regular mission card)
        private static float lastMissionClaimTime = -10f;
        private static readonly string[] missionIdsRequiringDelay = { "M078", "M079" };

        public IMission<long> Mission => specialMission;
        public bool IsCompleted { get; private set; } = false;
        public bool Available { get; private set; } = true;

        private void Awake()
        {
            // Get the main card button if not assigned
            if (cardButton == null)
                cardButton = GetComponent<Button>();

            if (cardButton != null)
                cardButton.onClick.AddListener(OnCardClicked);
        }

        private void OnEnable()
        {
            LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += UpdateAllText;
            signalManager = ServiceLocator.GetService<ISignalManager>();

            // Listen for mission updates to check if we should show/hide
            signalManager?.AddListener<OnMissionDataUpdatedSignal>(CheckDisplayConditions);
            signalManager?.AddListener<OnMissionCompleteSignal>(OnMissionCompleted);

            CheckDisplayConditions();
        }

        private void OnDisable()
        {
            LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= UpdateAllText;
            signalManager?.RemoveListener<OnMissionDataUpdatedSignal>(CheckDisplayConditions);
            signalManager?.RemoveListener<OnMissionCompleteSignal>(OnMissionCompleted);
            RemoveListeners();
        }

        private void Start()
        {
            missionManagerLong = GameMissionListener.Instance.MissionManagerLong;

            // Setup icon button as tasks icon (if it should act as tasks button)
            if (imgIconParent != null)
                imgIconParent.onClick.AddListener(OnTasksIconClicked);

            CheckDisplayConditions();
        }

        private void CheckDisplayConditions(OnMissionDataUpdatedSignal signal = null)
        {
            // Get special mission
            specialMission = GameMissionListener.Instance?.MissionManagerLong?.SpecialMission;

            // Check if we should show this card
            if (ShouldShowAsCard())
            {
                ShowCard();
            }
            else
            {
                HideCard();
            }
        }

        private bool ShouldShowAsCard()
        {
            // Must have special mission and it shouldn't be claimed
            if (specialMission == null || specialMission.IsClaimed)
                return false;

            // Check FTUE requirements (same as regular mission cards)
            var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            if (!ftueManager.IsSequenceCompleted("sequence4"))
                return false;

            // Check if all regular missions are completed
            var activeMissions = GameMissionListener.Instance?.MissionManagerLong?.ActiveMissions;
            if (activeMissions == null || activeMissions.Count == 0)
                return true;

            // All regular missions must be claimed
            return activeMissions.All(mission => mission.IsClaimed);
        }

        private void ShowCard()
        {
            if (missionCardParent != null)
                missionCardParent.SetActive(true);

            SetMissionData(specialMission);
            Init();

            // Apply special mission styling
            ApplySpecialMissionStyling();
        }

        private void HideCard()
        {
            if (missionCardParent != null)
                missionCardParent.SetActive(false);
        }

        private void ApplySpecialMissionStyling()
        {
            // Show special mission indicator if available
            if (specialMissionIndicator != null)
                specialMissionIndicator.SetActive(true);

            // Apply special color to description text
            if (txtDesc != null)
                txtDesc.color = specialMissionColor;

            // You could add special effects here
            // For example, enable special FX for special missions
            if (fxMissionReward_1 != null)
                fxMissionReward_1.SetActive(true);
            if (fxMissionReward_2 != null)
                fxMissionReward_2.SetActive(true);
        }

        private void OnTasksIconClicked()
        {
            // Open Mandir Duties popup (same as regular mission card)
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
                GameMissionListener.Instance.MissionManagerLong.ForceCompleteSpecificMission(specialMission);
                StartCoroutine(ResetDebugFlagNextFrame());
                return;
            }

            if (DebugGameModifiers.skipMissionOnClick && !IsCompleted)
            {
                isDebugCompletion = true;
                GameMissionListener.Instance.MissionManagerLong.ForceCompleteSpecificMission(specialMission);
                StartCoroutine(ResetDebugFlagNextFrame());
                return;
            }
#endif
            var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;

            if (ftueManager.IsRunning && divinityLevel > 0)
                return;

            signalManager?.SendSignal(new CloseRathyatraBottomHUDSignal());

            if (specialMission != null && !specialMission.IsCompleted)
            {
                facilityPlacementManager ??= FindFirstObjectByType<FacilityPlacementManager>();
                var missionConfig = GameMissionListener.Instance.MissionConfig;
                var mission = missionConfig.Missions.Find(m => m.Id == this.specialMission.Id);

                if (!string.IsNullOrEmpty(mission.facilityType))
                {
                    if (System.Enum.TryParse(mission.facilityType, out FacilityTypes facilityType))
                    {
                        var facilityButtons = facilityPlacementManager.GetDynamicFacilityMapping().GetFacilityUnlockButtons();
                        var facilityButton = facilityButtons.Find(x => x.FacilityType == facilityType);
                        GameObject facilityObject = facilityButton?.gameObject;

                        if (facilityObject != null)
                        {
                            var camera = ServiceLocator.GetService<PrimaryMeta.CameraMovement>();
                            camera.PanCameraToTargetDestination(facilityObject.transform, 15, true, () =>
                            {
                                var facilityManager = ServiceLocator.GetService<FacilityManager>();
                                var facility = facilityManager?.AvailableFacilities?.FirstOrDefault(x => x.FacilityType == facilityType && x.FacilityInstanceCount == (mission.facilityInstance + 1)) ?? null;

                                if (facility != null)
                                {
                                    signalManager?.SendSignal(new OpenFacilityUpgradeUISignal
                                    {
                                        facilityToUpgrade = facility
                                    });
                                }

                                FTUEIdentifier fTUEIdentifier = null;
                                if (facility == null)
                                {
                                    fTUEIdentifier = facilityObject.AddComponent<FTUEIdentifier>();
                                    fTUEIdentifier.ElementId = "UnlockFacility";
                                }

                                MissionFingerTapController.Instance.ShowFingerTapForMission(this.specialMission);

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
                            MissionFingerTapController.Instance.ShowFingerTapForMission(this.specialMission);
                        }
                    }
                }
                else
                {
                    MissionFingerTapController.Instance.ShowFingerTapForMission(this.specialMission);
                }

                if (ContainsAnyKeyword(mission.Name))
                {
                    var camera = ServiceLocator.GetService<CameraMovement>();
                    var temple = ServiceLocator.GetService<Temple>();

                    camera.PanCameraToTargetDestination(
                        target: temple.transform,
                        zoomLevel: temple.FacilityPrefabsBasedOnFacing.FacilityZoomLevel,
                        shouldLockCamera: false,
                        callback: () => signalManager.SendSignal<OpenMandirUpgradeUISignal>()
                        );
                }
            }
            else if (specialMission != null && specialMission.IsCompleted)
            {
                // Handle claim reward - same as clicking reward button
                OnClaimRewardButtonClicked();
            }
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
            this.specialMission = mission;
            AddListeners();
            UpdateUI();
        }

        private void AddListeners()
        {
            if (specialMission != null)
            {
                specialMission.OnMissionProgressed += OnMissionProgressed;
                specialMission.OnMissionCompleted += OnMissionComplete;
            }
        }

        private void RemoveListeners()
        {
            if (specialMission != null)
            {
                specialMission.OnMissionProgressed -= OnMissionProgressed;
                specialMission.OnMissionCompleted -= OnMissionComplete;
            }
        }

        internal void Init()
        {
            cardButton ??= GetComponent<Button>();
            missionManagerLong ??= GameMissionListener.Instance.MissionManagerLong;
            signalManager ??= ServiceLocator.GetService<ISignalManager>();

            Reset();
            IsCompleted = specialMission.IsCompleted;
            Available = true;
        }

        private void OnMissionProgressed(IMission<long> mission)
        {
            UpdateUI();
        }

        private void OnMissionComplete(IMission<long> mission)
        {
            IsCompleted = true;
            if (animator != null)
                animator.SetBool(CardAnimatorParameter, true);
            UpdateUI();
        }

        private void UpdateUI()
        {
            if (specialMission == null) return;

            // Update description text
            UpdateDescriptionText();

            // Update count/reward text
            UpdateCountText();

            // Update tick visibility
            UpdateTickVisibility();
        }

        private void UpdateDescriptionText()
        {
            if (txtDesc == null) return;

            string value = !string.IsNullOrEmpty(specialMission.TitleLocalizationKey)
                ? LocalizationManager.Instance.Service.Get(specialMission.TitleLocalizationKey, txtDesc)
                : specialMission.Name;

            if (value.Contains("#")) value = specialMission.Name;
            if (value.Contains("{0}")) value = value.Replace("{0}", specialMission.TargetValue.ToString());

            // Build description text
            string displayText = value.Contains("#") ? specialMission.Name : value;

            // Add special prefix if enabled
            if (showSpecialPrefix)
            {
                displayText = $"★ SPECIAL: {displayText}";
            }

            // Add progress info
            displayText += $" <font=\"English\">- ({specialMission.CurrentProgress}/{specialMission.TargetValue})</font>";

            txtDesc.text = displayText;
            txtDesc.color = specialMissionColor;
        }

        private void UpdateCountText()
        {
            if (txtCount == null) return;

            // Show reward amount in count text
            string amount = NumberFormatter.Format(specialMission.RewardAmount, NumberFormatMode.Indian);
            txtCount.text = amount;
        }

        private void UpdateTickVisibility()
        {
            if (tickIcon != null)
                tickIcon.SetActive(specialMission.IsCompleted);
        }

        private void OnClaimRewardButtonClicked()
        {
            if (isDebugCompletion)
                return;

            // Mission claim delay handling (same as regular missions)
            if (missionIdsRequiringDelay.Contains(specialMission.Id))
            {
                float currentTime = Time.time;
                float timeSinceLastClaim = currentTime - lastMissionClaimTime;

                if (timeSinceLastClaim < 1f)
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

                missionCompleteSpawnedEffect ??= Instantiate(completedEffect, transform.position, Quaternion.identity);
                missionCompleteSpawnedEffect.SetActive(true);
                missionCompleteSpawnedEffect.transform.position = transform.position;
                missionCompleteSpawnedEffect.transform.SetParent(transform);
                missionCompleteSpawnedEffect.transform.localScale = new Vector3(72, 72, 1);

                var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
                feedbackManager.PlayAudioClip("Punya");
            }
        }

        private void OnMissionRewardClaimed(OnMissionCompletePunyaRewardClaimedSignal signal = null)
        {
            if (missionCompleteSpawnedEffect == null || signal.instanceID != missionCompleteSpawnedEffect.GetInstanceID())
                return;

            signalManager.RemoveListener<OnMissionCompletePunyaRewardClaimedSignal>(OnMissionRewardClaimed);
            missionCompleteSpawnedEffect.SetActive(false);

            int compltedActiveMissionCount = missionManagerLong.ActiveMissions.Select(x => x.IsClaimed == true).Count();
            int isSpecialMissionCompleted = (missionManagerLong.SpecialMission != null && missionManagerLong.SpecialMission.IsClaimed ? 1 : 0);
            var MissionCompletedForCurrDivCount = compltedActiveMissionCount + isSpecialMissionCompleted;

            if (specialMission != null && specialMission.Id == "")
            {
                Debug.Log("[Missing ID] Mission ID: " + specialMission.Name);
            }

            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.TaskComplete, AnalyticsProviders.Firebase,
                new AnalyticsParameter(AnalyticsParameterNames.TaskID, string.IsNullOrEmpty(specialMission.Id) ? specialMission.Name : specialMission.Id),
                new AnalyticsParameter(AnalyticsParameterNames.DivinityStep, MissionCompletedForCurrDivCount),
                new AnalyticsParameter(AnalyticsParameterNames.PunyaEarned, specialMission.RewardAmount));

            EconomyManager.Instance.AddCurrency(CurrencyType.punya, specialMission.RewardAmount);
            missionManagerLong.ClaimReward(specialMission.Id);

            missionCompletedSignal ??= new OnMissionCompleteSignal();
            signalManager?.SendSignal(missionCompletedSignal);
            signalManager?.SendSignal<FTUEActionListenerSignal>(null);

            if (animator != null)
                animator.SetBool(CardAnimatorParameter, false);
        }

        private void OnMissionCompleted(OnMissionCompleteSignal signal = null)
        {
            // Re-check if we should still show the card
            CheckDisplayConditions();
        }

        private void Reset()
        {
            if (animator != null)
                animator.SetBool(CardAnimatorParameter, false);
        }

        private void OnDestroy()
        {
            RemoveListeners();

            if (cardButton != null)
                cardButton.onClick.RemoveListener(OnCardClicked);

            if (imgIconParent != null)
                imgIconParent.onClick.RemoveListener(OnTasksIconClicked);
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