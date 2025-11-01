using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.MissionSystem.Core;
using System;
using System.Collections.Generic;
using UnityEngine;

public class FlowerShop : Facility
{
    public override void SpawnUnlockedFacility(Vector3 position, FacilityDirections facilityDirections, int facilityInstanceCount)
    {
        base.SpawnUnlockedFacility(position, facilityDirections, facilityInstanceCount);

        //UpdateSpawnMissionTracker();
    }

    protected override void UpdateUpgradeMissionTracker()
    {
        //if (upgradeMissionMap.TryGetValue(facilityInstanceCount, out string missionId))
        //{
        //    MissionEvents.OnMissionProgress?.Invoke(missionId, 1);
        //}
    }

    protected override void OnBuildingUpgraded(OnDivinityLevelIncreased signal = null)
    {
        var selectedFacilityBasedOnDirection = this.facilityPrefabsBasedOnFacing.GetUpgradeSpriteBasedOnFacilityDirection(facilityDirection, facilityLevel);

        facilitySprite.sprite = selectedFacilityBasedOnDirection;

        //TriggerFacilityMission(facilityInstanceCount, facilityLevel);
    }

    public override void GenerateRevenue()
    {
        long punyaForDevoteeServed = punyaPerDevoteeServed + extraPunyaFromSpecialItem;

        EconomyManager.Instance.AddCurrency(Nukebox.Games.CurrencySystem.Enum.CurrencyType.punya, punyaForDevoteeServed);
    }

    public override void UpgradeCapacity()
    {
        OnCapacityUpdatedEvent += UpdateCapacityMission;
        base.UpgradeCapacity();
        OnCapacityUpdatedEvent -= UpdateCapacityMission;
    }

    private void UpdateCapacityMission()
    {
        UpdateMissions(UpgradeType.ADD_CAPACITY, MaxCapacityCount);
        //UpdateMissions(flowerShopCapacityUpgradeMissions, MaxCapacityCount);
    }

    public override void UpgradeVolunteers()
    {
        OnBhaktHiredEvent += OnBhaktHired;
        base.UpgradeVolunteers();
        OnBhaktHiredEvent -= OnBhaktHired;
    }

    private void OnBhaktHired()
    {
        UpdateMissions(UpgradeType.ADD_VOLUNTEER, Volunteers);
        //UpdateMissions(flowerShopAddBhaktsMissions, Volunteers);
    }

    public override void UpgradeSpecialItem()
    {
        // Subscribe to event before upgrade
        OnSpecialItemUpgradedEvent += OnFlowerUpgraded;
        base.UpgradeSpecialItem();
        // Unsubscribe after upgrade
        OnSpecialItemUpgradedEvent -= OnFlowerUpgraded;
    }

    // ADD THIS: Handler for flower upgrade missions
    private void OnFlowerUpgraded()
    {
        UpdateMissions(UpgradeType.ADD_SPECIALITEM, (int)extraPunyaFromSpecialItem);
        //UpdateMissions(flowerShopAddFlowerMissions, (int)extraPunyaFromSpecialItem);
    }
}