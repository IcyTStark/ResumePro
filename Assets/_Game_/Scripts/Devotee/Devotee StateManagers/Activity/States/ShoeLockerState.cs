public class ShoeLockerState : IState
{
    private DevoteeStateManager devotee;

    public ShoeLockerState(DevoteeStateManager devotee) => this.devotee = devotee;

    public void Enter()
    {
        CustomDebug.Log(this.GetType().Name, "Entered this state");
    }

    public void Execute()
    {
        CustomDebug.Log(this.GetType().Name, "Executing this state");

        
    }

    public void Exit()
    {
        CustomDebug.Log(this.GetType().Name, "Entered this state");
    }
}