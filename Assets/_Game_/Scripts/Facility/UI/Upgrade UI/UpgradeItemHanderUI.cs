using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using UnityEngine.UI;
using TMPro;

using Utils.ServiceLocator;
using Utils.Signals;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;
using Nukebox.Games.Mission.ScriptableObjects;

public abstract class UpgradeItemHanderUI : MonoBehaviour
{
    public MissionButtonType missionButtonType;
    protected const string buttonDisabledHexCode = "#989898";
    protected const string buttonEnabledHexCode = "#5CB865";

    [SerializeField] protected Image buttonColor;
    [SerializeField] protected GameObject disabledGameObject;

    [Header("Slider References: ")]
    [SerializeField] protected Slider progressionSlider;

    [Header("Button References: ")]
    [SerializeField] protected Button buyButton;

    [Header("Text References: ")]
    [SerializeField] protected TextMeshProUGUI upgradeCostText;
    [SerializeField] protected TextMeshProUGUI currentUpgradeInformationText;
    [SerializeField] protected TextMeshProUGUI nextUpgradeInformationText;
    [SerializeField] protected TextMeshProUGUI maxLevelText;

    [SerializeField] protected GameObject arrow;

    [Header("Progress Update config SO: ")]
    [SerializeField] protected DoTweenBasicConfig facilityUpgradeDoTweenConfig;

    protected virtual string UpgradeTextTemplate => "Serve Time: {0} <color=#5cb865>-> {1}</color>";

    protected Facility facility;

    protected ISignalManager signalManager;

    protected FeedbackManager feedbackManager;

    public virtual void Initialize(Facility facility)
    {
        feedbackManager ??= ServiceLocator.GetService<FeedbackManager>();

        signalManager ??= ServiceLocator.GetService<ISignalManager>();

        this.facility = facility;

        SetSliderValue(true);

        SetButtonOnClick();

        SetNextUpgradeText();

        SetPunyaUpgradeCost();

        HandleButtonColor();
    }

    private void Start()
    {
        signalManager?.AddListener<OnEconomyUpdatedSignal>(HandleButtonColor);
    }

    private void OnDestroy()
    {
        signalManager?.AddListener<OnEconomyUpdatedSignal>(HandleButtonColor);
    }

    private void OnEnable()
    {
    }

    private void OnDisable()
    {
    }

    protected abstract void HandleButtonColor(OnEconomyUpdatedSignal onEconomyUpdatedSignal = null);

    protected abstract void SetSliderValue(bool isFromInitialize = false);

    protected virtual void SetButtonOnClick()
    {
        
    }

    protected abstract void SetNextUpgradeText();

    protected abstract void SetPunyaUpgradeCost();

    public void Reset()
    {
        this.gameObject.SetActive(false);

        //Reset Buy Button
        buyButton.onClick.RemoveAllListeners();
        buyButton.interactable = true;

        //Reset Slider
        progressionSlider.value = 0;
    }

    public bool HasEnoughPunya()
    {
        var punyaCollection = EconomyManager.Instance.GetCurrencyAmountRaw(CurrencyType.punya);
        var cost = new MantissaExponent(facility.CurrentCapacityUpgradeAmount, 0);

        bool hasEnoughPunya = punyaCollection.IsGreaterThanOrEqual(cost);

        return hasEnoughPunya;
    }
}