using System;
using System.Collections.Generic;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;

[Serializable]
public class TempleEntryExitPosition
{
    public Vector3 entryPosition;
    public Vector3 exitPosition;
}

[Serializable]
public class TempleUpgradeData
{
    public FacilityDirections facilityDirection;
    public List<TempleEntryExitPosition> templeEntryExitPositions;
}

[CreateAssetMenu(fileName = "FacilityFacingConfigSo", menuName = "ScriptableObjects/Facility/TempleFacilityBuildingPrefabHolderSO")]
public class TempleFacilityFacingConfigSO : FacilityFacingConfigSo
{
    [SerializeField] private List<float> templeZoomLevel;
    [SerializeField] private IReadOnlyList<float> TempleZoomLevels => templeZoomLevel;

    [SerializeField] private List<TempleUpgradeData> entryExitPositions;
    public List<TempleUpgradeData> EntryExitPositions => entryExitPositions;

    public (Vector3 entryPosition, Vector3 exitPosition) GetEntryExitPositionBasedOnFacingDirection(FacilityDirections facilityDirection, int upgradeLevel)
    {
        TempleUpgradeData facilityDataByIndex = entryExitPositions.Find(x => x.facilityDirection == facilityDirection);

        if (facilityDataByIndex != null)
        {
            TempleEntryExitPosition selectedUpgradeLevelPosition = facilityDataByIndex.templeEntryExitPositions[upgradeLevel - 1];

            return (selectedUpgradeLevelPosition.entryPosition , selectedUpgradeLevelPosition.exitPosition);
        }

        return (Vector3.one, Vector3.one);
    }

    public float ReturnZoomLevelBasedOnDivinity()
    {
        var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel; //SaveManager.Instance.SaveData.gameData.divinityLevel;

        return templeZoomLevel[divinityLevel + 1];

    }
}