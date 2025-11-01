using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.MissionSystem.Core;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

public enum BhojanalayaPhase
{
    Processing,
    Serving,
    Cleaning
}

public class Bhojanalaya : Facility
{
    #region Spawn and Upgrade Building
    public override void SpawnUnlockedFacility(Vector3 position, FacilityDirections facilityDirections, int facilityInstanceCount)
    {
        base.SpawnUnlockedFacility(position, facilityDirections, facilityInstanceCount);

        //UpdateSpawnMissionTracker();
    }

    protected override void OnBuildingUpgraded(OnDivinityLevelIncreased signal = null)
    {
        var selectedFacilityBasedOnDirection = this.facilityPrefabsBasedOnFacing.GetUpgradeSpriteBasedOnFacilityDirection(facilityDirection, facilityLevel);

        facilitySprite.sprite = selectedFacilityBasedOnDirection;

        //TriggerFacilityMission(facilityInstanceCount, facilityLevel);
    }

    #endregion

    [Header("Bhojalaya Specs: ")]
    [SerializeField] private BhojanalayaPhase currentPhase;

    [SerializeField] private BhojanalayaPhaseConfig phaseTimeConfigs;
    private Coroutine phaseCycleCoroutine;

    [SerializeField] private float phaseDuration = 30; // 10 seconds for testing

    public override void Initialize(Vector3 position, FacilityDirections direction, int count)
    {
        base.Initialize(position, direction, count);

        SetPhase(BhojanalayaPhase.Processing);
        phaseCycleCoroutine = StartCoroutine(PhaseCycle());
    }

    public override bool IsSpaceAvailableInFacility()
    {
        if (currentPhase == BhojanalayaPhase.Processing)
        {
            return currentCapacityCount < MaxCapacityCount;
        }

        return false;
    }

    private IEnumerator PhaseCycle()
    {
        while (true)
        {
            SetPhase(BhojanalayaPhase.Processing);
            AdmitDevoteesFromWaitingList();
            yield return StartCoroutine(UpdatePhaseTimer(BhojanalayaPhase.Processing));

            SetPhase(BhojanalayaPhase.Serving);
            yield return StartCoroutine(UpdatePhaseTimer(BhojanalayaPhase.Serving));

            OnServeTimeCompleted();

            //SetPhase(BhojanalayaPhase.Cleaning);
            //yield return StartCoroutine(UpdatePhaseTimer(BhojanalayaPhase.Cleaning));
        }
    }

    private IEnumerator UpdatePhaseTimer(BhojanalayaPhase phase)
    {
        float elapsedTime = 0f;

        phaseDuration = serveTime;

        //phaseDuration = phase switch
        //{
        //    BhojanalayaPhase.Processing => phaseTimeConfigs.ProcessingPhaseTime,
        //    BhojanalayaPhase.Serving => phaseTimeConfigs.ServingPhaseTime,
        //    BhojanalayaPhase.Cleaning => phaseTimeConfigs.CleaningPhaseTime,
        //    _ => phaseTimeConfigs.ProcessingPhaseTime
        //};

        while (elapsedTime < phaseDuration)
        {
            elapsedTime += Time.deltaTime;
            float normalizedTime = elapsedTime / phaseDuration;

            // Update the UI timer fill amount
            facilityWorldUIHandler.UpdateFillAmount(normalizedTime);

            yield return null;
        }

        facilityWorldUIHandler.UpdateFillAmount(1f);
    }

    private void SetPhase(BhojanalayaPhase newPhase)
    {
        currentPhase = newPhase;
        facilityWorldUIHandler.UpdatePhaseUI(currentPhase);
    }

    public override void OnVisitorEntered(IVisitor visitor)
    {
        if (currentPhase == BhojanalayaPhase.Processing)
        {
            if (currentCapacityCount < maxCapacityCount)
            {
                // Bring in the devotee
                currentCapacityCount++;
                facilityWorldUIHandler.UpdateCapacityUI();

                visitorsQueue.Enqueue(visitor);
            }
        }
    }

    private void AdmitDevoteesFromWaitingList()
    {
        int spotsAvailable = maxCapacityCount;
        int devoteesToAdmit = Mathf.Min(spotsAvailable, visitorsWaitingQueue.Count);

        for (int i = 0; i < devoteesToAdmit; i++)
        {
            if (visitorsWaitingQueue.TryDequeue(out IVisitor visitor))
            {
                if (visitor is DevoteeStateManager devotee)
                {
                    var signalManager = ServiceLocator.GetService<ISignalManager>();

                    OnDevoteeWaitingSignal signal = new()
                    {
                        devotee = devotee
                    };

                    signalManager.SendSignal(signal);
                }
            }
        }
    }

    protected override void OnServeTimeCompleted()
    {
        int devoteesToExit = currentCapacityCount;

        OnVisitorServeCompleted(devoteesToExit);

        currentCapacityCount = 0;
        facilityWorldUIHandler.UpdateCapacityUI();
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
        //UpdateMissions(bhojanalayaCapacityUpgradeMissions, MaxCapacityCount);
    }

    public override void UpgradeSpecialItem()
    {
        // Subscribe to event before upgrade
        OnSpecialItemUpgradedEvent += OnFoodUpgraded;
        base.UpgradeSpecialItem();
        // Unsubscribe after upgrade
        OnSpecialItemUpgradedEvent -= OnFoodUpgraded;
    }

    private void OnFoodUpgraded()
    {
        UpdateMissions(UpgradeType.ADD_SPECIALITEM, (int)extraPunyaFromSpecialItem);
        //UpdateMissions(bhojanalayaFoodMissions, (int)extraPunyaFromSpecialItem);
    }
}