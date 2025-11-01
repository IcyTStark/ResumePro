using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

public class ZenScreenManager : MonoBehaviour
{
    [Header("Pop up")]
    [SerializeField] private GameObject zenParentPanel;

    [Header("Screen Manager")]
    [SerializeField] private GameObject meditationPanel;
    [SerializeField] private GameObject timerPanel;
    [SerializeField] private GameObject noMusicWarningPanel;

    [Header("Buttons")]
    [SerializeField] private Button goButton; //Timer Screen
    [SerializeField] private Button closeButton;
    [SerializeField] private Button endButton;
    [SerializeField] private Button okayButton; //Music Screen

    private ISignalManager signalManager;

    [Header("Cache Reference")]
    [SerializeField][NaughtyAttributes.ReadOnly] private ZenSliderHandler sliderHandler;

    #region Unity Lifecycle
    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();

        if (signalManager == null)
        {
            Debug.LogError("SignalManager not found in ServiceLocator!");
            return;
        }

        AddButtonListeners();
        AddSignalListeners();
    }

    private void AddButtonListeners()
    {
        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePopUp);

        if (endButton != null)
            endButton.onClick.AddListener(ClosePopUp);

        if (okayButton != null)
            okayButton.onClick.AddListener(ClosePopUp);

        if (goButton != null)
            goButton.onClick.AddListener(OpenMeditationPanel);
    }

    private void AddSignalListeners()
    {
        if (signalManager != null)
        {
            signalManager.AddListener<OpenZenModeSignal>(OpenPopUp);
            signalManager.AddListener<OnZenTimerEndedSignal>(OnMeditationOver);
        }
    }

    private void OnDestroy()
    {
        RemoveButtonListener();
        RemoveSignalListeners();
    }

    private void RemoveButtonListener()
    {
        if (closeButton != null)
            closeButton.onClick.RemoveListener(ClosePopUp);

        if (endButton != null)
            endButton.onClick.RemoveListener(ClosePopUp);

        if (okayButton != null)
            okayButton.onClick.RemoveListener(ClosePopUp);

        if (goButton != null)
            goButton.onClick.RemoveListener(OpenMeditationPanel);
    }

    private void RemoveSignalListeners()
    {
        if (signalManager != null)
        {
            signalManager.RemoveListener<OpenZenModeSignal>(OpenPopUp);
            signalManager.RemoveListener<OnZenTimerEndedSignal>(OnMeditationOver);
        }
    }
    #endregion

    private void OpenPopUp(OpenZenModeSignal signal = null)
    {
        if (zenParentPanel == null)
        {
            Debug.LogError("Zen Parent Panel is not assigned!");
            return;
        }

        bool soundsOn = AreSoundsOn();

        if (timerPanel != null)
            timerPanel.SetActive(soundsOn);

        if (noMusicWarningPanel != null)
            noMusicWarningPanel.SetActive(!soundsOn);

        zenParentPanel.SetActive(true);
    }

    private void ClosePopUp()
    {
        if (zenParentPanel != null)
            zenParentPanel.SetActive(false);

        ResetPopUps();
    }

    private void OpenMeditationPanel()
    {
        if (timerPanel != null)
            timerPanel.SetActive(false); //Disable the timer panel

        if (meditationPanel != null)
            meditationPanel.SetActive(true); //Enable the meditation panel
    }

    private void OnMeditationOver(OnZenTimerEndedSignal signal = null)
    {
        if (meditationPanel != null)
            meditationPanel.SetActive(false); //Disable Meditation Panel

        sliderHandler ??= ServiceLocator.GetService<ZenSliderHandler>();

        if (sliderHandler != null)
            sliderHandler.ResetSliderValue();

        if (timerPanel != null)
            timerPanel.SetActive(true); //Enable Timer Panel
    }

    private void ResetPopUps()
    {
        sliderHandler ??= ServiceLocator.GetService<ZenSliderHandler>();

        if (sliderHandler != null)
            sliderHandler.ResetSliderValue();

        if (meditationPanel != null)
            meditationPanel.SetActive(false);

        if (timerPanel != null)
            timerPanel.SetActive(false);

        if (noMusicWarningPanel != null)
            noMusicWarningPanel.SetActive(false);
    }

    private bool AreSoundsOn()
    {
        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();

        if (feedbackManager == null)
        {
            Debug.LogWarning("FeedbackManager not found in ServiceLocator! Defaulting to sounds off.");
            return false;
        }

        bool areSoundsOn = feedbackManager.IsMusicOn() && feedbackManager.IsSFXOn();
        return areSoundsOn;
    }
}

public class OpenZenModeSignal
{
}

public class OnZenTimerEndedSignal
{
}