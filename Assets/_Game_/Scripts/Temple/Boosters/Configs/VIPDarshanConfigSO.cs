using UnityEngine;

[CreateAssetMenu(fileName = "VIPDarshanConfigSO", menuName = "ScriptableObjects/Facility/TempleConfigs/VIPDarshanConfigSO")]
public class VIPDarshanConfigSO : BoosterConfigSO
{
    [Header("VIP Darshan Config: ")]
    [SerializeField] private float prayerTimeReductionPercentage = 50f;
    [SerializeField] private float punyaMultiplier = 1.5f;
    [SerializeField] private bool freeForFirstTime = false;

    public float PrayerTimeReductionPercentage => prayerTimeReductionPercentage;
    public float PunyaMultiplier => punyaMultiplier;
    public bool FreeForFirstTime => freeForFirstTime;

}
