using System.Collections;
using DG.Tweening;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

public class SaadhuWaitingState : IState
{
    private SaadhuStateManager saadhu;

    public SaadhuWaitingState(SaadhuStateManager saadhu) => this.saadhu = saadhu;

    private ISignalManager signalManager;

    public void Enter()
    {
        signalManager ??= ServiceLocator.GetService<ISignalManager>();

        signalManager.AddListener<OnDevoteeWaitingSignal>(OnDevoteeWaitingEnded);

        Execute();
    }

    public void Execute()
    {
        saadhu.SaadhuMovementController.ToggleNavMeshAgent();

        //saadhu.CurrentFacilityToVisit.OnDevoteeEnteredWaitingList(saadhu);
    }

    private void OnDevoteeWaitingEnded(OnDevoteeWaitingSignal signal)
    {
        //if (saadhu == signal.saadhu)
        //{
        //    saadhu.DevoteeMovementController.ToggleNavMeshAgent();

        //    saadhu.MovementStateMachine.TransitionTo(saadhu.MovementStateMachine.stateMapping[nameof(ProcessingState)]);
        //}
    }

    public void Exit()
    {
        signalManager.RemoveListener<OnDevoteeWaitingSignal>(OnDevoteeWaitingEnded);
    }
}