using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.MissionSystem.Core;
using System;
using System.Collections.Generic;
using UnityEngine;
using Utils.ServiceLocator;

public class PrasadCounter : Facility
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
        //UpdateMissions(prasadCounterCapacityUpgradeMissions, MaxCapacityCount);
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
        //UpdateMissions(prasadCounterAddBhaktsMissions, Volunteers);
    }

    public override void UpgradeSpecialItem()
    {
        // Subscribe to event before upgrade
        OnSpecialItemUpgradedEvent += OnPrasadUpgraded;
        base.UpgradeSpecialItem();
        // Unsubscribe after upgrade
        OnSpecialItemUpgradedEvent -= OnPrasadUpgraded;
    }

    private void OnPrasadUpgraded()
    {
        UpdateMissions(UpgradeType.ADD_SPECIALITEM, (int)extraPunyaFromSpecialItem);
        //UpdateMissions(prasadCounterPrasadMissions, (int)extraPunyaFromSpecialItem);
    }
}