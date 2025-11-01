using System;
using Nukebox.Games;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;
using Utils.Timer;

public class DoubleRewardMultiplier : IReward
{
    private readonly GenericRewardData _data;
    private bool isTimerRunning;

    private ISignalManager signalManager;
    private UtcTimerUtility timerUtility;

    IBoosterEffect punyaBoostEffect;

    public DoubleRewardMultiplier(GenericRewardData genericRewardData)
    {
        signalManager ??= ServiceLocator.GetService<ISignalManager>();

        _data = genericRewardData ?? throw new ArgumentNullException(nameof(genericRewardData));
    }

    public void ApplyReward()
    {
        signalManager.SendSignal(new Show2XMultiplierTrainEvent
        {
            callback = () =>
            {
                if (IsTimerActive())
                {
                    ExtendExistingTimer();
                }
                else
                {
                    StartNewTimer();
                }
            }
        });
    }

    private bool IsTimerActive()
    {
        var saveData = SaveSystemHelper.DoubleMultiplier.Data;

        if (string.IsNullOrEmpty(saveData.endDoublePunyaTime))
            return false;

        if (DateTime.TryParse(saveData.endDoublePunyaTime, out var endTime))
        {
            return DateTime.UtcNow < endTime;
        }

        return false;
    }

    private void ExtendExistingTimer()
    {
        var saveData = SaveSystemHelper.DoubleMultiplier;

        if (DateTime.TryParse(saveData.Data.endDoublePunyaTime, out var currentEndTime))
        {
            var newEndTime = currentEndTime.AddSeconds(_data.amount);

            saveData.ModifyData(d => d.endDoublePunyaTime = newEndTime.ToString());
            saveData.ModifyData(d => d.originalTotalDuration += _data.amount);

            if (timerUtility != null && isTimerRunning)
            {
                timerUtility.IncreaseTimer(_data.amount);
            }

            Debug.Log($"Extended double multiplier timer by {_data.amount} seconds. New end time: {newEndTime}");
        }
    }

    private void StartNewTimer()
    {
        if (punyaBoostEffect == null)
        {
            var punyaGenerator = ServiceLocator.GetService<IPunyaGenerator>();
            punyaBoostEffect = new PunyaBoostEffect(2, punyaGenerator);
            punyaBoostEffect.ApplyEffect();
        }

        var saveData = SaveSystemHelper.DoubleMultiplier.Data;
        saveData.endDoublePunyaTime = DateTime.UtcNow.AddSeconds(_data.amount).ToString();
        saveData.startDoublePunyaTime = DateTime.UtcNow.ToString();
        saveData.originalTotalDuration = _data.amount;
        saveData.adSkippedTime = 0f;
        SaveSystemHelper.DoubleMultiplier.MarkAsDirty();

        StartTimer();

        Debug.Log($"Started new double multiplier timer for {_data.amount} seconds");
    }

    public void ResumeTimerIfActive()
    {
        if (isTimerRunning) return;

        var saveData = SaveSystemHelper.DoubleMultiplier.Data;

        if (string.IsNullOrEmpty(saveData.endDoublePunyaTime)) return;

        if (DateTime.TryParse(saveData.endDoublePunyaTime, out var endTime))
        {
            if (DateTime.UtcNow >= endTime)
            {
                CompleteTimerEffect();
                return;
            }

            var punyaGenerator = ServiceLocator.GetService<IPunyaGenerator>();
            punyaBoostEffect = new PunyaBoostEffect(2, punyaGenerator);
            punyaBoostEffect.ApplyEffect();

            signalManager.SendSignal(new TriggerDoubleMultiplierTimerSignal() { turnOnTimer = true });

            // Resume the timer
            StartTimer();
        }
    }

    private void StartTimer()
    {
        if (isTimerRunning)
            return;

        isTimerRunning = true;

        var doubleMultiplierSaveData = SaveSystemHelper.DoubleMultiplier.Data;

        var endTimeString = doubleMultiplierSaveData.endDoublePunyaTime;
        var startTimeString = doubleMultiplierSaveData.startDoublePunyaTime;
        float originalTotalDuration = doubleMultiplierSaveData.originalTotalDuration;
        float adSkippedTime = doubleMultiplierSaveData.adSkippedTime;

        if (DateTime.TryParse(endTimeString, out var endTime) && DateTime.TryParse(startTimeString, out var startTime))
        {
            timerUtility = UtcTimerUtility.CreatePersistedTimer(
                endTime,
                OnTick,
                CompleteTimerEffect,
                startTime,
                originalTotalDuration,
                adSkippedTime,
                false
            );
        }
    }

    private void CompleteTimerEffect()
    {
        isTimerRunning = false;

        punyaBoostEffect?.RemoveEffect();
        punyaBoostEffect = null;

        var saveData = SaveSystemHelper.DoubleMultiplier;
        saveData.ModifyData(d => d.endDoublePunyaTime = string.Empty);
        saveData.ModifyData(d => d.startDoublePunyaTime = string.Empty);
        saveData.ModifyData(d => d.originalTotalDuration = 0f);
        saveData.ModifyData(d => d.adSkippedTime = 0f);

        signalManager.SendSignal(new TriggerDoubleMultiplierTimerSignal() { turnOnTimer = false });

        Debug.Log("Double multiplier timer completed and cleared");
    }

    private void OnTick(TimeSpan span, float progress)
    {
        signalManager?.SendSignal(new DoubleMultiplierTimerProgress
        {
            span = span,
            progress = progress
        });
    }
}

public class DoubleMultiplierTimerProgress
{
    public TimeSpan span;
    public float progress;
}