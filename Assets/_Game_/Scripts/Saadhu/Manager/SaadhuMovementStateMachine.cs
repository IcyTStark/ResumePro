using System.Collections.Generic;

public class SaadhuMovementStateMachine
{
    public IState CurrentState { get; private set; }
    public Dictionary<string, IState> stateMapping = new();

    private SaadhuStateManager saadhuStateManager;

    //Constructor
    public SaadhuMovementStateMachine(SaadhuStateManager saadhuStateManager)
    {
        this.saadhuStateManager = saadhuStateManager;

        stateMapping = new()
        {
            { nameof(SaadhuSpawnState), new SaadhuSpawnState(saadhuStateManager) },
            { nameof(SaadhuWalkState), new SaadhuWalkState(saadhuStateManager) },
            { nameof(SaadhuProcessingState), new SaadhuProcessingState(saadhuStateManager) },
            { nameof(SaadhuWaitingState), new SaadhuWaitingState(saadhuStateManager) },
        };
    }

    //Destructor
    ~SaadhuMovementStateMachine()
    {

    }

    public void Initialize(IState state)
    {
        CurrentState = state;
        state.Enter();
    }

    public void TransitionTo(IState nextState)
    {
        CurrentState.Exit();
        CurrentState = nextState;
        nextState.Enter();
    }

    public void Execute() => CurrentState?.Execute();
}