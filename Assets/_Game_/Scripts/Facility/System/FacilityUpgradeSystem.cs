using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FacilityUpgradeSystem : MonoBehaviour
{
    public void UpgradeFacility(IFacility facilityToUpgrade)
    {
        facilityToUpgrade.UpgradeFacility();
    }
}