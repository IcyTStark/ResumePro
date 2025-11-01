using System.Collections.Generic;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Core;
using Nukebox.Games.MissionSystem.Core;
using UnityEngine;
using Utils.ServiceLocator;

public class WaterCleanse : Facility
{
    protected override void Start()
    {
        base.Start();
        // Initialize FTUE state
        InitializeFTUEState();

        // Listen for FTUE signals
        FTUEManager.SignalBus += OnFTUESignal;
    }

    private void OnDestroy()
    {
        FTUEManager.SignalBus -= OnFTUESignal;
    }

    private void OnFTUESignal(string signalId)
    {
        switch (signalId)
        {
            case "StartWashArea":
                if (isFTUEControlled)
                {
                    StartWashAreaOperation();
                    Debug.Log("[WaterCleanse] Received StartWashArea signal - starting normal operation");
                }
                break;

            case "Sequence3Completed":
                if (isFTUEControlled && !washAreaStarted)
                {
                    StartWashAreaOperation();
                    Debug.Log("[WaterCleanse] Sequence 3 completed - starting normal operation");
                }
                break;
        }
    }

    private void SetWashAreaToFull()
    {
        // Set to full capacity
        currentCapacityCount = maxCapacityCount;

        // Add some devotees outside (waiting queue)
        for (int i = 0; i < 3; i++)
        {
            // Simulate devotees waiting outside
            visitorsWaitingQueue.Enqueue(new MockVisitor());
        }

        // Update UI to show full state
        if (facilityWorldUIHandler != null)
        {
            facilityWorldUIHandler.UpdateCapacityUI();
        }

        Debug.Log($"[WaterCleanse] Set to full capacity: {currentCapacityCount}/{maxCapacityCount}, Waiting: {visitorsWaitingQueue.Count}");
    }

    private void StartWashAreaOperation()
    {
        isFTUEControlled = false;
        washAreaStarted = true;

        // Clear the artificial full state if needed
        // Let normal gameplay take over
        Debug.Log("[WaterCleanse] Normal operation started");

        // Process waiting devotees immediately
        ProcessWaitingDevotees();

        // Start serving if we have devotees and no coroutine is running
        if (currentCapacityCount > 0 && serveTimeCouroutine == null)
        {
            serveTimeCouroutine = StartCoroutine(StartServing());
            Debug.Log("[WaterCleanse] Started serving process for existing devotees");
        }
    }
    private void ProcessWaitingDevotees()
    {
        if (visitorsWaitingQueue.Count > 0)
        {
            Debug.Log($"[WaterCleanse] Processing {visitorsWaitingQueue.Count} waiting devotees");

            // Calculate how many devotees we can admit
            int availableSpots = maxCapacityCount - currentCapacityCount;
            int devoteesToAdmit = Mathf.Min(availableSpots, visitorsWaitingQueue.Count);

            Debug.Log($"[WaterCleanse] Available spots: {availableSpots}, Will admit: {devoteesToAdmit}");

            // Admit waiting devotees to the facility
            for (int i = 0; i < devoteesToAdmit; i++)
            {
                if (visitorsWaitingQueue.TryDequeue(out IVisitor visitor))
                {
                    // Add them to the serving queue
                    visitorsQueue.Enqueue(visitor);
                    currentCapacityCount++;

                    Debug.Log($"[WaterCleanse] Admitted devotee {i + 1}/{devoteesToAdmit} to serving queue");
                }
            }

            // Update UI to reflect new capacity
            if (facilityWorldUIHandler != null)
            {
                facilityWorldUIHandler.UpdateCapacityUI();
                Debug.Log($"[WaterCleanse] Updated UI - Current: {currentCapacityCount}/{maxCapacityCount}, Waiting: {visitorsWaitingQueue.Count}");
            }

            // If there are still devotees waiting, they'll be processed in normal gameplay
            if (visitorsWaitingQueue.Count > 0)
            {
                Debug.Log($"[WaterCleanse] {visitorsWaitingQueue.Count} devotees still waiting - will be processed during normal serve cycles");
            }
        }
    }
    private void InitializeFTUEState()
    {
        ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();

        if (ftueManager != null)
        {
            // Check if sequence 3 is completed
            bool sequence3Completed = ftueManager.IsSequenceCompleted("sequence3");

            if (!sequence3Completed)
            {
                isFTUEControlled = true;
                SetWashAreaToFull();
                Debug.Log("[WaterCleanse] FTUE Mode: Wash area set to full until sequence 3 completion");
            }
            else
            {
                // Sequence 3 already completed, start normally
                StartWashAreaOperation();
            }
        }
    }

    public override void SpawnUnlockedFacility(Vector3 position, FacilityDirections facilityDirections, int facilityInstanceCount)
    {
        base.SpawnUnlockedFacility(position, facilityDirections, facilityInstanceCount);

        //UpdateSpawnMissionTracker();
    }

    public override void OnVisitorEntered(IVisitor visitor)
    {
        // During FTUE, don't accept new visitors if controlled
        if (isFTUEControlled && currentCapacityCount >= maxCapacityCount)
        {
            // Force them to waiting queue
            OnVisitorEnteredWaitingList(visitor);
            return;
        }

        base.OnVisitorEntered(visitor);

    }

    public override bool IsSpaceAvailableInFacility()
    {
        // During FTUE control, always return false to keep it full
        if (isFTUEControlled)
        {
            return false;
        }
        return base.IsSpaceAvailableInFacility();
    }

    protected override void OnBuildingUpgraded(OnDivinityLevelIncreased signal = null)
    {
        //var selectedFacilityBasedOnDirection = this.facilityPrefabsBasedOnFacing.GetUpgradeSpriteBasedOnFacilityDirection(facilityDirection, facilityLevel);

        //facilitySprite.sprite = selectedFacilityBasedOnDirection;

        AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.LevelUp, AnalyticsProviders.Firebase,
                   new AnalyticsParameter(AnalyticsParameterNames.Building, facilityType.ToString()),
                   new AnalyticsParameter(AnalyticsParameterNames.DivinityLevel, SaveSystemHelper.GameData.Data.divinityLevel));
    }

    public override void UpgradeCapacity()
    {
        if (capacityLevel > facilityUpgradeData.GetCapacityCount(facilityInstanceCount) - 1) //Capacity.Count - 1)
        {
            return;
        }

        base.UpgradeCapacity();

        facilityLevel++;

        SaveData();

        //TriggerFacilityMission(facilityInstanceCount, facilityLevel);

        UpdateMissions(UpgradeType.ADD_CAPACITY, MaxCapacityCount);
        //UpdateMissions(washAreaUpgradeMissions, MaxCapacityCount);
    }

    public Dictionary<int, List<string>> washAreaUpgradeMissions = new Dictionary<int, List<string>>()
    {
        { 1, new List<string> { "M008", "M014", "M038", "M059", "M072" } }
    };

    private FTUEManager ftueManager;
    private bool isFTUEControlled;
    private bool washAreaStarted = false;

    protected override void UpdateUpgradeMissionTracker()
    {
        //throw new System.NotImplementedException();
    }

    // Mock visitor class for FTUE simulation
    private class MockVisitor : IVisitor
    {
        // Empty implementation for simulation purposes
    }
}
