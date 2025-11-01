using System.Collections;
using UnityEngine;
using DG.Tweening;

using Utils.Signals;
using Utils.ServiceLocator;
using Nukebox.Games.MissionSystem.Core;
using System;
using Nukebox.Games.GameSaveSystem.Data;

public class ProcessingState : IState
{
    private DevoteeStateManager devotee;

    public ProcessingState(DevoteeStateManager devotee) => this.devotee = devotee;

    private ISignalManager signalManager;

    public void Enter()
    {
        signalManager ??= ServiceLocator.GetService<ISignalManager>();

        signalManager.AddListener<OnDevoteeProcessingSignal>(OnDevoteeServedByFacility);

        Execute();
    }

    public void Execute()
    {
        ServeDevotee();
    }

    private void ServeDevotee()
    {
        devotee.Devotee.FadeDevotee(isEnteringAFacility: true);
        //transform.DOScale(Vector3.zero, 0.1f);
        devotee.DevoteeMovementController.ToggleNavMeshAgent();

        //devotee.VfxPlayer.PlayVFX(devotee.Devotee.CharacterDisappearVFX, 1f);

        devotee.CurrentFacilityToVisit.OnVisitorEntered(devotee);
    }

    private void OnDevoteeServedByFacility(OnDevoteeProcessingSignal signal)
    {
        if (devotee == signal.devotee)
        {
            if (signal.isFromTemple)
            {
                devotee.transform.position =
                    signal.exitPointTransform != null ?
                    signal.exitPointTransform.position :
                    devotee.transform.position;

                devotee.Devotee.ToggleCharacterFlipByDirection(false);
            }

            //devotee.VfxPlayer.PlayVFX(devotee.Devotee.CharacterDisappearVFX, 1f);

            devotee.Devotee.FadeDevotee(isEnteringAFacility: false, ()=>
            {
                devotee.DevoteeMovementController.ToggleNavMeshAgent();
                devotee.MovementStateMachine.TransitionTo(devotee.MovementStateMachine.stateMapping[nameof(WalkState)]);

                UpdateServedMissionTracker();
            });
        }
    }

    private void UpdateServedMissionTracker()
    {
        foreach (var missionId in devotee.ServeDevoteeMissionConfigSO.MissionIDs)
        {
            MissionEvents.OnMissionProgress?.Invoke(missionId, 1);
        }

        try
        {
            SaveSystemHelper.Analytics.ModifyData(d => d.totalDevoteesServed++);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }
    }

    public void Exit()
    {
        signalManager.RemoveListener<OnDevoteeProcessingSignal>(OnDevoteeServedByFacility);
    }
}

public class OnDevoteeProcessingSignal
{
    public DevoteeStateManager devotee;
    public bool isFromTemple;
    public Transform exitPointTransform;
}