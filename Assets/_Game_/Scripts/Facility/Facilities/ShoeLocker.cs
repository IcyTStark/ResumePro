using System;
using System.Collections.Generic;
using Nukebox.Games.Core;
using Nukebox.Games.MissionSystem.Core;
using Nukebox.Games.MissionSystem.Trackers;
using UnityEngine;
using Utils.ServiceLocator;

public class ShoeLocker : Facility
{
    protected override void OnBuildingUpgraded(OnDivinityLevelIncreased signal = null)
    {
        var selectedFacilityBasedOnDirection = this.facilityPrefabsBasedOnFacing.GetUpgradeSpriteBasedOnFacilityDirection(facilityDirection, facilityLevel);

        facilitySprite.sprite = selectedFacilityBasedOnDirection;
    }

    protected override void OpenUpgradeMenu()
    {
        var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
        if (ftueManager.CurrentContext != null
            && ((ftueManager.CurrentContext.CurrentSequence.SequenceId == "sequence6" && !ftueManager.IsSequenceCompleted("sequence6"))
            || ftueManager.CurrentContext.CurrentSequence.SequenceId == "sequence1"))
        {
            return;
        }

        base.OpenUpgradeMenu();
        FTUEManager.SignalBus?.Invoke("HandTapOtherActionDone");
    }

    public override void UpgradeCapacity()
    {
        OnCapacityUpdatedEvent += UpdateCapacityMission;
        base.UpgradeCapacity();
        OnCapacityUpdatedEvent -= UpdateCapacityMission;
    }

    private void UpdateCapacityMission()
    {
        //UpdateMissions(capacityUpgradeMissions, MaxCapacityCount);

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
        //UpdateMissions(addBhaktsMissions, Volunteers);

        UpdateMissions(UpgradeType.ADD_VOLUNTEER, Volunteers);
    }
}