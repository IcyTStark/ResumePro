using System;
using Nukebox.Games.MissionSystem.Core;
using Nukebox.Input;
using PrimaryMeta;
using System.Collections.Generic;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;
using System.Collections;

public class PublicSchool : Facility
{
    protected override void OpenUpgradeMenu()
    {

    }

    protected override void OnBuildingUpgraded(OnDivinityLevelIncreased signal = null)
    {

    }

    public override void SpawnUnlockedFacility(Vector3 position, FacilityDirections facilityDirections, int facilityInstanceCount)
    {
        base.SpawnUnlockedFacility(position, facilityDirections, facilityInstanceCount);

        //UpdateSpawnMissionTracker();
    }

    protected override void UpdateUpgradeMissionTracker()
    {

    }

    protected override void OnMouseUpAsButton()
    {
        //Do Nothing
    }
}