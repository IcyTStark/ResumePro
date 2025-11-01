using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "FacilityFacingConfigSo", menuName = "ScriptableObjects/Facility/FacilityBuildingPrefabHolderSO")]
public class FacilityFacingConfigSo : ScriptableObject
{
    [SerializeField] private float facilityZoomLevel;
    public float FacilityZoomLevel => facilityZoomLevel;

    [SerializeField] private List<GameObject> buildingVariants;
    public List<GameObject> BuildingVariants => buildingVariants;

    [SerializeField] private List<FacilityUpgradesByFacing> facilityUpgradesByFacings;
    public List<FacilityUpgradesByFacing> FacilityUpgradesByFacings => facilityUpgradesByFacings;

    public GameObject GetPrefabForDirection(FacilityDirections direction)
    {
        int index = (int)direction;
        if (index >= 0 && index < buildingVariants.Count)
        {
            return buildingVariants[index];
        }

        Debug.LogWarning($"Invalid direction index {index} or missing prefab in FacilityFacingConfigSo.");
        return null;
    }

    public Sprite GetUpgradeSpriteBasedOnFacilityDirection(FacilityDirections facilityDirection, int upgradeLevel, bool fromRenovationPopUp = false)
    {
        var facilityDataByIndex = facilityUpgradesByFacings.Find(x => x.facilityDirection == facilityDirection);

        if (facilityDataByIndex != null)
        {
            return facilityDataByIndex.facilitySprite[fromRenovationPopUp ? upgradeLevel : upgradeLevel - 1];
        }

        Debug.LogWarning($"facilityDataByIndex is null");
        return null;
    }
}