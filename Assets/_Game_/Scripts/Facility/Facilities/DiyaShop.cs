using System;
using System.Collections.Generic;
using Nukebox.Games.MissionSystem.Core;
using UnityEngine;

public class DiyaShop : Facility
{
    public override void SpawnUnlockedFacility(Vector3 position, FacilityDirections facilityDirections, int facilityInstanceCount)
    {
        base.SpawnUnlockedFacility(position, facilityDirections, facilityInstanceCount);

        //UpdateSpawnMissionTracker();
    }

    protected override void OnBuildingUpgraded(OnDivinityLevelIncreased signal = null)
    {
        var selectedFacilityBasedOnDirection = this.facilityPrefabsBasedOnFacing.GetUpgradeSpriteBasedOnFacilityDirection(facilityDirection, facilityLevel);

        facilitySprite.sprite = selectedFacilityBasedOnDirection;
    }

    protected override void UpdateUpgradeMissionTracker()
    {
        
    }

    public override void UpgradeCapacity()
    {
        OnCapacityUpdatedEvent += UpdateCapacityMission;
        base.UpgradeCapacity();
        OnCapacityUpdatedEvent -= UpdateCapacityMission;
    }

    private void UpdateCapacityMission()
    {
        //UpdateMissions(diyaShopCapacityUpgradeMissions, MaxCapacityCount);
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
        //UpdateMissions(diyaShopAddBhaktsMissions, Volunteers);
        UpdateMissions(UpgradeType.ADD_VOLUNTEER, Volunteers);
    }

    public override void UpgradeSpecialItem()
    {
        // Subscribe to event before upgrade
        OnSpecialItemUpgradedEvent += OnDiyaUpgraded;
        base.UpgradeSpecialItem();
        // Unsubscribe after upgrade
        OnSpecialItemUpgradedEvent -= OnDiyaUpgraded;
    }

    private void OnDiyaUpgraded()
    {
        //UpdateMissions(diyaShopDiyaMissions, (int)extraPunyaFromSpecialItem);
        UpdateMissions(UpgradeType.ADD_SPECIALITEM, (int)extraPunyaFromSpecialItem);
    }
}
