public class SpawnState : IState
{
    private DevoteeStateManager devotee;

    public SpawnState(DevoteeStateManager devotee) => this.devotee = devotee;

    public void Enter()
    {
    }

    public void Execute()
    {
        devotee.MovementStateMachine.TransitionTo(devotee.MovementStateMachine.stateMapping[nameof(WalkState)]);
    }

    public void Exit()
    {
    }
}