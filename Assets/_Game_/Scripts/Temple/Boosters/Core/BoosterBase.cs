using System;
using UnityEngine;
using Utils.ServiceLocator;

public abstract class BoosterBase : IBooster
{
    protected readonly BoosterConfigSO config;
    protected bool isActive;
    protected bool isInCooldown;
    protected float activeTimeRemaining;
    protected float cooldownTimeRemaining;
    protected readonly IGameTimeProvider timeProvider;

    public bool isFirstFreeAartiUsed;

    public string Name { get; protected set; }
    public bool IsActive => isActive;
    public bool IsInCooldown => isInCooldown;
    public bool CanActivate => !isActive && !isInCooldown;
    public bool IsFirstFreeUseConsumed { get; private set; }
    public bool CanUseFreeActivation => !IsFirstFreeUseConsumed;

    public event Action OnActivated;
    public event Action OnDeactivated;
    public event Action OnCooldownStarted;
    public event Action OnCooldownEnded;
    public event Action OnResumed;

    protected BoosterBase(string name, BoosterConfigSO config, IGameTimeProvider timeProvider)
    {
        Name = name;
        this.config = config;
        this.timeProvider = timeProvider;
    }

    public virtual void Activate()
    {
        if (!CanActivate) return;

        isActive = true;
        activeTimeRemaining = config.ActiveTimerInSeconds;

        ApplyBoosterEffects();
        OnActivated?.Invoke();
    }

    protected abstract void ApplyBoosterEffects();
    protected abstract void RemoveBoosterEffects();

    public void Update()
    {
        if (isActive)
        {
            activeTimeRemaining -= timeProvider.DeltaTime;
            if (activeTimeRemaining <= 0)
            {
                TransitionToToCooldown();

                //DeactivateBooster();
                //StartCooldown();
            }
        }
        else if (isInCooldown)
        {
            cooldownTimeRemaining -= timeProvider.DeltaTime;
            if (cooldownTimeRemaining <= 0)
            {
                EndCooldown();
            }
        }
    }

    // FIX: Single atomic method instead of two separate calls
    private void TransitionToToCooldown()
    {
        // Remove effects first while still active
        RemoveBoosterEffects();

        // Atomic state change - no gap where both are false
        isActive = false;
        isInCooldown = true;
        cooldownTimeRemaining = config.CooldownTimeInSeconds;

        // Fire events after state is consistent
        OnDeactivated?.Invoke();
        OnCooldownStarted?.Invoke();
    }

    private void DeactivateBooster()
    {
        isActive = false;
        RemoveBoosterEffects();
        OnDeactivated?.Invoke();
    }

    private void StartCooldown()
    {
        isInCooldown = true;
        cooldownTimeRemaining = config.CooldownTimeInSeconds;
        OnCooldownStarted?.Invoke();
    }

    private void EndCooldown()
    {
        isInCooldown = false;
        OnCooldownEnded?.Invoke();
    }

    public void SetCooldownTime(float time)
    {
        isActive = false;  // Ensure consistent state
        isInCooldown = true;
        cooldownTimeRemaining = time;
        OnCooldownStarted?.Invoke();
    }

    public void SetRemainingActiveTime(float time)
    {
        isInCooldown = false;  // Ensure consistent state
        isActive = true;
        activeTimeRemaining = time;
        ApplyBoosterEffects();
        OnResumed?.Invoke();
    }

    public float GetRemainingActiveTime() => isActive ? activeTimeRemaining : 0;
    public float GetRemainingCooldownTime() => isInCooldown ? cooldownTimeRemaining : 0;

    public void ConsumeFreeActivation()
    {
        IsFirstFreeUseConsumed = true;
    }

    public void SetFirstFreeUse(bool used)
    {
        IsFirstFreeUseConsumed = used;
    }

}