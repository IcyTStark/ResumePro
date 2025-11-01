public class SaadhuSpawnState : IState
{
    private SaadhuStateManager saadhu;

    public SaadhuSpawnState(SaadhuStateManager devotee) => this.saadhu = devotee;

    public void Enter()
    {
    }

    public void Execute()
    {
        saadhu.MovementStateMachine.TransitionTo(saadhu.MovementStateMachine.stateMapping[nameof(SaadhuWalkState)]);
    }

    public void Exit()
    {
    }
}