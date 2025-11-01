using System;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore.Manager;
using Nukebox.Games.MissionSystem;
using Nukebox.Games.MissionSystem.Core;
using Nukebox.Games.RemoteConfig;
using UnityEngine;
using UnityEngine.UI;

using Utils.ServiceLocator;
using Utils.Signals;

using TMPro;
using Nukebox.Games.Localization.Mono;
using PrimaryMeta;
using Nukebox.Games.Facilities.Facilities;
using Nukebox.Games.StaticCoroutineScheduler;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Core;
using Nukebox.Games.Utils;
using NaughtyAttributes;
using System.Collections;
using Nukebox.Games.MissionSystem.UI;

public class RenovationMissionItem : MonoBehaviour
{
    [SerializeField] private Button missionButton;

    private ISignalManager signalManager;

    private MissionManager<long> MissionManagerLong;
    private DivinityMissionData actionMissionPool;

    private TempleUpgradeManager templeUpgradeManager;

    [Header("Text Dependencies: ")]
    [SerializeField] private TextMeshProUGUI headingText;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private GameObject handTap;
    [SerializeField] private Animator handTapAnimator;
    [SerializeField] private GameObject sliderParent;
    [SerializeField] private Slider timeSliderValue;
    private int totalClaimedMissions;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();

        MissionManagerLong = GameMissionListener.Instance.MissionManagerLong;

        missionButton.onClick.AddListener(OpenMandir);
    }

    private void Start()
    {
        templeUpgradeManager = ServiceLocator.GetService<TempleUpgradeManager>();

        CheckIfAllMissionsIsCompleted();
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnMissionCompleteSignal>(CheckIfAllMissionsIsCompleted);
        signalManager.AddListener<OnTempleRenovationStartedSignal>(TurnOnSlider);
        signalManager.AddListener<OnRenovationProgress>(UpdateSlider);
        signalManager.AddListener<OnTempleRenovationCompletedSignal>(TurnOffObject);

        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += OnLanguageChange;
        var gameData = SaveSystemHelper.GameData.Data; //SaveManager.Instance.SaveData.gameData;

        if (handTap != null && gameData.divinityLevel > 0)
        {
            handTap.SetActive(true);
            if (handTapAnimator != null)
            {
                handTapAnimator.ResetTrigger("ClickOrTap"); // clear previous state
                handTapAnimator.SetTrigger("ClickOrTap");   // play animation
            }
        }
    }

    private async System.Threading.Tasks.Task PlayFTUEAsync()
    {
        var _ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
        var gameData = SaveSystemHelper.GameData.Data; //SaveManager.Instance.SaveData.gameData;

        int sequenceNumber = gameData.divinityLevel >= 1 ? 11 + gameData.divinityLevel : 7;
        sequenceNumber = Mathf.Clamp(sequenceNumber, 7, 19);
        string sequence = $"sequence{sequenceNumber}";

        await _ftueManager.StartSequenceAsync(sequence);
    }

    public void OnClickCardIcon()
    {
        signalManager?.SendSignal<OpenMandirDutiesSignal>(null);
    }

    private void OnLanguageChange()
    {
        string currentText = headingText.text;
        string newText = "";

        if (templeUpgradeManager != null && templeUpgradeManager.TempleCurrentStatus == TempleStatus.RENOVATING)
        {
            newText = LocalizationManager.Instance.Service.Get("Renovating_Temple", headingText);
        }
        else if (MissionManagerLong.DidClaimAllMissionFromCurrentPool())
        {
            newText = LocalizationManager.Instance.Service.Get("Renovate_Temple", headingText);
        }

        // Only update if the text actually changed
        if (!string.IsNullOrEmpty(newText) && currentText != newText)
        {
            headingText.text = newText;
            Debug.Log($"Heading updated from '{currentText}' to '{newText}'");
        }
        else
        {
            Debug.Log($"Heading unchanged: '{currentText}'");
        }
    }

    private void OnDestroy()
    {
        if (signalManager != null)
        {
            signalManager.RemoveListener<OnMissionCompleteSignal>(CheckIfAllMissionsIsCompleted);
            signalManager.RemoveListener<OnTempleRenovationStartedSignal>(TurnOnSlider);
            signalManager.RemoveListener<OnRenovationProgress>(UpdateSlider);
            signalManager.RemoveListener<OnTempleRenovationCompletedSignal>(TurnOffObject);

            LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= OnLanguageChange;
        }
    }

    private void TurnOffObject(OnTempleRenovationCompletedSignal signal)
    {
        gameObject.SetActive(false);
    }

    private void TurnOnSlider(OnTempleRenovationStartedSignal onTempleRenovationStartedSignal)
    {
        StaticCoroutineScheduler.Schedule(() =>
        {
            if (sliderParent)
                sliderParent.SetActive(false);
        }
        , 0);

        var heading = LocalizationManager.Instance.Service.Get("Renovating_Temple", headingText);

        headingText.text = heading;
    }

    private void UpdateSlider(OnRenovationProgress onRenovation)
    {
        if (timeSliderValue)
            timeSliderValue.value = onRenovation.progress;
    }

    private void CheckIfAllMissionsIsCompleted(OnMissionCompleteSignal data = null)
    {
        bool isCurrentDivnityMissionCompleted = MissionManagerLong.DidClaimAllMissionFromCurrentPool();

        bool isAllMissionsCompleted = MissionManagerLong.DidClaimAllMissions();

        var gameData = SaveSystemHelper.GameData.Data;
        gameObject.SetActive(isCurrentDivnityMissionCompleted && !isAllMissionsCompleted && gameData.divinityLevel < GameManager.MAX_DIVNITY_LEVEL);
        if (gameObject.activeSelf)
            StartCoroutine(Testnm(isCurrentDivnityMissionCompleted, isAllMissionsCompleted, gameData));

        if (isCurrentDivnityMissionCompleted && SaveSystemHelper.Facilities.Data.templeSaveData.currentTempleStatus != TempleStatus.RENOVATING)
            UpdateRenovationUI();
    }

    IEnumerator Testnm(bool isCurrentDivnityMissionCompleted, bool isAllMissionsCompleted, GameData gameData)
    {
        var _ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
        yield return new WaitUntil(() => _ftueManager.IsSequenceCompleted("sequence26") || gameData.divinityLevel > 0);
        if (isCurrentDivnityMissionCompleted && !isAllMissionsCompleted && gameData.divinityLevel < GameManager.MAX_DIVNITY_LEVEL)
            PlayFTUEAsync();
    }

    private void UpdateRenovationUI()
    {
        var heading = LocalizationManager.Instance.Service.Get("Renovate_Temple", headingText);

        headingText.text = heading;

        if (sliderParent != null)
            sliderParent.SetActive(false);
    }

    private void OpenMandir()
    {
        // Disable handTap when user interacts
        if (handTap != null)
            handTap.SetActive(false);

        var camera = ServiceLocator.GetService<CameraMovement>();

        var temple = ServiceLocator.GetService<Temple>();

        camera.PanCameraToTargetDestination(
            target: temple.transform,
            zoomLevel: temple.FacilityPrefabsBasedOnFacing.FacilityZoomLevel,
            shouldLockCamera: false
            );
        Debug.Log("[DivinityHUD] Renovation button clicked, opening Mandir upgrade UI.");
    }

    [Button]
    public void TestFTUE()
    {
        PlayFTUEAsync();
    }
}
