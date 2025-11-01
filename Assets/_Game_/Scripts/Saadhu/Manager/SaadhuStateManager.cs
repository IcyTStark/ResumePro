using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Nukebox.Games.DistanceMonitor;
using UnityEngine;
using UnityEngine.AI;
using Utils.ServiceLocator;
using Utils.Signals;

public class SaadhuStateManager : MonoBehaviour, IVisitor
{
    [Header("State Machines:")]
    [SerializeField] private SaadhuMovementStateMachine movementStateMachine;
    public SaadhuMovementStateMachine MovementStateMachine => movementStateMachine;

    [Header("Cached References:")]
    [SerializeField] private SaadhuMovementController saadhuMovementController;
    public SaadhuMovementController SaadhuMovementController => saadhuMovementController;

    [SerializeField] private Saadhu saadhu;
    public Saadhu Saadhu => saadhu;

    [SerializeField] private VFXPlayer vfxPlayer;
    public VFXPlayer VfxPlayer => vfxPlayer;

    private Coroutine monitorDestinationCoroutine;

    [Header("Facility Manager:")]
    private FacilityManager facilityManager;

    [Header("Queue System:")]
    private Queue<Facility> facilityVisitQueue = new();
    public Queue<Facility> FacilityVisitQueue => facilityVisitQueue;

    private ISignalManager signalManager;

    private Facility currentFacilityToVisit;
    public Facility CurrentFacilityToVisit => currentFacilityToVisit;

    [NaughtyAttributes.ReadOnly][SerializeField] private bool hasVisitedTemple = false;

    [SerializeField]
    FacilityTypes[] visitOrder =
    {
        FacilityTypes.TEMPLE
    };

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
        facilityManager = ServiceLocator.GetService<FacilityManager>();

        InitializeStateMachines();
    }

    public void OnEnable()
    {
        Initialize();
        signalManager.AddListener<SaadhuAdWatchClaimed>(OnSaadhuWatchAdClaimed);
    }

    private void OnSaadhuWatchAdClaimed(SaadhuAdWatchClaimed claimed)
    {
        OnReachingExitPoint();
    }

    public void OnDisable()
    {
        signalManager.RemoveListener<SaadhuAdWatchClaimed>(OnSaadhuWatchAdClaimed);
        //if (saadhuMovementController.NavMeshAgent != null)
        //    OptimizedDistanceMonitor.StopMonitoring(saadhuMovementController.NavMeshAgent);
    }

    public void Initialize()
    {
        QueueFacilities();
        StartStateMachine();
    }

    private void InitializeStateMachines()
    {
        movementStateMachine ??= new SaadhuMovementStateMachine(this);
        movementStateMachine.Initialize(movementStateMachine.stateMapping[nameof(SaadhuSpawnState)]);
    }

    private void QueueFacilities()
    {
        facilityVisitQueue.Clear();

        foreach (var type in visitOrder)
        {
            var facilitiesOfType = facilityManager.AvailableFacilities
                .Where(facility => facility.FacilityType == type)
                .ToList();

            Facility facility = GetAvailableFacilityInstance(facilitiesOfType);

            if (facility != null)
            {
                facilityVisitQueue.Enqueue(facility);
            }
        }
    }

    private Facility GetAvailableFacilityInstance(List<Facility> facilitiesOfType)
    {
        return facilitiesOfType.FirstOrDefault(facility => facility.IsSpaceAvailableInFacility());
    }

    private bool IsFacilityFull(Facility facility)
    {
        return facility.IsSpaceAvailableInFacility();
    }

    #region Monitor Destination
    private void StartStateMachine()
    {
        movementStateMachine.Execute();
    }

    public void MonitorDistance()
    {
        if (monitorDestinationCoroutine != null)
        {
            StopCoroutine(monitorDestinationCoroutine);
        }
        monitorDestinationCoroutine = StartCoroutine(CheckIfNearDestination());

       // OptimizedDistanceMonitor.StartMonitoring(saadhuMovementController.NavMeshAgent, OnReachDestination);
    }

    private void OnReachDestination()
    {
        // This gets called when NavMeshAgent arrives
        StopMonitoring();
        OnReachFacility();
    }

    private IEnumerator CheckIfNearDestination()
    {
        while (true)
        {
            yield return null;
            if (!saadhuMovementController.NavMeshAgent.pathPending && saadhuMovementController.NavMeshAgent.remainingDistance < 0.5f)
            {
                StopMonitoring();
                OnReachFacility();
            }
        }
    }

    private void StopMonitoring()
    {
        if (monitorDestinationCoroutine != null)
        {
            StopCoroutine(monitorDestinationCoroutine);
            monitorDestinationCoroutine = null;
        }
        //if (saadhuMovementController.NavMeshAgent != null)
        //    OptimizedDistanceMonitor.StopMonitoring(saadhuMovementController.NavMeshAgent);
    }
    #endregion

    private void OnReachFacility()
    {
        if (currentFacilityToVisit.IsSpaceAvailableInFacility())
        {
            //Go inside
            if (currentFacilityToVisit is Temple) hasVisitedTemple = true;

            movementStateMachine.TransitionTo(movementStateMachine.stateMapping[nameof(SaadhuProcessingState)]);
        }
    }

    public void CheckIfCharacterShouldProceedToNextFacility(Facility nextFacility)
    {
        currentFacilityToVisit = nextFacility;

        if (nextFacility is Temple)
        {
            saadhuMovementController.MoveTo(nextFacility.FacilityEntryPoint.position);
            MonitorDistance();
            return;
        }
    }

    #region On Devotee Visited Evrything
    public void OnSaadhuTrailCompleted()
    {
        saadhuMovementController.MoveTo(saadhu.ExitPoint.position);
        StartCoroutine(WaitAndReleaseSaadhu());
    }

    private IEnumerator WaitAndReleaseSaadhu()
    {
        var agent = saadhuMovementController.NavMeshAgent;
        var waitInterval = new WaitForSeconds(0.1f); // Check every 100ms instead of every frame

        while (agent.pathPending || agent.remainingDistance > 0.1f)
        {
            yield return waitInterval; // MUCH better than yield return null
        }

        OnReachingExitPoint();
    }

    private void OnReachingExitPoint()
    {
        ResetSaadhu();

        saadhu.DeactivateSaadhu();
    }

    private void ResetSaadhu()
    {
        transform.position = saadhu.EntryPoint.position;
        hasVisitedTemple = false;
        facilityVisitQueue.Clear();
        StopMonitoring();   
    }
    #endregion
}