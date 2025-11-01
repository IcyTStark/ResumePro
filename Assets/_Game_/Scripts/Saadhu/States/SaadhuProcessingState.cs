using System.Collections;
using UnityEngine;
using DG.Tweening;

using Utils.Signals;
using Utils.ServiceLocator;

public class SaadhuProcessingState : IState
{
    private SaadhuStateManager saadhu;

    public SaadhuProcessingState(SaadhuStateManager saadhu) => this.saadhu = saadhu;

    private ISignalManager signalManager;

    public void Enter()
    {
        signalManager ??= ServiceLocator.GetService<ISignalManager>();

        signalManager.AddListener<OnSaadhuProcessingSignal>(OnSaadhuServedByFacility);

        Execute();
    }

    public void Execute()
    {
        ServeSaadu();
    }

    private void ServeSaadu()
    {
        saadhu.Saadhu.FadeSaadhu(isEnteringAFacility: true);
        saadhu.SaadhuMovementController.ToggleNavMeshAgent();

        saadhu.CurrentFacilityToVisit.OnVisitorEntered(saadhu);
    }

    private void OnSaadhuServedByFacility(OnSaadhuProcessingSignal signal)
    {
        if (saadhu == signal.saadhu)
        {
            if (signal.isFromTemple)
            {
                saadhu.transform.position =
                    signal.exitPointTransform != null ?
                    signal.exitPointTransform.position :
                    saadhu.transform.position;

                saadhu.Saadhu.ToggleCharacterFlipByDirection(false);
            }

            saadhu.Saadhu.FadeSaadhu(isEnteringAFacility: false,() =>
            {
                saadhu.SaadhuMovementController.ToggleNavMeshAgent();
                saadhu.MovementStateMachine.TransitionTo(saadhu.MovementStateMachine.stateMapping[nameof(SaadhuWalkState)]);
            });
        }
    }

    public void Exit()
    {
        signalManager.RemoveListener<OnSaadhuProcessingSignal>(OnSaadhuServedByFacility);
    }
}

public class OnSaadhuProcessingSignal
{
    public SaadhuStateManager saadhu;
    public bool isFromTemple;
    public Transform exitPointTransform;
}
