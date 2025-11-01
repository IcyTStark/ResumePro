using Nukebox.Games.MissionSystem;
using UnityEngine;

using DG.Tweening;

using Utils.ServiceLocator;
using Utils.Signals;
using Nukebox.Games.Core;
using UnityEngine.UI;
using Nukebox.Games.IAP;
using NaughtyAttributes;
using System.Linq;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.Feature.SaadhuRudraModule.Data;
using Nukebox.Games.Ads.Providers;
using Nukebox.Games.StaticCoroutineScheduler;
using Nukebox.Games.ComeBackAarthi;

public class MainMenuUI : MonoBehaviour
{
    [Header("Cached References: ")]
    [SerializeField] private FacilityUpgradeHandler facilityUpgradeHandler;
    [SerializeField] private MandirUpgradeHandler mandirUpgradeHandler;
    [SerializeField] private PunyaWatchAd watchAdPopUp;
    [SerializeField] private RenovationUIManager renovationUIManager;
    [SerializeField] private RenovationCompleteUIManager renovationCompleteUIManager;
    [SerializeField] private SpecialMissionManagerUI specialMissionManagerUI;
    [SerializeField] private SettingsMenu settingsMenu;
    [SerializeField] private GameCompletionManager gameCompletionManager;
    [SerializeField] private GaneshaUIController ganeshaUIController;

    [Header("Mission Animation Reference: ")]
    [SerializeField] private RectTransform canvasRect;
    [SerializeField] private RectTransform specialMissionRectTransform;
    [SerializeField] private DoTweenBasicConfig slideConfig;

    [SerializeField] private Button noAds;
    [SerializeField] private GameObject HUDGameobject;

    private ISignalManager signalManager;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    private void Start()
    {
    }

    private void OnEnable()
    {
        AddListeners();
        Debug.Log("[Banner] Main Menu OnEnable");
#if IronSourceProvider
        StaticCoroutineScheduler.Schedule(() =>
        {
            Debug.Log("[Banner] Main Menu OnEnable Invoke");
            if (IronSourceProvider.bannerAdsLoaded)
            {
                Debug.Log("[Banner] Main Menu bannerAdsLoaded");
                if (!ComeBackAarthiScreen.Instance.IsComeBackAarthiPlaying)
                    AdsManager.Instance.ShowAd("banner");

                if(!GenericAartiScreenController.DoingAarti)
                {
                    AdsManager.Instance.ShowAd("banner");
                }
            }
            else
            {
                IronSourceProvider.OnMainMenuInitializeBannerAds += () =>
                {
                    if (!ComeBackAarthiScreen.Instance.IsComeBackAarthiPlaying)
                        AdsManager.Instance.ShowAd("banner");

                    if (!GenericAartiScreenController.DoingAarti)
                    {
                        AdsManager.Instance.ShowAd("banner");
                    }
                };
            }

        }, 4f);
#endif
    }

    private void OnDisable()
    {
        RemoveListeners();
    }

    private void SlideSpecialMissionPanel(SlideSpecialMissionSignal signal)
    {
        float finalPosition = signal.slideMission ? -specialMissionRectTransform.rect.width : specialMissionRectTransform.rect.width / 2;

        specialMissionRectTransform.DOAnchorPosX(finalPosition, slideConfig.Duration)
            .SetEase(slideConfig.EaseType);
    }

    private void AddListeners()
    {
        //To Open A Facility Panel
        signalManager.AddListener<OpenFacilityUpgradeUISignal>(OpenFacilityUpgradeUI);
        signalManager.AddListener<SlideSpecialMissionSignal>(SlideSpecialMissionPanel);
        signalManager.AddListener<OpenMandirUpgradeUISignal>(OpenMandirUpgradeUI);
        signalManager.AddListener<OpenWatchAdUISignal>(OpenAdWatchUI);
        signalManager.AddListener<OpenRenovationUISignal>(OpenRenovationUI);
        signalManager.AddListener<OnTempleUpgradeAnimationCompleteSignal>(OpenRenovationCompleteUI);
        signalManager.AddListener<OpenSpecialMissionPopUpSignal>(OpenSpecialMissionPopUp);
        signalManager.AddListener<OpenGameOverUISignal>(OpenGameOverPopUp);
        signalManager.AddListener<OnGaneshaFacilityClickedSignal>(OpenMandirGaneshaUI);

        //signalManager.AddListener<OnMissionDataUpdatedSignal>(CheckForSpecialMission); //Note: Commented out because special mission auto surface is not required
        noAds.onClick.AddListener(OpenRemoveAdsPopup);
        FTUEManager.SignalBus += OpenShoeLocker;//ClickedOnSprite
        FTUEManager.SignalBus += OpenMandirUIAfterRenovate;
        FTUEManager.SignalBus += HideHUD;
        FTUEManager.SignalBus += ShowHUD;
        FTUEManager.SignalBus += OpenMandir;//ClickedOnSprite
        FTUEManager.SignalBus += OpenWashArea;//ClickedOnSprite

    }

    private void RemoveListeners()
    {
        signalManager.RemoveListener<OpenFacilityUpgradeUISignal>(OpenFacilityUpgradeUI);
        signalManager.RemoveListener<SlideSpecialMissionSignal>(SlideSpecialMissionPanel);
        signalManager.RemoveListener<OpenMandirUpgradeUISignal>(OpenMandirUpgradeUI);
        signalManager.RemoveListener<OpenWatchAdUISignal>(OpenAdWatchUI);
        signalManager.RemoveListener<OpenRenovationUISignal>(OpenRenovationUI);
        signalManager.RemoveListener<OnTempleUpgradeAnimationCompleteSignal>(OpenRenovationCompleteUI);
        signalManager.RemoveListener<OpenSpecialMissionPopUpSignal>(OpenSpecialMissionPopUp);
        //signalManager.RemoveListener<OnMissionDataUpdatedSignal>(CheckForSpecialMission); //Note: Commented out because special mission auto surface is not required
        signalManager.RemoveListener<OpenGameOverUISignal>(OpenGameOverPopUp);
        signalManager.RemoveListener<OnGaneshaFacilityClickedSignal>(OpenMandirGaneshaUI);

        noAds.onClick.RemoveListener(OpenRemoveAdsPopup);
        FTUEManager.SignalBus -= OpenMandirUIAfterRenovate;
        FTUEManager.SignalBus -= HideHUD;
        FTUEManager.SignalBus -= ShowHUD;
    }

    private void OpenMandirGaneshaUI(OnGaneshaFacilityClickedSignal signal)
    {
        ganeshaUIController.SetupUI();
    }

    private void OpenMandir(string obj)
    {
        if (obj == "ClickedOnSprite_Temple")
        {
            FTUEManager.SignalBus -= OpenMandir;//ClickedOnSprite
            OpenMandirUpgradeUI(null);
        }
    }

    private void OpenShoeLocker(string obj)
    {
        if (obj == "ClickedOnSprite_ShoeLockerFacility")
        {
            FTUEManager.SignalBus -= OpenShoeLocker;//ClickedOnSprite
            var facilityManager = ServiceLocator.GetService<FacilityManager>();
            var facility = facilityManager?.AvailableFacilities?.FirstOrDefault(x => x.FacilityType == FacilityTypes.SHOELOCKER && x.FacilityInstanceCount == 1) ?? null;
            signalManager.SendSignal<OpenFacilityUpgradeUISignal>(new OpenFacilityUpgradeUISignal
            {
                facilityToUpgrade = facility
            });
        }
    }

    private void OpenWashArea(string obj)
    {
        if (obj == "ClickedOnSprite_WashArea")
        {
            FTUEManager.SignalBus -= OpenWashArea;//ClickedOnSprite
            var facilityManager = ServiceLocator.GetService<FacilityManager>();
            var facility = facilityManager?.AvailableFacilities?.FirstOrDefault(x => x.FacilityType == FacilityTypes.WASHAREA && x.FacilityInstanceCount == 1) ?? null;
            signalManager.SendSignal<OpenFacilityUpgradeUISignal>(new OpenFacilityUpgradeUISignal
            {
                facilityToUpgrade = facility
            });
        }
    }

    private void ShowHUD(string id)
    {
        if (id == "ShowHUD")
        {
            HUDGameobject.SetActive(true);
        }
    }

    private void HideHUD(string id)
    {
        if (id == "HideHUD")
        {
            HUDGameobject.SetActive(false);
        }
    }

    private void OpenRemoveAdsPopup()
    {
        signalManager?.SendSignal<ShowRemoveAdsIAP>();
    }

    private void OpenFacilityUpgradeUI(OpenFacilityUpgradeUISignal facility)
    {
        facilityUpgradeHandler.InitializePanelBasedOnFacilityType(facility.facilityToUpgrade, facility.numberOfUpgrades);
    }

    private void OpenMandirUIAfterRenovate(string signalId)
    {
        if (signalId == "OpenMandir")
        {
            OpenMandirUpgradeUI(null);
        }
    }

    public void OpenSettingsMenu()
    {
        var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
        if (!ftueManager.IsSequenceCompleted("sequence6"))
            return;
        settingsMenu.InitializeAndOpen();
    }

    int i = 0;
    [Button]
    public void LogErrorMessage()
    {
        i++;
        Debug.LogError("Helllo.... " + i);
        settingsMenu = null;
        settingsMenu.InitializeAndOpen();
    }


    private void OpenMandirUpgradeUI(OpenMandirUpgradeUISignal signal)
    {
        //var _signal = new OpenSaadhuRudraPopupSignal();
        //signalManager?.SendSignal(_signal);
        //mandirUpgradeHandler.InitializeAndOpen();
    }

    private void OpenAdWatchUI(OpenWatchAdUISignal signal)
    {
        watchAdPopUp.OpenAndInitialize(signal.openType, signal.popUpContent);
    }

    private void OpenRenovationUI(OpenRenovationUISignal signal)
    {
        renovationUIManager.OpenPanel();
    }

    private void OpenRenovationCompleteUI(OnTempleUpgradeAnimationCompleteSignal signal)
    {
        //var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();

        //if (ftueManager.IsRunning)
        //{
        //    ftueManager.OnFTUEFinished += ShowRenovationCompleteScreen;
        //}
        //else
        //{
        renovationCompleteUIManager.OpenPanel();
        //  }
    }

    private void ShowRenovationCompleteScreen()
    {
        var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
        ftueManager.OnFTUEFinished -= ShowRenovationCompleteScreen;
        renovationCompleteUIManager.OpenPanel();
    }

    //Note: Commented out because special mission auto surface is not required
    //private void CheckForSpecialMission(OnMissionDataUpdatedSignal signal)
    //{
    //    if (HasSpecialMission())
    //    {
    //        OpenSpecialMissionPopUp();
    //    }
    //}

    private void OpenGameOverPopUp(OpenGameOverUISignal signal)
    {
        gameCompletionManager.InitializeAndOpen();
    }

    private bool HasSpecialMission()
    {
        var missionListener = GameMissionListener.Instance;
        var specialMission = missionListener.MissionManagerLong.SpecialMission;

        return specialMission != null;
    }

    private void OpenSpecialMissionPopUp(OpenSpecialMissionPopUpSignal signal = null)
    {
        specialMissionManagerUI.InitializeAndOpen();
    }
}

public class OpenGameOverUISignal
{

}

public class OpenFacilityUpgradeUISignal
{
    public Facility facilityToUpgrade;
    public int numberOfUpgrades;
}

public class OnRathIntroductionSignal
{

}

public class OpenMandirUpgradeUISignal
{

}

public class OpenSpecialMissionPopUpSignal
{

}

public class OnTempleUpgradeAnimationCompleteSignal
{

}

public class OpenWatchAdUISignal
{
    public OpenType openType;
    public WatchAdPopUpContent popUpContent;
}

public class OnMissionDataUpdatedSignal
{

}

public class SlideSpecialMissionSignal
{
    public bool slideMission;
}

public class BringInHUDSignal
{
    public bool moveOutHUD;
}