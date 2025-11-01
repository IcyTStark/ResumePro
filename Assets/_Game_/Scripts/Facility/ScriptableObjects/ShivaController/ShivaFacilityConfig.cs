using UnityEngine;

[CreateAssetMenu(fileName = "ShivaFacilityConfig", menuName = "ScriptableObjects/Parameters/ShivaFacilityConfig")]
public class ShivaFacilityConfig : ScriptableObject
{
    [SerializeField] private int shivaUnlockLevel = 6;

    public int ShivaUnlockLevel => shivaUnlockLevel;
} 