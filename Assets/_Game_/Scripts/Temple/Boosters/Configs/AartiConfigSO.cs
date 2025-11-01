using UnityEngine;

[CreateAssetMenu(fileName = "AartiConfigSO", menuName = "ScriptableObjects/Facility/TempleConfigs/AartiConfigSO")]
public class AartiConfigSO : BoosterConfigSO
{
    [Header("Aarti Config: ")]
    [SerializeField] private float punyaMultiplier = 1.5f; // 50% boost
    [SerializeField] private bool freeForFirstTime = false;

    public float PunyaMultiplier => punyaMultiplier;
    public bool FreeForFirstTime => freeForFirstTime;
}
