using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;
/// <summary>
/// Base class for all special mandir configurations
/// </summary>
public class SpecialMandirConfigBase : FirebaseAsset
{
    [Header("Spawn Settings")]
    [SerializeField] protected int spawnTimeInSeconds;

    [Header("Renovation Settings")]
    [SerializeField] protected int[] renovationTimeInSeconds;

    [Header("Speed Up Settings")]
    [SerializeField] protected float speedUpTimeInSeconds = 300f;

    public virtual int GetSpawnTimeInSeconds() => spawnTimeInSeconds;
    public virtual int[] GetRenovationTimeInSeconds() => renovationTimeInSeconds;
    public virtual float GetSpeedUpTimeInSeconds() => speedUpTimeInSeconds;

    public virtual int GetRenovationTimeForLevel(int level)
    {
        if (renovationTimeInSeconds == null || renovationTimeInSeconds.Length == 0)
        {
            Debug.LogError($"No renovation times configured for {this.name}");
            return 0;
        }

        int index = Mathf.Clamp(level - 1, 0, renovationTimeInSeconds.Length - 1);
        return renovationTimeInSeconds[index];
    }

    public virtual int GetMaxLevel()
    {
        return renovationTimeInSeconds?.Length ?? 0;
    }
}
