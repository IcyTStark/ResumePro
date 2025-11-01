using System;

public interface IBooster
{
    string Name { get; }
    bool IsActive { get; }
    bool IsInCooldown { get; }
    bool CanActivate { get; }
    void Activate();
    float GetRemainingActiveTime();
    float GetRemainingCooldownTime();
    event Action OnActivated;
    event Action OnDeactivated;
    event Action OnCooldownStarted;
    event Action OnCooldownEnded;
    event Action OnResumed;
}