using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using UnityEngine.UI;

using TMPro;

using Utils.Signals;
using Utils.ServiceLocator;
using Nukebox.Games.FTUE.Controller;

using System.Linq;
using Nukebox.Games.Mission.Manager;
using Nukebox.Games.GameSaveSystem.Data;

[System.Serializable]
public class FacilityImage
{
    public FacilityTypes facilityType;
    public GameObject facilityObjectReference;
}

[System.Serializable]
public class BoosterImage
{
    public BoosterTypes boosterType;
    public GameObject boosterObjectReference;
}

[System.Serializable]
public class TempleImage
{
    public TempleUpgradeTypes templeUpgradeType;
    public GameObject templeObjectReference;
}


[System.Serializable]
public class BoosterUnlockData
{
    public BoosterTypes boosterType;
    public int divinityLevel;

    public BoosterUnlockData(BoosterTypes boosterType, int unlockLevel)
    {
        this.boosterType = boosterType;
        this.divinityLevel = unlockLevel;
    }
}

public class RenovationUIManager : MonoBehaviour
{
    [Header("Level Text Holders: ")]
    [SerializeField] private TextMeshProUGUI currentDivinityLevelText;
    [SerializeField] private TextMeshProUGUI nextDivinityLevelText;

    [Header("Timer Text Holder: ")]
    [SerializeField] private TextMeshProUGUI timeText;

    [Header("Temple Sprite: ")]
    [SerializeField] private Image currentTempleUpgradeSprite;
    [SerializeField] private Image nextTempleUpgradeSprite;

    [Header("Button References: ")]
    [SerializeField] private Button renovateButton;
    [SerializeField] private Button closeButton;

    private TempleUpgradeManager templeUpgradeManager;

    private ISignalManager signalManager;

    [SerializeField] private FacilityFacingConfigSo templeImages;

    [SerializeField] private MissionFacilityUnlockConfig facilityUnlockConfigImages;

    [SerializeField] private List<FacilityImage> facilityImagesMapper;

    [SerializeField] private List<BoosterImage> boosterImagesMapper;

    [SerializeField] private List<TempleImage> templeImagesMapper;

    private GameData gameData;
    private TempleBoosterManager templeBoosterManager;
    private List<BoosterUnlockData> boosterUnlockData;

    [SerializeField] private GameObject levelText;
    [SerializeField] private GameObject levelbackground;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
        templeBoosterManager= ServiceLocator.GetService<TempleBoosterManager>();
    }

    private void Start()
    {
        AssignButtonFunction();
    }

    private void AssignButtonFunction()
    {
        renovateButton.onClick.AddListener(() =>
        {
            var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            feedbackManager.PlayUIButtonSound(isCloseButton: true);

            OnRenovationButtonClicked signal = new();
            signalManager.SendSignal(signal);
            signalManager?.SendSignal<FTUEActionListenerSignal>(null);

            CloseRenovationUI();
        });

        closeButton.onClick.AddListener(() =>
        {
            var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            feedbackManager.PlayUIButtonSound(isCloseButton: true);

            CloseRenovationUI();
        });
    }

    public void OpenPanel()
    {
        templeUpgradeManager ??= ServiceLocator.GetService<TempleUpgradeManager>();

        SetLevelTexts();

        SetUpgradeImages();

        SetUpgradeTimeText();

        SetupUnlockFacilities();

        this.gameObject.SetActive(true);
        signalManager.SendSignal<HideHandTap>(null);
    }

    private void SetLevelTexts()
    {
        gameData = SaveSystemHelper.GameData.Data;

        int currentDivintyLevel = gameData.divinityLevel;
        int nextDivinityLevel = (gameData.divinityLevel + 1);

        currentDivinityLevelText.text = currentDivintyLevel.ToString();
        nextDivinityLevelText.text = nextDivinityLevel.ToString();
    }

    private void SetUpgradeImages()
    {
        gameData = SaveSystemHelper.GameData.Data;

        int currentDivintyLevel = gameData.divinityLevel;
        int nextDivinityLevel = (gameData.divinityLevel + 1);

        if (templeImages && currentTempleUpgradeSprite)
        {
            currentTempleUpgradeSprite.sprite = templeImages.GetUpgradeSpriteBasedOnFacilityDirection(FacilityDirections.DOWN, currentDivintyLevel, true);
        }

        if (templeImages && nextTempleUpgradeSprite)
        {
            nextTempleUpgradeSprite.sprite = templeImages.GetUpgradeSpriteBasedOnFacilityDirection(FacilityDirections.DOWN, nextDivinityLevel, true);
        }
    }

    private void SetupUnlockFacilities()
    {
        gameData = SaveSystemHelper.GameData.Data;
        int nextDivinityLevel = gameData.divinityLevel + 1;

        //if (nextDivinityLevel == GameManager.MAX_DIVNITY_LEVEL)
        //{
            
        //}

        FacilityUnlockBasedOnDivinityLevel facilityUnlockForNextDivinity =
            facilityUnlockConfigImages.facilityUnlockBasedOnDivinityLevel
                .FirstOrDefault(t => t.divinityLevel == nextDivinityLevel);

        if (facilityUnlockForNextDivinity == null || nextDivinityLevel == GameManager.MAX_DIVNITY_LEVEL)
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
        SetupUnlockBoosters(nextDivinityLevel);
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

    private void SetUpgradeTimeText()
    {
        var gameData = SaveSystemHelper.GameData.Data;
        int totalSeconds = templeUpgradeManager.TempleUpgradeTimeConfig.ReturnUpgradeTimeBasedOnDivinity(gameData.divinityLevel);

        int hours = Mathf.FloorToInt(totalSeconds / 3600);
        int minutes = Mathf.FloorToInt((totalSeconds % 3600) / 60);
        int seconds = Mathf.FloorToInt(totalSeconds % 60);

        timeText.text = hours > 0 ? $"{hours}H:{minutes}M" :
                     minutes > 0 ? $"{minutes}M" :
                     $"{seconds}S";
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

	private void CloseRenovationUI() => this.gameObject.SetActive(false);
}

public class OnRenovationButtonClicked
{

}

public class OpenRenovationUISignal
{

}