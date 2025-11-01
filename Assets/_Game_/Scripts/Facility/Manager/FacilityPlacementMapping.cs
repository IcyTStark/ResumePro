using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class FacilityPlacementMapping
{
    public FacilityTypes facilityType;
    public List<FacilityUnlock> facilityUnlockButtonHolders;
}

[System.Serializable]
public class FacilityUnlock
{
    public FacilityUnlockButton facilityUnlockButton;
    public GameObject gameObject;
}
 