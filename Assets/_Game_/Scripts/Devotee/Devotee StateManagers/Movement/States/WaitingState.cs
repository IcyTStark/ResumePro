using System.Collections;
using DG.Tweening;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

public class WaitingState : IState
{
    private DevoteeStateManager devotee;

    public WaitingState(DevoteeStateManager devotee) => this.devotee = devotee;

    private ISignalManager signalManager;

    public void Enter()
    {
        signalManager ??= ServiceLocator.GetService<ISignalManager>();

        signalManager.AddListener<OnDevoteeWaitingSignal>(OnDevoteeWaitingEnded);

        Execute();
    }

    public void Execute()
    {
        devotee.DevoteeMovementController.ToggleNavMeshAgent();

        devotee.CurrentFacilityToVisit.OnVisitorEnteredWaitingList(devotee);
    }

    private void OnDevoteeWaitingEnded(OnDevoteeWaitingSignal signal)
    {
        if (devotee == signal.devotee)
        {
            devotee.DevoteeMovementController.ToggleNavMeshAgent();

            devotee.MovementStateMachine.TransitionTo(devotee.MovementStateMachine.stateMapping[nameof(ProcessingState)]);
        }
    }

    public void Exit()
    {
        signalManager.RemoveListener<OnDevoteeWaitingSignal>(OnDevoteeWaitingEnded);
    }
}

public class OnDevoteeWaitingSignal
{
    public DevoteeStateManager devotee;
}