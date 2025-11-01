using Nukebox.Games.MissionSystem;
using Nukebox.Games.MissionSystem.Interfaces;
using Nukebox.Games.MissionSystem.UI;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

using TMPro;
using UnityEngine.UI;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.MissionSystem.Core;
using Nukebox.Games.Localization.Mono;
using System.Reflection;
using System;
using Nukebox.Games.CurrencyManager.Utilities;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.Mission.Manager;

public class SpecialMissionManagerUI : MonoBehaviour
{
    private IMission<long> specialMission;

    private ISignalManager signalManager;

    [Header("Text References: ")]
    [SerializeField] private TextMeshProUGUI headingText;
    [SerializeField] private TextMeshProUGUI descriptionText;

    [SerializeField] private TextMeshProUGUI missionNameText;
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private TextMeshProUGUI rewardText;

    [Header("Slider References: ")]
    [SerializeField] private GameObject progressSliderParent;
    [SerializeField] private Slider progressSlider;

    [Header("Button References: ")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button closeButton;

    private MissionManager<long> MissionManagerLong;

    private void Awake()
    {
        AssignButtonFunctions();
    }

    private void AssignButtonFunctions()
    {
        closeButton.onClick.AddListener(() =>
        {
            var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            feedbackManager.PlayUIButtonSound(isCloseButton: true);

            CloseUI();
        });
    }

    private void OnEnable()
    {
        //signalManager.AddListener<OnDivinityLevelIncreased>();
        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += UpdateAllText;
        var signalManager = ServiceLocator.GetService<ISignalManager>();
        signalManager.SendSignal<HideHandTap>(null);
    }

    private void OnDisable()
    {
        //signalManager.RemoveListener<OnDivinityLevelIncreased>();
        LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= UpdateAllText;
    }

    private void UpdateAllText()
    {
        UpdateText();
    }

    public void InitializeAndOpen()
    {
        signalManager ??= ServiceLocator.GetService<ISignalManager>();

        MissionManagerLong ??= GameMissionListener.Instance.MissionManagerLong;
        specialMission = MissionManagerLong.SpecialMission;

        SetupUI();

        gameObject.SetActive(true);
    }

    private void SetupUI()
    {
        HandleContinueButton();

        HandleCloseButton();

        progressSliderParent.SetActive(!specialMission.IsCompleted);

        if (!specialMission.IsCompleted)
        {
            string nameLocalizedValue = LocalizationManager.Instance.Service.Get(specialMission.TitleLocalizationKey, missionNameText);
            if (nameLocalizedValue.Contains("{0}"))
            {
                nameLocalizedValue = nameLocalizedValue.Replace("{0}", specialMission.TargetValue.ToString());
            }
            missionNameText.text = nameLocalizedValue;
            UpdateProgress();
        }
        UpdateText();
        var currencyCollection = new MantissaExponent(specialMission.RewardAmount, 0);
        rewardText.text = NumberFormatter.Format(currencyCollection, NumberFormatMode.Indian); //specialMission.RewardAmount.ToString();
    }

    private void UpdateText()
    {
        descriptionText.text = specialMission.IsCompleted ? LocalizationManager.Instance.Service.Get(specialMission.SuccessDescription, descriptionText) : LocalizationManager.Instance.Service.Get(specialMission.Description, descriptionText);

        string titleLocalizedValue = LocalizationManager.Instance.Service.Get(specialMission.SpecialMissionTitle, headingText);
        if (titleLocalizedValue.Contains("{0}"))
        {
            titleLocalizedValue = titleLocalizedValue.Replace("{0}", specialMission.TargetValue.ToString());
        }
        headingText.text = titleLocalizedValue;
    }

    private void HandleContinueButton()
    {
        //Continue Button

        TextMeshProUGUI continueButtonTextMesh = continueButton.GetComponentInChildren<TextMeshProUGUI>();

        var buttonText = specialMission.IsCompleted ?
            LocalizationManager.Instance.Service.Get("UI_Buton_Claim", continueButtonTextMesh) :
            LocalizationManager.Instance.Service.Get("Offline_continue", continueButtonTextMesh);

        continueButtonTextMesh.text = buttonText;

        continueButton.onClick.RemoveAllListeners();
        continueButton.onClick.AddListener(() =>
        {
            var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            feedbackManager.PlayUIButtonSound();

            if (specialMission.IsCompleted)
            {
                ClaimSpecialMissionReward();
            }
            else
            {
                CloseUI();
            }
        });
    }

    private void ClaimSpecialMissionReward()
    {
        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        feedbackManager.PlayAudioClip("Punya");

        EconomyManager.Instance.AddCurrency(Nukebox.Games.CurrencySystem.Enum.CurrencyType.punya, specialMission.RewardAmount);

        MissionManagerLong.ClaimReward(specialMission.Id);

        var missionCompletedSignal = new OnMissionCompleteSignal();
        signalManager?.SendSignal(missionCompletedSignal);

        CloseUI();
    }

    private void HandleCloseButton()
    {
        closeButton.gameObject.SetActive(!specialMission.IsCompleted);
    }

    private void SpecialMission_OnMissionProgressed(IMission<long> mission)
    {
        if (progressSliderParent.activeInHierarchy)
        {
            UpdateProgress();
        }
    }

    private void UpdateProgress()
    {
        UpdateProgressText();
        UpdateProgressSlider();
    }

    private void UpdateProgressText()
    {
        progressText.text = $"{specialMission.CurrentProgress}/{specialMission.TargetValue}";
    }

    private void UpdateProgressSlider()
    {
        progressSlider.value = (float)specialMission.CurrentProgress / (float)specialMission.TargetValue;
    }

    private void CloseUI()
    {
        specialMission.OnMissionProgressed -= SpecialMission_OnMissionProgressed;
        gameObject.SetActive(false);
    }
}