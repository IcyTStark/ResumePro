using UnityEngine;
using TMPro;

using Utils.Signals;
using Utils.ServiceLocator;
using Nukebox.Games.Facilities.Facilities;
using System;

public class PunyaMultiplierView : MonoBehaviour
{
    private Animator animator;

    [SerializeField] private TextMeshProUGUI timerText;

    private ISignalManager signalManager;

    private void Awake()
    {
        animator ??= GetComponent<Animator>();

        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    private void OnEnable()
    {
        signalManager.AddListener<TriggerDoubleMultiplierTimerSignal>(HandleAnimatorBool);

        signalManager?.AddListener<DoubleMultiplierTimerProgress>(UpdateText);
    }

    private void UpdateText(DoubleMultiplierTimerProgress progress)
    {
        TimeSpan span = progress.span;

        string formattedTime = TimeFormatter.FormatTime((float)span.TotalSeconds, isStatic: false, useCompactFormat: true);

        timerText.text = formattedTime;
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<TriggerDoubleMultiplierTimerSignal>(HandleAnimatorBool);

        signalManager?.AddListener<DoubleMultiplierTimerProgress>(UpdateText);
    }

    private void HandleAnimatorBool(TriggerDoubleMultiplierTimerSignal signal)
    {
        animator.SetBool("2xRewardsActive", signal.turnOnTimer);
    }
}