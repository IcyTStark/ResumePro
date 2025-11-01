using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[CreateAssetMenu(fileName = "BoosterConfigBase", menuName = "ScriptableObjects/Facility/TempleConfigs/BoosterConfig")]
public class BoosterConfigSO : FirebaseAsset
{
    [Header("Booster Base Config: ")]
    [SerializeField] private int unlockLevel;
    [SerializeField] private int activeTimerInSeconds;
    [SerializeField] private int cooldownTimeInSeconds;

    public int UnlockLevel => unlockLevel;
    public int ActiveTimerInSeconds => activeTimerInSeconds;
    public int CooldownTimeInSeconds => cooldownTimeInSeconds;

    // Override to handle custom logic when values are updated from Firebase
    protected override void OnUpdatedValues()
    {
        base.OnUpdatedValues();
        // Additional logic could go here
    }

    public void UpdateActiveTimer(int newTime)
    {
        activeTimerInSeconds = newTime;
    }

    public void UpdateCooldownTimer(int newTime)
    {
        cooldownTimeInSeconds = newTime;
    }
}
