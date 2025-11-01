using System;
using Nukebox.Games.MissionSystem.Core;
using Nukebox.Input;
using PrimaryMeta;
using System.Collections.Generic;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;
using System.Collections;
using Nukebox.Games.GameSaveSystem.Data;

public class Satsang : Facility
{
    private IDevoteePrayerManager devoteeVisitMultiplier;
    private Dictionary<IVisitor, Coroutine> activeVisitors = new Dictionary<IVisitor, Coroutine>();

    ISignalManager signalManager;

    [SerializeField] private EconomyConfig config;

    protected override void Awake()
    {
        //base.Awake();
        devoteeVisitMultiplier = ServiceLocator.GetService<IDevoteePrayerManager>();
        signalManager = ServiceLocator.GetService<ISignalManager>();

        isUnlocked = true;

        facilityAnimator ??= GetComponent<FacilityAnimator>();

        var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
        punyaPerDevoteeServed = (long)(config.SatsangPunya * divinityLevel * config.BuildingPunyaMultiplier);
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnDivinityLevelIncreased>(OnBuildingUpgraded);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<OnDivinityLevelIncreased>(OnBuildingUpgraded);
    }

    protected override void OnBuildingUpgraded(OnDivinityLevelIncreased signal = null)
    {
        if (signal != null)
        {
            var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
            punyaPerDevoteeServed = (long)(config.SatsangPunya * divinityLevel * config.BuildingPunyaMultiplier);
        }
    }

    public override void OnVisitorEntered(IVisitor visitor)
    {
        Coroutine visitorCoroutine = StartCoroutine(ProcessVisitor(visitor));
        activeVisitors.Add(visitor, visitorCoroutine);

        currentCapacityCount++;
        facilityWorldUIHandler?.UpdateCapacityUI();
    }

    public override bool IsSpaceAvailableInFacility()
    {
        return true; // Temple always has infinite capacity
    }

    private IEnumerator ProcessVisitor(IVisitor visitor)
    {
        float prayerTime = serveTime * devoteeVisitMultiplier.GetPrayerTimeMultiplier();
        float elapsedTime = 0f;

        while (elapsedTime < prayerTime)
        {
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        currentCapacityCount--;
        facilityWorldUIHandler?.UpdateCapacityUI();

        activeVisitors.Remove(visitor);

        signalManager ??= ServiceLocator.GetService<ISignalManager>();
        GenerateRevenue();

        if (visitor is DevoteeStateManager devotee)
        {
            OnDevoteeProcessingSignal signal = new()
            {
                devotee = devotee,
                isFromTemple = true,
                exitPointTransform = facilityExitPoint
            };
            signalManager.SendSignal(signal);
        }
        else if (visitor is SaadhuStateManager saadhu)
        {
            OnSaadhuProcessingSignal signal = new()
            {
                saadhu = saadhu,
                isFromTemple = true,
                exitPointTransform = facilityExitPoint
            };
            signalManager.SendSignal(signal);
        }
    }

    protected override void OpenUpgradeMenu()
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

    private void OnDestroy()
    {
        // Clean up any active coroutines when temple is destroyed
        foreach (var coroutine in activeVisitors.Values)
        {
            if (coroutine != null)
            {
                StopCoroutine(coroutine);
            }
        }
        activeVisitors.Clear();
    }
}