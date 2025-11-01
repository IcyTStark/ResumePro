using System.Collections;
using System.Collections.Generic;
using Nukebox.Games.FTUE.Controller;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;

using Utils.ServiceLocator;
using Utils.Signals;
using Nukebox.Games.Core;
using Nukebox.Games.Utils;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.IAP;
using System;
using Nukebox.Games.Mission.Manager;
using Nukebox.Games.GameSaveSystem.Data;

public class RenovationCompleteUIManager : MonoBehaviour
{
    [Header("Level Text Holders: ")]
    [SerializeField] private TextMeshProUGUI currentDivinityLevelText;

    [Header("Temple Sprite: ")]
    [SerializeField] private Sprite templeUpgradeSprite;

    [Header("Button References: ")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button closeButton;

    private TempleUpgradeManager templeUpgradeManager;

    [SerializeField] private Image currentTempleImage;
    [SerializeField] private FacilityFacingConfigSo templeImages;

    private ISignalManager signalManager;

    [SerializeField] private MissionFacilityUnlockConfig facilityUnlockConfigImages;
    [SerializeField] private GameObject donationBox;
    [SerializeField] private List<FacilityImage> facilityImagesMapper;

    [SerializeField] private List<BoosterImage> boosterImagesMapper;

    [SerializeField] private List<TempleImage> templeImagesMapper;

    [SerializeField] private GameObject levelText;
    [SerializeField] private GameObject levelbackground;

    [SerializeField] private DonationBoxUnlockConfigSO unlockConfig;

    private GameData gameData;

    private TempleBoosterManager templeBoosterManager;
    private List<BoosterUnlockData> boosterUnlockData;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
        templeBoosterManager = ServiceLocator.GetService<TempleBoosterManager>();
        signalManager.AddListener<ClosePopupIfOpen>(AutoCloseDuringFtue);
    }

    private void OnDestroy()
    {
        signalManager.RemoveListener<ClosePopupIfOpen>(AutoCloseDuringFtue);
    }

    private void AutoCloseDuringFtue(ClosePopupIfOpen open)
    {
        if (!gameObject.activeSelf)
            return;
        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager.PlayUIButtonSound();
        FireRenovationCompleteSignal();
        signalManager?.SendSignal<FTUEActionBeforeSignal>(null);

        //PlayFTUEAsync();
    }

    private void Start()
    {
        AssignButtonFunction();
    }

    private void AssignButtonFunction()
    {
        continueButton.onClick.AddListener(() =>
        {
            var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            feedbackManager.PlayUIButtonSound();
            FireRenovationCompleteSignal();
            signalManager?.SendSignal<FTUEActionBeforeSignal>(null);
            //FTUEManager.SignalBus.Invoke("Renovating");
            PlayFTUEAsync();
        });

        closeButton.onClick.AddListener(() =>
        {
            var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            feedbackManager.PlayUIButtonSound(isCloseButton: true);

            FireRenovationCompleteSignal();
        });
    }

    private void OnEnable()
    {
        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.Mandir,
            AnalyticsProviders.Firebase,
            new AnalyticsParameter(AnalyticsParameterNames.UpgradeType, "Mandir"),
            new AnalyticsParameter(AnalyticsParameterNames.UpgradeLevel, SaveSystemHelper.GameData.Data.divinityLevel));
        signalManager.SendSignal<HideHandTap>(null);
    }

    private void FireRenovationCompleteSignal()
    {
        var missionCompletedSignal = new OnMissionCompleteSignal();
        signalManager?.SendSignal(missionCompletedSignal);

        signalManager.SendSignal(new OnMissionDataUpdatedSignal());

        BringInHUDSignal bringInHUDSignal = new()
        {
            moveOutHUD = false
        };

        MoveOutSideHUDSignal moveOutHUDSignal = new()
        {
            moveOutHUD = false
        };

        signalManager?.SendSignal(bringInHUDSignal);
        signalManager?.SendSignal(moveOutHUDSignal);

        CloseRenovationUI();
    }


    private async System.Threading.Tasks.Task PlayFTUEAsync()
    {
        var _ftueManager = FindFirstObjectByType<FTUEManager>();
        await _ftueManager.StartSequenceAsync("sequence8");
        //await _ftueManager.StartSequenceAsync("sequence9");
    }
    public void OpenPanel()
    {
        templeUpgradeManager ??= ServiceLocator.GetService<TempleUpgradeManager>();

        SetLevelTexts();

        SetTempleImage();

        SetupUnlockFacilities();

        SetupDonationBox();

        this.gameObject.SetActive(true);
    }

    private void SetupDonationBox()
    {
        if (donationBox == null)
            return;

        var unlockCondition = unlockConfig.GetUnlockCondition(0);
        int currentDivintyLevel = gameData.divinityLevel;

        donationBox.SetActive(unlockCondition.requiredValue == currentDivintyLevel);
    }

    private void SetTempleImage()
    {
        gameData = SaveSystemHelper.GameData.Data;

        int currentDivintyLevel = gameData.divinityLevel;

        if (currentTempleImage && templeImages)
            currentTempleImage.sprite = templeImages.GetUpgradeSpriteBasedOnFacilityDirection(FacilityDirections.DOWN, currentDivintyLevel, true);
    }

    private void SetLevelTexts()
    {
        gameData = SaveSystemHelper.GameData.Data;

        int currentDivintyLevel = gameData.divinityLevel;

        currentDivinityLevelText.text = currentDivintyLevel.ToString();
    }

    private void SetupUnlockFacilities()
    {
        gameData = SaveSystemHelper.GameData.Data;
        int currentDivintyLevel = gameData.divinityLevel;

        FacilityUnlockBasedOnDivinityLevel facilityUnlockForNextDivinity =
            facilityUnlockConfigImages.facilityUnlockBasedOnDivinityLevel
                .FirstOrDefault(t => t.divinityLevel == currentDivintyLevel);

        if (facilityUnlockForNextDivinity == null || currentDivintyLevel == GameManager.MAX_DIVNITY_LEVEL)
        {
            levelText.SetActive(false);
            levelbackground.SetActive(false);
            return;
        }

        foreach (var facilityType in facilityUnlockForNextDivinity.facilitiesThatUnlock)
        {
            var mapping = facilityImagesMapper.Find(facility => facility.facilityType == facilityType);
            if (mapping != null && mapping.facilityObjectReference != null)
            {
                mapping.facilityObjectReference.SetActive(true);
            }
        }

        SetupTempleUpgrade(facilityUnlockForNextDivinity);
        SetupUnlockBoosters(currentDivintyLevel);
    }

    private void SetupTempleUpgrade(FacilityUnlockBasedOnDivinityLevel facilityUnlockForNextDivinity)
    {
        foreach (var templeType in facilityUnlockForNextDivinity.templesThatUnlock)
        {
            var mapping = templeImagesMapper.Find(x => x.templeUpgradeType == templeType);
            if (mapping != null && mapping.templeObjectReference != null)
            {
                mapping.templeObjectReference.SetActive(true);
            }
        }
    }


    private void SetupUnlockBoosters(int nextDivinityLevel)
    {
        templeBoosterManager ??= ServiceLocator.GetService<TempleBoosterManager>();
        boosterUnlockData ??= templeBoosterManager.GetBoosterUnlock();
        var unlockableBoosters = boosterUnlockData.FindAll(x => x.divinityLevel == nextDivinityLevel);

        foreach (var item in unlockableBoosters)
        {
            var mapping = boosterImagesMapper.Find(x => x.boosterType == item.boosterType);
            if (mapping != null && mapping.boosterObjectReference != null)
            {
                mapping.boosterObjectReference.SetActive(true);
            }
        }
    }

	private void OnDisable() {
		if (facilityImagesMapper != null) {
			for (int i = 0; i < facilityImagesMapper.Count; i++)
				facilityImagesMapper[i].facilityObjectReference?.SetActive(false);
		}

		if (boosterImagesMapper != null) {
			for (int i = 0; i < boosterImagesMapper.Count; i++)
				boosterImagesMapper[i].boosterObjectReference?.SetActive(false);
		}

		if (templeImagesMapper != null) {
			for (int i = 0; i < templeImagesMapper.Count; i++)
				templeImagesMapper[i].templeObjectReference?.SetActive(false);
		}

		levelText?.SetActive(true);
		levelbackground?.SetActive(true);
	}

	private void CloseRenovationUI()
    {
        signalManager?.SendSignal<OnRenovationCompletePopupClosed>(null);
        this.gameObject.SetActive(false);
    }
}

public class OnRenovationCompletePopupClosed { }