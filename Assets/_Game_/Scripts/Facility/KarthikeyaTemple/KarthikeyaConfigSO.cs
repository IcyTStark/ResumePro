using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

public class KarthikeyaConfigSO : SpecialMandirConfigBase
{
    [SerializeField] private int maxLevel = 1;
    public int MaxLevel => maxLevel;

    public List<int> upgradeLevels;
    public List<int> UpgradeLevels => upgradeLevels;

    [SerializeField] private string[] locaKeys;
    public string[] LocaKeys => locaKeys;

    [SerializeField] private long[] upgradeValues;
    public long[] UpgradeValues => upgradeValues;
}