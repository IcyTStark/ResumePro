using TMPro;
using UnityEngine;
using UnityEngine.UI;

using Utils.Signals;
using Utils.ServiceLocator;
using NaughtyAttributes;
using Nukebox.Games.Localization.Implementation;
using Nukebox.Games.Localization.Core;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.View.Time;
using System;
using Nukebox.Games.Core;
using PrimaryMeta;
using Nukebox.Games.Analytics.Core;

public class RathyatraBottomHUD : MonoBehaviour
{
    [Header("Text References: ")]
    [SerializeField] private TextMeshProUGUI headingText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private TextMeshProUGUI sliderText;
    [SerializeField] private TextMeshProUGUI multiplierText;

    [Header("Image References: ")]
    [SerializeField] private Image rathFacilityImage;
    [SerializeField] private Image rathstartImage;

    [Header("Sprite References: ")]
    [SerializeField] private Sprite foundationRath;
    [SerializeField] private Sprite divineRath;

    [Header("Button References: ")]
    [SerializeField] private Button rathEnterButton;
    [SerializeField] private Button rathStartButton;
    [SerializeField] private Button closeButton;

    [Header("Progress Bar References: ")]
    [SerializeField] private Slider rathCircleSlider;

    [ReadOnly][SerializeField] private RathyatraConfig rathyatraConfig;

    Rathyatra rathyatra;

    private ISignalManager signalManager;
    private ILocalizationService localizationService;

    private CameraMovement camera;

    private void Awake()
    {
        AssignButtonListeners();
    }

    private void OnEnable()
    {
        signalManager ??= ServiceLocator.GetService<ISignalManager>();
        signalManager?.AddListener<CloseRathyatraBottomHUDSignal>(CloseUIThroughSignal);

        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += OnLanguageChange;
    }

    private void OnLanguageChange()
    {
        SetHeading();
        SetDescription();
        SetMultiplier();
    }

    private void OnDisable()
    {
        signalManager?.AddListener<CloseRathyatraBottomHUDSignal>(CloseUIThroughSignal);

        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= OnLanguageChange;
    }

    private void Initialize()
    {
        signalManager ??= ServiceLocator.GetService<ISignalManager>();

        rathyatra = ServiceLocator.GetService<Rathyatra>();

        rathyatraConfig ??= Resources.Load<RathyatraConfig>("RathyatraConfig");

        localizationService ??= LocalizationManager.Instance.Service;

        camera ??= ServiceLocator.GetService<CameraMovement>();
    }

    private void AssignButtonListeners()
    {
        rathEnterButton.onClick.AddListener(EnterRath);
        rathStartButton.onClick.AddListener(MoveRath);
        closeButton.onClick.AddListener(CloseUI);
    }

    private void EnterRath()
    {
        OpenAaratiMenu signal = new()
        {
            templeType = TempleType.Rath_Yatra
        };

        signalManager?.SendSignal(signal);

        CloseUI();

        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.UiButtonClick, AnalyticsProviders.Firebase, new AnalyticsParameter("pop_up", "enter_rath"));

    }

    private void MoveRath()
    {
        if (rathyatra != null)
        {
            rathyatra.MoveRath();

            CloseUI();

            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.UiButtonClick, AnalyticsProviders.Firebase, new AnalyticsParameter("pop_up", "start_rath"));
        }
    }

    public void SetupUI()
    {
        if (gameObject.activeInHierarchy)
            return;

        Initialize();

        SetHeading();

        SetDescription();

        SetMultiplier();

        SetSliderAndValue();

        SetRathImage();

        gameObject.SetActive(true);

        camera.HandleCameraLockState(true);
    }

    private void SetHeading()
    {
        bool isDivineRath = rathyatra.RathyatraLevel > 0;

        string titleLocaKey = isDivineRath ? "Rath_Yatra_Popup_Title_Divine" : "Rath_Yatra_Popup_Title_Found";

        //Set Heading
        var heading = localizationService.Get(titleLocaKey, headingText);

        if (headingText != null)
            headingText.text = heading;
    }

    private void SetDescription()
    {
        bool isDivineRath = rathyatra.RathyatraLevel > 0;

        string descriptionLocaKey = isDivineRath ? "Rath_Yatra_Popup_Desc_Divine" : "Rath_Yatra_Popup_Desc_Found";

        //Set Heading
        var description = localizationService.Get(descriptionLocaKey, descriptionText);

        if (descriptionText != null)
            descriptionText.text = description;
    }

    private void SetMultiplier()
    {
        string multiplierKey = "Rath_Yatra_Popup_Yatra_Mul";

        var multiplier = localizationService.Get(multiplierKey, multiplierText);

        var numberOfCirclesCompleted = rathyatra.RathCirclesCompleted;

        if(numberOfCirclesCompleted == 0)
        {
            numberOfCirclesCompleted = 1;
        }

        multiplierText.text = SafeFormatter.TryFormat(multiplier, numberOfCirclesCompleted);
    }

    private void SetSliderAndValue()
    {
        var currentCircleCount = rathyatra.RathCirclesCompleted;
        var totalCircleCount = rathyatraConfig.NumberOfRounds;

        sliderText.text = $"{currentCircleCount}/{totalCircleCount}";
        rathCircleSlider.value = (float)currentCircleCount / totalCircleCount;
    }

    private void SetRathImage()
    {
        bool isDivineRath = rathyatra.RathyatraLevel > 0;

        if (divineRath == null || foundationRath == null || rathFacilityImage == null)
            return;

        rathFacilityImage.sprite = isDivineRath ? divineRath : foundationRath;
    }

    private void CloseUIThroughSignal(CloseRathyatraBottomHUDSignal signal)
    {
        CloseUI();
    }

    private void CloseUI()
    {
        gameObject.SetActive(false);

        camera.HandleCameraLockState(false);
    }
}

public class CloseRathyatraBottomHUDSignal
{

}
