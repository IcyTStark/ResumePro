using UnityEngine;

[CreateAssetMenu(fileName = "BhajanConfigSO", menuName = "ScriptableObjects/Facility/TempleConfigs/BhajanConfigSO")]
public class BhajanConfigSO : BoosterConfigSO
{
    [Header("Bhajan Config: ")]
    [SerializeField] private float devoteeSpawnIntervalReductionPercentage = 50f;
    [SerializeField] private float punyaMultiplier = 1.5f;
    [SerializeField] private bool freeForFirstTime = false;

    public float DevoteeSpawnIntervalReductionPercentage => devoteeSpawnIntervalReductionPercentage;
    public float PunyaMultiplier => punyaMultiplier;
    public bool FreeForFirstTime => freeForFirstTime;

}