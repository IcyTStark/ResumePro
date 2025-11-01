using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using Nukebox.Games.MissionSystem.Interfaces;
using Nukebox.Games.MissionSystem;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;
using Utils.ServiceLocator;
using Utils.Signals;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Analytics.Core;
using System;
using System.Collections;
using System.Linq;
using PrimaryMeta;
using Nukebox.Games.Actions;
using Nukebox.Games.Core;
using Nukebox.Games.FTUE.Controller;
using Nukebox.Games.MissionSystem.UI;
using System.Reflection;
using Nukebox.Games.Feature.SaadhuRudraModule.Data;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Mission.Manager;
using Nukebox.Games.StaticCoroutineScheduler;
using Nukebox.Games.CustomYieldInstructions;

public class MissionPopupItem : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI missionDescriptionText;
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private TextMeshProUGUI rewardText;

    [Header("Progress UI")]
    [SerializeField] private Slider progressSlider;
    [SerializeField] private GameObject progressContainer;

    [Header("Buttons")]
    [SerializeField] private Button goButton;
    [SerializeField] private Button claimButton;
    [SerializeField] private GameObject buttonContainer;

    [Header("Visual Elements")]
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Animation Settings")]
    [SerializeField] private float claimAnimationDuration = 0.5f;
    [SerializeField] private GameObject rewardVFX;
    [SerializeField] private MandirDutiesPopupView mandirDutiesPopupView;
    private IMission<long> currentMission;
    private int itemIndex;
    private ISignalManager signalManager;
    private bool isClaimProcessing = false;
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

    // Events
    public System.Action<int> OnMissionClaimed;
    private FacilityPlacementManager facilityPlacementManager;
    private DonationBoxUnlockUI donationBoxUnlockUI;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();

        goButton.onClick.AddListener(OnGoButtonClicked);
        claimButton.onClick.AddListener(OnClaimButtonClicked);

        // Ensure canvas group exists
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
    }

    private void OnDestroy()
    {
        goButton.onClick.RemoveListener(OnGoButtonClicked);
        claimButton.onClick.RemoveListener(OnClaimButtonClicked);

        if (currentMission != null)
        {
            currentMission.OnMissionProgressed -= OnMissionProgressed;
            currentMission.OnMissionCompleted -= OnMissionCompleted;
        }
    }

    public void Initialize(IMission<long> mission, int index)
    {
        // Unsubscribe from previous mission
        if (currentMission != null)
        {
            currentMission.OnMissionProgressed -= OnMissionProgressed;
            currentMission.OnMissionCompleted -= OnMissionCompleted;
        }

        currentMission = mission;
        itemIndex = index;

        if (mission != null)
        {
            // Subscribe to mission events
            currentMission.OnMissionProgressed += OnMissionProgressed;
            currentMission.OnMissionCompleted += OnMissionCompleted;

            UpdateDisplay();
            gameObject.SetActive(true);
        }
        else
        {
            gameObject.SetActive(false);
        }

        isClaimProcessing = false;
    }

    private void UpdateDisplay()
    {
        if (currentMission == null) return;

        UpdateMissionTexts();
        UpdateProgress();
        UpdateReward();
        UpdateButtonStates();
    }

    private void UpdateMissionTexts()
    {
        string value = !string.IsNullOrEmpty(currentMission.TitleLocalizationKey) ? LocalizationManager.Instance.Service.Get(currentMission.TitleLocalizationKey, missionDescriptionText) : currentMission.Name;
        if (value.Contains("{0}")) value = value.Replace("{0}", currentMission.TargetValue.ToString());
        string descText = value;
        missionDescriptionText.text = descText;
    }

    private void UpdateProgress()
    {
        if (currentMission.IsCompleted)
        {
            progressContainer.SetActive(false);
        }
        else
        {
            progressContainer.SetActive(true);
            progressText.text = $"{currentMission.CurrentProgress}/{currentMission.TargetValue}";

            float progressValue = currentMission.TargetValue > 0
                ? (float)currentMission.CurrentProgress / currentMission.TargetValue
                : 0f;
            progressSlider.value = progressValue;
        }
    }

    private void UpdateReward()
    {
        var currencyCollection = new Nukebox.Games.CurrencyManager.Utilities.Math.MantissaExponent(currentMission.RewardAmount, 0);
        rewardText.text = Nukebox.Games.CurrencyManager.Utilities.NumberFormatter.Format(currencyCollection,
            Nukebox.Games.CurrencyManager.Utilities.NumberFormatMode.Indian);
    }

    private void UpdateButtonStates()
    {
        if (currentMission == null) return;

        bool isCompleted = currentMission.IsCompleted;
        bool isClaimed = currentMission.IsClaimed;

        goButton.gameObject.SetActive(!isCompleted && !isClaimed);
        claimButton.gameObject.SetActive(isCompleted && !isClaimed);
        buttonContainer.SetActive(!isClaimed);

        claimButton.interactable = isCompleted && !isClaimed && !isClaimProcessing;
    }

    private void OnGoButtonClicked()
    {
        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager?.PlayUIButtonSound();

        HandleMissionNavigation();
    }

    private void HandleMissionNavigation()
    {
        if (currentMission == null || currentMission.IsCompleted) return;

        var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();

        var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;

        if (ftueManager.IsRunning && divinityLevel > 0)
            return;

        signalManager?.SendSignal(new CloseRathyatraBottomHUDSignal());

        if (currentMission != null && !currentMission.IsCompleted)
        {
            facilityPlacementManager ??= FindFirstObjectByType<FacilityPlacementManager>();
            var missionConfig = GameMissionListener.Instance.MissionConfig;

            var mission = missionConfig.Missions.Find(m => m.Id == this.currentMission.Id);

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

                    if (facilityObject != null)
                    {
                        var camera = ServiceLocator.GetService<CameraMovement>();
                        mandirDutiesPopupView.ClosePopup();
                        camera.PanCameraToTargetDestination(availableFacility ? availableFacility.transform : facilityObject.transform, zoomLevel, true, () =>
                        {
                            if (availableFacility != null)
                            {
								if (availableFacility is Karthikeya || availableFacility is Temple) {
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

                            MissionFingerTapController.Instance.ShowFingerTapForMission(this.currentMission);

                            if (fTUEIdentifier != null)
                            {
                                StaticCoroutineScheduler.Schedule(() =>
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
                        MissionFingerTapController.Instance.ShowFingerTapForMission(this.currentMission);
                    }
                }
            }
            else
            {
                MissionFingerTapController.Instance.ShowFingerTapForMission(this.currentMission);
            }

            if (ContainsAnyKeyword(mission.Name, keywordsForBoosterMissions))
            {
                var camera = ServiceLocator.GetService<CameraMovement>();

                var temple = ServiceLocator.GetService<Temple>();

                camera.PanCameraToTargetDestination(
                    target: temple.transform,
                    zoomLevel: temple.FacilityPrefabsBasedOnFacing.FacilityZoomLevel,
                    shouldLockCamera: true,
                    callback: () =>
                    {
                        mandirDutiesPopupView.ClosePopup();
                        signalManager.SendSignal<OpenSaadhuRudraPopupSignal>();
                    });
            }

            if (ContainsAnyKeyword(mission.Name, keywordsForPunyaMissions))
            {
                mandirDutiesPopupView.ClosePopup();
                signalManager.SendSignal<ShowPunyaInfoSignal>(null);
            }

            if (ContainsAnyKeyword(mission.Name, keywordsForDevoteesMissions))
            {
                mandirDutiesPopupView.ClosePopup();
                signalManager.SendSignal<ShowDevoteeSpawnInfoSignal>(null);
            }

            if (ContainsAnyKeyword(mission.Name, keywordsForDonationMissions))
            {
                var camera = ServiceLocator.GetService<CameraMovement>();

                var donationBox = DonationBoxUnlockUI.Instance.IconImage;

                mandirDutiesPopupView.ClosePopup();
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

                        MissionFingerTapController.Instance.ShowFingerTapForMission(this.currentMission);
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


    private bool ContainsBoosterKeywords(string missionName)
    {
        string[] keywords = { "Aarti", "Bhajans", "VIP Darshans" };
        return keywords.Any(keyword => missionName.Contains(keyword, StringComparison.OrdinalIgnoreCase));
    }

    private void OnClaimButtonClicked()
    {
        if (isClaimProcessing || !currentMission.IsCompleted) return;

        isClaimProcessing = true;
        claimButton.interactable = false;

        StartCoroutine(ClaimRewardCoroutine());
    }

    private IEnumerator ClaimRewardCoroutine()
    {
        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager?.PlayAudioClip("Punya");

        // Play claim animation
        yield return StartCoroutine(PlayClaimAnimation());

        // Award currency
        EconomyManager.Instance.AddCurrency(CurrencyType.punya, currentMission.RewardAmount);

        // Claim mission through mission manager
        GameMissionListener.Instance.MissionManagerLong.ClaimReward(currentMission.Id);

        yield return new WaitForEndOfFrame();

        // Analytics
        var completedActiveMissionCount = GameMissionListener.Instance.MissionManagerLong.ActiveMissions.Count(x => x.IsClaimed);
        var isSpecialMissionCompleted = (GameMissionListener.Instance.MissionManagerLong.SpecialMission?.IsClaimed ?? false) ? 1 : 0;
        var missionCompletedForCurrDiv = completedActiveMissionCount + isSpecialMissionCompleted;

        if (currentMission != null && currentMission.Id == "")
        {
            Debug.Log("[Missing ID] Mission ID: " + currentMission.Name);
        }

        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.TaskComplete, AnalyticsProviders.Firebase,
            new AnalyticsParameter(AnalyticsParameterNames.TaskID, string.IsNullOrEmpty(currentMission.Id) ? currentMission.Name : currentMission.Id),
            new AnalyticsParameter(AnalyticsParameterNames.DivinityStep, missionCompletedForCurrDiv),
            new AnalyticsParameter(AnalyticsParameterNames.PunyaEarned, currentMission.RewardAmount));

        // Send signals
        signalManager?.SendSignal(new OnMissionCompleteSignal());
        signalManager?.SendSignal<FTUEActionListenerSignal>(null);

        // Wait a bit then notify parent to handle animation
        yield return YieldInstructionPool.WaitForSecondsPooled(0.2f);

        OnMissionClaimed?.Invoke(itemIndex);

        isClaimProcessing = false;

        UpdateButtonStates();
    }

    private IEnumerator PlayClaimAnimation()
    {
        // Scale animation
        var sequence = DOTween.Sequence();
        sequence.Append(transform.DOScale(1.1f, claimAnimationDuration * 0.5f));
        sequence.Append(transform.DOScale(1f, claimAnimationDuration * 0.5f));

        // Spawn VFX
        if (rewardVFX != null)
        {
            var vfxGO = Instantiate(rewardVFX, transform.position, Quaternion.identity);
            Destroy(vfxGO, 2f);
        }

        yield return sequence.WaitForCompletion();
    }

    private void OnMissionProgressed(IMission<long> mission)
    {
        UpdateProgress();
        UpdateButtonStates();
    }

    private void OnMissionCompleted(IMission<long> mission)
    {
        UpdateDisplay();

        // Play completion feedback
        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager?.PlayAudioClip("Task Completed");

        // Visual feedback for completion
        // StartCoroutine(PlayCompletionAnimation());
    }

    private IEnumerator PlayCompletionAnimation()
    {
        // Glow effect
        var sequence = DOTween.Sequence();
        sequence.Join(transform.DOPunchScale(Vector3.one * 0.1f, 0.5f, 10, 1f));

        yield return sequence.WaitForCompletion();
    }
}