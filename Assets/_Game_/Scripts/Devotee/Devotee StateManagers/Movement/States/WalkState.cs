public class WalkState : IState
{
    private DevoteeStateManager devotee;

    public WalkState(DevoteeStateManager devotee) => this.devotee = devotee;

    public void Enter()
    {
        Execute();
    }

    public void Execute()
    {
        devotee.Devotee.ToggleIsWalkingAnimation(true);

        if (devotee.FacilityVisitQueue.TryDequeue(out var facility))
        {
            devotee.CheckIfCharacterShouldProceedToNextFacility(facility);
        }
        else
        {
            devotee.OnDevoteeTrailCompleted();
        }
    }

    public void Exit()
    {
        devotee.Devotee.ToggleIsWalkingAnimation(false);
    }
}