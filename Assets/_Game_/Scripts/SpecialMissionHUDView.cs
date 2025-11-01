using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Utils.ServiceLocator;
using Utils.Signals;
using Nukebox.Games.MissionSystem;
using Nukebox.Games.MissionSystem.Interfaces;
using System;

using DG.Tweening;
using Nukebox.Games.Localization.Mono;
using PrimaryMeta;
using Nukebox.Games.RemoteConfig;
using Nukebox.Games.Actions;
using System.Linq;
using Nukebox.Games.MissionSystem.UI;
using Nukebox.Games.CurrencyManager.Utilities;

public class SpecialMissionHUDView : MonoBehaviour
{
    [SerializeField] private GameObject specialMissionProgressHUDItem;
    [SerializeField] private MandirDutiesPopupView mandirDutiesPopupView;
    [SerializeField] private TextMeshProUGUI rewardAmountText;

    [Header("Slider Reference: ")]
    [SerializeField] private Slider progressSlider;

    [Header("Text References: ")]
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private TextMeshProUGUI missionHeadingText;

    [Header("Button References: ")]
    [SerializeField] private Button hudButton;

    [Header("DoTween Config")]
    [SerializeField] private DoTweenBasicConfig sliderConfig;

    private ISignalManager signalManager;
    private IMission<long> specialMission;

    private FacilityPlacementManager facilityPlacementManager;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
        AssignButtonReference();
    }

    private void AssignButtonReference()
    {
        hudButton.onClick.AddListener(()=>
        {
            OnSpecialMissionHudClicked();
        });
    }

    private void OnSpecialMissionHudClicked()
    {
#if SANDBOX_BUILD || UNITY_EDITOR
        if (DebugMenu.skipMissionOnClick)
        {
            GameMissionListener.Instance.MissionManagerLong.ForceCompleteSpecificMission(specialMission);
            return;
        }

        if (DebugGameModifiers.skipMissionOnClick)
        {
            GameMissionListener.Instance.MissionManagerLong.ForceCompleteSpecificMission(specialMission);
            return;
        }
#endif

        var missionConfig = GameMissionListener.Instance.MissionConfig;
        var mission = missionConfig.Missions.Find(m => m.Id == specialMission.Id);

        facilityPlacementManager ??= FindFirstObjectByType<FacilityPlacementManager>();

        mandirDutiesPopupView.ClosePopup();
        if (!string.IsNullOrEmpty(mission.facilityType))
        {
            if (Enum.TryParse(mission.facilityType, out FacilityTypes facilityType))
            {
                // NEW: Get facility button from DynamicFacilityMapping
                var facilityButtons = facilityPlacementManager.GetDynamicFacilityMapping().GetFacilityUnlockButtons();
                var facilityButton = facilityButtons.Find(x => x.FacilityType == facilityType);

                if (facilityButton != null)
                {
                    GameObject facilityObject = facilityButton.gameObject;
                    var camera = ServiceLocator.GetService<CameraMovement>();
                    camera.PanCameraToTargetDestination(facilityObject.transform, 15, true, () =>
                    {
                        signalManager.SendSignal(new OpenSpecialMissionPopUpSignal());
                        signalManager.SendSignal<EnablePanZoomSignal>();
                    });
                }
                else
                {
                    signalManager.SendSignal(new OpenSpecialMissionPopUpSignal());
                }
            }
            else
            {
                signalManager.SendSignal(new OpenSpecialMissionPopUpSignal());
            }
        }
        else
        {
            signalManager.SendSignal(new OpenSpecialMissionPopUpSignal());
        }
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnMissionDataUpdatedSignal>(SetupUI);
        signalManager.AddListener<OnMissionCompleteSignal>(OnMissionCompleted);

        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += LanguageProvider_OnLanguageChanged;
        SetupUI();
    }

    private void LanguageProvider_OnLanguageChanged()
    {
        UpdateText();
    }

    private void UpdateText()
    {
        if (specialMission == null)
            return;
        string titleLocalizedValue = LocalizationManager.Instance.Service.Get(specialMission.TitleLocalizationKey, missionHeadingText);
        if (titleLocalizedValue.Contains("{0}"))
        {
            titleLocalizedValue = titleLocalizedValue.Replace("{0}", specialMission.TargetValue.ToString());
        }
        missionHeadingText.text = string.IsNullOrEmpty(titleLocalizedValue) ? specialMission.Name : titleLocalizedValue;
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<OnMissionDataUpdatedSignal>(SetupUI);
        signalManager.RemoveListener<OnMissionCompleteSignal>(OnMissionCompleted);

        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= LanguageProvider_OnLanguageChanged;
    }

    private void Start()
    {
        SetupUI();
    }

    private void SetupUI(OnMissionDataUpdatedSignal signal = null)
    {
        GetSpecialMission();

        if (specialMission == null)
        {
            SetMissionHUDActive(false);
            return;
        }
        string amount = NumberFormatter.Format(specialMission.RewardAmount, NumberFormatMode.Indian);

        rewardAmountText.text = amount;
        if (!specialMission.IsClaimed)
        {
            SetMissionHUDActive(true);
            UpdateText();
            SubscribeMissionEvents();
            UpdateProgress();
        }
        else
        {
            OnMissionCompleted();
        }
    }

    private void OnMissionCompleted(OnMissionCompleteSignal signal = null)
    {
        if(specialMission != null && specialMission.IsClaimed)
        {
            specialMission = null;
            SetMissionHUDActive(false);
        }
    }

    private void GetSpecialMission()
    {
        specialMission = GameMissionListener.Instance?.MissionManagerLong?.SpecialMission;
    }

    private void SubscribeMissionEvents()
    {
        if (specialMission == null) return;
        //specialMission.OnMissionProgressed -= SpecialMission_OnMissionProgressed; // Prevent duplicate subscriptions
        specialMission.OnMissionProgressed += SpecialMission_OnMissionProgressed;
    }

    private void UnsubscribeMissionEvents()
    {
        if (specialMission == null) return;
        specialMission.OnMissionProgressed -= SpecialMission_OnMissionProgressed;
    }

    private void SpecialMission_OnMissionProgressed(IMission<long> mission)
    {
        UpdateProgress();
    }

    private void UpdateProgress()
    {
        if (specialMission == null) return;
        UpdateProgressText();
        UpdateProgressSlider();
    }

    private void UpdateProgressText()
    {
        progressText.text = $"{specialMission.CurrentProgress}/{specialMission.TargetValue}";
    }

    private void UpdateProgressSlider()
    {
        float specialMissionCurrentProgress = Mathf.Clamp01((float)specialMission.CurrentProgress / specialMission.TargetValue);

        progressSlider.DOValue(specialMissionCurrentProgress, sliderConfig.Duration).SetEase(sliderConfig.EaseType).OnComplete(() =>
        {
            if (progressSlider.value >= 1f)
            {
                signalManager.SendSignal(new OpenSpecialMissionPopUpSignal());
            }
        });  
    }

    private void SetMissionHUDActive(bool isActive)
    {
        specialMissionProgressHUDItem.SetActive(isActive);
        if (!isActive) UnsubscribeMissionEvents();
    }
}