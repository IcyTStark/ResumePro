using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[CreateAssetMenu(fileName = "TempleUpgradeTimeConfig", menuName = "ScriptableObjects/Temple/TempleUpgradeTimeConfig")]
public class TempleUpgradeTimeConfig : FirebaseAsset
{
    [Header("Upgrade Times: ")]
    [SerializeField] private List<int> upgradeTimes;

    [SerializeField] private int speedUpTimeInSeconds;

    public int SpeedUpTimeInSeconds=>speedUpTimeInSeconds;

    public int ReturnUpgradeTimeBasedOnDivinity(int currentDivinityLevel)
    {
        if(currentDivinityLevel < upgradeTimes.Count)
        {
            return upgradeTimes[currentDivinityLevel];
        }

        Debug.LogWarning("Current Divinity Level Invalid Returing base value");
        return 0;
    }
}