using UnityEngine;
using UnityEngine.UI;

using TMPro;

using DG.Tweening;

using NaughtyAttributes;

using Utils.ServiceLocator;
using Utils.Signals;
using Nukebox.Games.Facilities.Facilities;
using System;

public class FacilityWorldUIHandler : MonoBehaviour
{
    [Header("Capacity UI Holders: ")]
    [SerializeField] private Slider capacitySlider;
    [SerializeField] private TextMeshProUGUI capacityCountTextMesh;

    [Header("Timer UI Holders: ")]
    [SerializeField] private Image timerFillImage;

    [Header("Do Tween Configs: ")]
    [SerializeField] private DoTweenBasicConfig sliderValueTweenConfig;
    [SerializeField] private DoTweenBasicConfig timerTweenConfig;

    [SerializeField] private Facility facility;

    //Shows the below variables in inspector only if the facility is Bhojanalaya.
    private bool IsBhojanalaya() => facility is Bhojanalaya;
    [Header("Phase Images: ")]
    [ShowIf("IsBhojanalaya")]
    [SerializeField] private Sprite waitingPhase;
    [ShowIf("IsBhojanalaya")]
    [SerializeField] private Sprite servingPhase;
    [ShowIf("IsBhojanalaya")]
    [SerializeField] private Sprite cleaningPhase;

    [Header("Icon and Slider: ")]
    [ShowIf("IsBhojanalaya")]
    [SerializeField] private Image iconHolder;
    [ShowIf("IsBhojanalaya")]
    [SerializeField] private GameObject capacityBar;

    [SerializeField] private TempleUpgradeManager templeUpgradeManager;
    private ISignalManager signalManager;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
        signalManager?.AddListener<OnRenovationProgress>(UpdateSlider);
    }

    private void OnDestroy()
    {
        signalManager?.RemoveListener<OnRenovationProgress>(UpdateSlider);
    }

    public void Initialize(Facility facility)
    {
        this.facility = facility;

        if (facility != null && facility is not Temple)
        {
            OnInitialized();
        }

        if(facility is Temple)
        {
            templeUpgradeManager = ServiceLocator.GetService<TempleUpgradeManager>();
        }
    }

    public void OnInitialized()
    {
        UpdateFillAmount();

        UpdateCapacityUI();
    }

    private void UpdateSlider(OnRenovationProgress onRenovation)
    {
        UpdateFillAmount(onRenovation.progress);
    }

    #region Capacity Slider and Text Update
    public void UpdateCapacityUI()
    {
        UpdateCapacityTextUI();
        UpdateCapacitySliderValue();
    }

    private void UpdateCapacityTextUI() 
    {
        if (capacityCountTextMesh && facility)
        {
            capacityCountTextMesh.text = $"{facility.CurrentCapacityCount}/{facility.MaxCapacityCount}";
        }
    }

    private void UpdateCapacitySliderValue()
    {
        if (capacitySlider && facility)
        {
            float currentValue = (float)facility.CurrentCapacityCount / facility.MaxCapacityCount;

            capacitySlider.DOValue(currentValue, sliderValueTweenConfig.Duration).SetEase(sliderValueTweenConfig.EaseType);
        }
    }
    #endregion

    public void UpdateFillAmount(float currentElapsedTime = 0)
    {
        if (timerFillImage && facility)
        {
            timerFillImage.fillAmount = currentElapsedTime;
        }
    }

    public void UpdatePhaseUI(BhojanalayaPhase currentPhase)
    {
        iconHolder.sprite = ReturnSpriteBasedOnPhase(currentPhase);

        capacityBar.SetActive(currentPhase == BhojanalayaPhase.Processing);
    }

    private Sprite ReturnSpriteBasedOnPhase(BhojanalayaPhase currentPhase)
    {
        return currentPhase switch
        {
            BhojanalayaPhase.Processing => waitingPhase,
            BhojanalayaPhase.Serving => servingPhase,
            BhojanalayaPhase.Cleaning => cleaningPhase,
            _ => iconHolder.sprite
        };
    }
}