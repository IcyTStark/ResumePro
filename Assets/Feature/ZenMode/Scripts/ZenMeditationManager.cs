using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using TMPro;

using NaughtyAttributes;
using Utils.ServiceLocator;
using Nukebox.Games.CustomYieldInstructions;
using Utils.Signals;

public class ZenMeditationManager : MonoBehaviour
{
    [Header("Timer Text Reference")]
    [SerializeField] private TextMeshProUGUI timerText;

    private Coroutine startTimerCoroutine;

    [ReadOnly][SerializeField] private int meditationTimeInSeconds;

    private static readonly WaitForSeconds oneSecond = new WaitForSeconds(1f);

    private void OnEnable()
    {
        meditationTimeInSeconds = ReturnMeditationTime() * 60; //Convert to seconds

        startTimerCoroutine = StartCoroutine(StartMeditationTimer());
    }

    private int ReturnMeditationTime()
    {
        var zenSliderHandler = ServiceLocator.GetService<ZenSliderHandler>();

        if(zenSliderHandler != null)
            return zenSliderHandler.GetSliderValue();

        return 0;
    }

    private IEnumerator StartMeditationTimer()
    {
        UpdateRemainingTimer();

        while (meditationTimeInSeconds > 0)
        {
            int secondsToWait = Mathf.Min(60, meditationTimeInSeconds);
            yield return new WaitForSeconds(secondsToWait);
            meditationTimeInSeconds -= secondsToWait;
            UpdateRemainingTimer();
        }

        OnMeditationTimerEnd();
    }

    private void OnMeditationTimerEnd()
    {
        var signalManager = ServiceLocator.GetService<ISignalManager>();

        if(signalManager != null)
            signalManager.SendSignal(new OnZenTimerEndedSignal());
    }

    private void UpdateRemainingTimer()
    {
        if (timerText != null)
            timerText.SetText(TimeFormatter.FormatTimeHoursMinutes(meditationTimeInSeconds));

    }

    private void PlayMeditationMusic()
    {

    }

    private void OnDisable()
    {
        if (startTimerCoroutine != null)
        {
            StopCoroutine(startTimerCoroutine);
            startTimerCoroutine = null;
        }
    }
}