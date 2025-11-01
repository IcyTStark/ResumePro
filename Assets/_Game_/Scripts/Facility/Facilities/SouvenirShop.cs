using System;
using System.Collections.Generic;
using Nukebox.Games.MissionSystem.Core;

public class SouvenirShop : Facility
{
    protected override void OnBuildingUpgraded(OnDivinityLevelIncreased signal = null)
    {
        var selectedFacilityBasedOnDirection = this.facilityPrefabsBasedOnFacing.GetUpgradeSpriteBasedOnFacilityDirection(facilityDirection, facilityLevel);

        facilitySprite.sprite = selectedFacilityBasedOnDirection;
    }

    public override void UpgradeCapacity()
    {
        OnCapacityUpdatedEvent += UpdateCapacityMission;
        base.UpgradeCapacity();
        OnCapacityUpdatedEvent -= UpdateCapacityMission;
    }

    private void UpdateCapacityMission()
    {
        //UpdateMissions(souvenirCapacityMission, MaxCapacityCount);
        UpdateMissions(UpgradeType.ADD_CAPACITY, MaxCapacityCount);
    }

    public override void UpgradeVolunteers()
    {
        OnBhaktHiredEvent += OnBhaktHired;
        base.UpgradeVolunteers();
        OnBhaktHiredEvent -= OnBhaktHired;
    }

    private void OnBhaktHired()
    {
        //UpdateMissions(souvenirSevakMissions, Volunteers);
        UpdateMissions(UpgradeType.ADD_VOLUNTEER, Volunteers);

    }
}
