using System;
using System.Collections.Generic;

[Serializable]
public class FacilitySpawnSaveData
{
    public List<FacilityPlacementMappingSaveData> facilityPlacementMappingSaveData;

    public FacilitySpawnSaveData()
    {
        facilityPlacementMappingSaveData = new();
    }
}
