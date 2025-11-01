using UnityEngine;

[CreateAssetMenu(fileName = "CollectibleCurveDoTweenConfig", menuName = "ScriptableObjects/Parameters/CollectibleCurveDoTweenConfig")]
public class CollectibleCurveDoTweenConfig : DoTweenBasicConfig
{
    [Header("Arc Settings: ")]
    [SerializeField] private float arcMultiplier = 0.5f; //Defines the arc height

    public float ArcMultiplier => arcMultiplier;
}