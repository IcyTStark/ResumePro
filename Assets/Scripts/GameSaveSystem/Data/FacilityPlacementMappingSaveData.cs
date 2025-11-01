using System;
using System.Collections.Generic;

[Serializable]
public class FacilityPlacementMappingSaveData
{
    public FacilityTypes facilityType;
    public List<bool> facilityUnlockButtonHolderUnlockState = new();
}
