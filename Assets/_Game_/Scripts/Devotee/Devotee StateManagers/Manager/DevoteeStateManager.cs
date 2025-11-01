using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nukebox.Games.DistanceMonitor;
using UnityEngine;
using UnityEngine.AI;
using Utils.ServiceLocator;
using Utils.Signals;
using Random = UnityEngine.Random;

public class DevoteeStateManager : MonoBehaviour, IVisitor
{
    [Header("State Machines:")]
    [SerializeField] private MovementStateMachine movementStateMachine;
    public MovementStateMachine MovementStateMachine => movementStateMachine;

    [SerializeField] private ActivityStateMachine activityStateMachine;
    public ActivityStateMachine ActivityStateMachine => activityStateMachine;

    [Header("Cached References:")]
    [SerializeField] private DevoteeMovementController devoteeMovementController;
    public DevoteeMovementController DevoteeMovementController => devoteeMovementController;

    [SerializeField] private Devotee devotee;
    public Devotee Devotee => devotee;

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

    private CancellationTokenSource monitorDestinationCTS;

    [Header("Visit Probability:")]
    [SerializeField] private FacilityVisitProbability shoelockerVisitProbability;
    [SerializeField] private FacilityVisitProbability waterCleansVisitProbability;
    [SerializeField] private FacilityVisitProbability flowerShopVisitProbability;
    [SerializeField] private FacilityVisitProbability prasadShopVisitProbability;
    [SerializeField] private FacilityVisitProbability bhojanalayaVisitProbability;
    [SerializeField] private FacilityVisitProbability bookshopVisitProbability;
    [SerializeField] private FacilityVisitProbability clothesShopVisitProbability;
    [SerializeField] private FacilityVisitProbability diyaShopVisitProbability;
    [SerializeField] private FacilityVisitProbability souvenirShopVisitProbability;

    [NaughtyAttributes.ReadOnly][SerializeField] private bool hasVisitedTemple = false;

    [SerializeField] FacilityTypes[] visitOrder =
    {
        FacilityTypes.SHOELOCKER,
        FacilityTypes.FLOWERSHOP,
        FacilityTypes.WASHAREA,
        FacilityTypes.TEMPLE,
        FacilityTypes.SHIVASTATUE,
        FacilityTypes.PRASADCOUNTER,
        FacilityTypes.BHOJANALAYA,
        FacilityTypes.SHOELOCKER
    };

    [SerializeField] private List<FacilityTypes> mandatoryFacilityToWait;

    [SerializeField] private ServeDevoteeMissionConfigSO serveDevoteeMissionConfigSO;
    public ServeDevoteeMissionConfigSO ServeDevoteeMissionConfigSO => serveDevoteeMissionConfigSO;

    private static readonly List<Type> SpecialFacilityTypes = new List<Type>
    {
        typeof(Temple),
        typeof(GaneshaTemple),
        typeof(Satsang),
        typeof(ShivaController),
        typeof(Karthikeya)
    };

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
        
    }

    private void Start()
    {
        
    }

    private void OnEnable()
    {
        devoteeMovementController.NavMeshAgent.avoidancePriority = Random.Range(30, 100);
        signalManager.AddListener<TempleEntryExitPointsChangedSignal>(OnTempleEntryExitPointsChanged);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<TempleEntryExitPointsChangedSignal>(OnTempleEntryExitPointsChanged);
        //if (devoteeMovementController.NavMeshAgent != null)
        //    OptimizedDistanceMonitor.StopMonitoring(devoteeMovementController.NavMeshAgent);
    }

    private void OnTempleEntryExitPointsChanged(TempleEntryExitPointsChangedSignal signal)
    {
        if (currentFacilityToVisit != null &&
            currentFacilityToVisit is Temple &&
            currentFacilityToVisit == signal.Temple)
        {
            if (devoteeMovementController.NavMeshAgent.isActiveAndEnabled &&
                devoteeMovementController.NavMeshAgent.isOnNavMesh)
            {

                devoteeMovementController.MoveTo(currentFacilityToVisit.FacilityEntryPoint.position);
            }
        }
    }

    public void Initialize()
    {
        facilityManager ??= ServiceLocator.GetService<FacilityManager>();

        InitializeProbability();
        InitializeStateMachines();
        QueueFacilities();
        StartStateMachine();
    }

    #region Initialize Probability
    private void InitializeProbability()
    {
        ProbabilitySystem.Initialize(FacilityTypes.BHOJANALAYA.ToString(), bhojanalayaVisitProbability);
        ProbabilitySystem.Initialize(FacilityTypes.FLOWERSHOP.ToString(), flowerShopVisitProbability);
        ProbabilitySystem.Initialize(FacilityTypes.PRASADCOUNTER.ToString(), prasadShopVisitProbability);
        ProbabilitySystem.Initialize(FacilityTypes.SHOELOCKER.ToString(), shoelockerVisitProbability);
        ProbabilitySystem.Initialize(FacilityTypes.WASHAREA.ToString(), waterCleansVisitProbability);
        ProbabilitySystem.Initialize(FacilityTypes.BOOKSTORE.ToString(), bookshopVisitProbability);
        ProbabilitySystem.Initialize(FacilityTypes.DIYASHOP.ToString(), diyaShopVisitProbability);
        ProbabilitySystem.Initialize(FacilityTypes.SOUVENIRSHOP.ToString(), souvenirShopVisitProbability);
        ProbabilitySystem.Initialize(FacilityTypes.CLOTHSHOP.ToString(), clothesShopVisitProbability);
    }
    #endregion

    private void InitializeStateMachines()
    {
        movementStateMachine = new MovementStateMachine(this);
        movementStateMachine.Initialize(movementStateMachine.stateMapping[nameof(SpawnState)]);
    }

    private static System.Random random = new System.Random(); // Shared Random instance
    private static Dictionary<FacilityTypes, int> mandatoryFacilityIndexes = new Dictionary<FacilityTypes, int>
    {
        { FacilityTypes.SHOELOCKER, 0 },
        { FacilityTypes.WASHAREA, 0 },
        { FacilityTypes.BHOJANALAYA, 0 }
    };

    private void QueueFacilities()
    {
        facilityVisitQueue.Clear();

        foreach (var type in visitOrder)
        {
            var facilitiesOfType = facilityManager.AvailableFacilities
                .Where(facility => facility.FacilityType == type)
                .ToList();

            if (facilitiesOfType.Count == 0)
                continue; // Skip if no facilities of this type available

            var isMandatoryFacility = type == FacilityTypes.SHOELOCKER ||
                                     type == FacilityTypes.WASHAREA ||
                                     type == FacilityTypes.BHOJANALAYA;

            Facility facility;

            if (isMandatoryFacility)
            {
                // Equal distribution using round-robin
                facility = GetNextMandatoryFacility(type, facilitiesOfType);
            }
            else
            {
                // Use your existing logic for non-mandatory facilities
                facility = GetAvailableFacilityInstance(facilitiesOfType);
            }

            if (facility != null)
            {
                facilityVisitQueue.Enqueue(facility);
            }
        }
    }

    private Facility GetNextMandatoryFacility(FacilityTypes type, List<Facility> facilitiesOfType)
    {
        if (facilitiesOfType.Count == 0)
            return null;

        // Get current index for this facility type
        int currentIndex = mandatoryFacilityIndexes[type];

        // Select facility at current index
        Facility selectedFacility = facilitiesOfType[currentIndex];

        // Update index for next devotee (round-robin)
        mandatoryFacilityIndexes[type] = (currentIndex + 1) % facilitiesOfType.Count;

        return selectedFacility;
    }

    private Facility GetAvailableFacilityInstance(List<Facility> facilitiesOfType)
    {
        return facilitiesOfType.FirstOrDefault(facility => facility.IsSpaceAvailableInFacility());
    }

    //private bool IsFacilityFull(Facility facility)
    //{
    //    return !facility.IsSpaceAvailableInFacility(); // Fix: Inverting logic to correctly check if it's full
    //}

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
        StopMonitoring();

        monitorDestinationCTS = new CancellationTokenSource();

        //if (monitorDestinationCoroutine != null)
        //{
        //    StopCoroutine(monitorDestinationCoroutine);
        //}
        //monitorDestinationCoroutine = StartCoroutine(CheckIfNearDestination());

        CheckIfNearDestinationAsync(monitorDestinationCTS.Token).Forget();

        // OptimizedDistanceMonitor.StartMonitoring(devoteeMovementController.NavMeshAgent, OnReachDestination);
    }

    StopFollowingSignal stopFollowingSignal;

    private void OnReachDestination()
    {
        // This is the callback that OptimizedDistanceMonitor will trigger
        Debug.Log($"{name} reached facility!");
        StopMonitoring();
        OnReachFacility();

        stopFollowingSignal = new StopFollowingSignal()
        {
            devoteeInstanceID = transform.GetInstanceID()
        };
        signalManager.SendSignal(stopFollowingSignal);
    }

    //private IEnumerator CheckIfNearDestination()
    //{
    //    var agent = devoteeMovementController.NavMeshAgent;

    //    while (true)
    //    {
    //        yield return null;

    //        // Ensure agent is active and on the NavMesh
    //        if (!agent.isActiveAndEnabled || !agent.isOnNavMesh)
    //            continue;

    //        if (!agent.pathPending && agent.remainingDistance < 0.5f)
    //        {
    //            StopMonitoring();
    //            OnReachFacility();

    //            stopFollowingSignal = new StopFollowingSignal()
    //            {
    //                devoteeInstanceID = transform.GetInstanceID()
    //            };
    //            signalManager.SendSignal(stopFollowingSignal);

    //            yield break;
    //        }
    //    }
    //}

    private async UniTaskVoid CheckIfNearDestinationAsync(CancellationToken token)
    {
        var agent = devoteeMovementController.NavMeshAgent;

        while (!token.IsCancellationRequested)
        {
            await UniTask.Yield(PlayerLoopTiming.Update, token);

            if (!agent.isActiveAndEnabled || !agent.isOnNavMesh)
                continue;

            if (!agent.pathPending && agent.remainingDistance < 0.5f)
            {
                StopMonitoring();
                OnReachFacility();

                stopFollowingSignal = new StopFollowingSignal()
                {
                    devoteeInstanceID = transform.GetInstanceID()
                };
                signalManager.SendSignal(stopFollowingSignal);
                return;
            }
        }
    }

    private void StopMonitoring()
    {
        if (monitorDestinationCTS != null)
        {
            monitorDestinationCTS.Cancel();
            monitorDestinationCTS.Dispose();
            monitorDestinationCTS = null;
        }

        //if (monitorDestinationCoroutine != null)
        //{
        //    StopCoroutine(monitorDestinationCoroutine);
        //    monitorDestinationCoroutine = null;
        //}
        //if (devoteeMovementController.NavMeshAgent != null)
        //    OptimizedDistanceMonitor.StopMonitoring(devoteeMovementController.NavMeshAgent);
    }
    #endregion

    private void OnReachFacility()
    {
        if (currentFacilityToVisit.IsSpaceAvailableInFacility())
        {
            //Go inside
            if (currentFacilityToVisit is Temple) hasVisitedTemple = true;

            movementStateMachine.TransitionTo(movementStateMachine.stateMapping[nameof(ProcessingState)]);
        }
        else
        {
            if(mandatoryFacilityToWait.Contains(currentFacilityToVisit.FacilityType))
            {
                movementStateMachine.TransitionTo(movementStateMachine.stateMapping[nameof(WaitingState)]);
            }
            else
            {
                movementStateMachine.TransitionTo(movementStateMachine.stateMapping[nameof(WalkState)]);
            }
        }
    }

    public void CheckIfCharacterShouldProceedToNextFacility(Facility nextFacility)
    {
        currentFacilityToVisit = nextFacility;

        bool isSpecialFacility = SpecialFacilityTypes.Any(type => type.IsInstanceOfType(nextFacility));

        if (isSpecialFacility)
        {
            devoteeMovementController.MoveTo(nextFacility.FacilityEntryPoint.position);
            MonitorDistance();
            return;
        }

        var shouldVisitFacility = ProbabilitySystem.GetRandomItem<bool>(nextFacility.FacilityType.ToString());

        if (shouldVisitFacility)
        {
            Vector3 targetPosition = nextFacility.FacilityEntryPoint.position;

            switch (nextFacility)
            {
                case ShoeLocker:
                    targetPosition = !hasVisitedTemple
                        ? nextFacility.FacilityEntryPoint.position
                        : nextFacility.FacilityExitPoint.position;
                    break;
            }

            devoteeMovementController.MoveTo(targetPosition);
            MonitorDistance();
        }
        else
        {
            movementStateMachine.TransitionTo(movementStateMachine.stateMapping[nameof(WalkState)]);
        }
    }

    #region On Devotee Visited Evrything
    public void OnDevoteeTrailCompleted()
    {
        devoteeMovementController.MoveTo(devotee.ExitPoint.position);
        var token = this.GetCancellationTokenOnDestroy();
        WaitAndReleaseDevoteeAsync(token).Forget();
        //StartCoroutine(WaitAndReleaseDevotee());
    }

    private async UniTaskVoid WaitAndReleaseDevoteeAsync(CancellationToken token)
    {
        var agent = devoteeMovementController.NavMeshAgent;

        if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh)
        {
            Debug.LogWarning("NavMeshAgent is not valid or not on NavMesh. Aborting WaitAndReleaseDevotee.");
            return;
        }

        while (!token.IsCancellationRequested)
        {
            if (!agent.isActiveAndEnabled || !agent.isOnNavMesh)
            {
                Debug.LogWarning("NavMeshAgent became invalid during WaitAndReleaseDevotee.");
                return;
            }

            if (!agent.pathPending && agent.remainingDistance <= 0.1f)
                break;

            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }

        OnReachingExitPoint();
    }

    //private IEnumerator WaitAndReleaseDevotee()
    //{
    //    var agent = devoteeMovementController.NavMeshAgent;

    //    if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh)
    //    {
    //        Debug.LogWarning("NavMeshAgent is not valid or not on NavMesh. Aborting WaitAndReleaseDevotee.");
    //        yield break;
    //    }

    //    while (true)
    //    {
    //        // Continuously check validity
    //        if (!agent.isActiveAndEnabled || !agent.isOnNavMesh)
    //        {
    //            Debug.LogWarning("NavMeshAgent became invalid during WaitAndReleaseDevotee.");
    //            yield break;
    //        }

    //        if (!agent.pathPending && agent.remainingDistance <= 0.1f)
    //            break;

    //        yield return null;
    //    }

    //    OnReachingExitPoint();
    //}

    private void OnReachingExitPoint()
    {
        ResetDevotee();

        devotee.ReleaseDevotee();
    }

    private void ResetDevotee()
    {
        transform.position = Vector3.zero;
        hasVisitedTemple = false;
        facilityVisitQueue.Clear();
        StopMonitoring();
    }
    #endregion
}
