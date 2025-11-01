using System;
using Utils.Signals;
using Utils.ServiceLocator;
using System.Collections.Generic;

[Serializable]
public class MovementStateMachine
{
    public IState CurrentState { get; private set; }
    public Dictionary<string, IState> stateMapping = new();

    private ISignalManager signalManager;

    private DevoteeStateManager devoteeStateManager;

    //Constructor
    public MovementStateMachine(DevoteeStateManager devoteeStateManager)
    {
        this.devoteeStateManager = devoteeStateManager;

        stateMapping = new()
        {
            { nameof(SpawnState), new SpawnState(devoteeStateManager) },
            { nameof(WalkState), new WalkState(devoteeStateManager) },
            { nameof(ProcessingState), new ProcessingState(devoteeStateManager) },
            { nameof(WaitingState), new WaitingState(devoteeStateManager) },
        };

        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    //Destructor
    ~MovementStateMachine()
    {

    }

    public void Initialize(IState state)
    {
        CurrentState = state;
        state.Enter();

        SendStateChangeSignal(state);
    }

    public void TransitionTo(IState nextState)
    {
        CurrentState.Exit();
        CurrentState = nextState;
        nextState.Enter();

        SendStateChangeSignal(nextState);
    }

    public void Execute() => CurrentState?.Execute();

    private void SendStateChangeSignal(IState state)
    {
        OnDevoteeMovementStateChangedSignal signal = new OnDevoteeMovementStateChangedSignal
        {
            InstanceID = devoteeStateManager.Devotee.DevoteeData.devoteeID,
            CurrentState = state
        };

        signalManager.SendSignal(signal);
    }
}
