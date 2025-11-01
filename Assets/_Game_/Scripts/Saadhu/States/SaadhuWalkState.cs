public class SaadhuWalkState : IState
{
    private SaadhuStateManager saadhu;

    public SaadhuWalkState(SaadhuStateManager saadhu) => this.saadhu = saadhu;

    public void Enter()
    {
        Execute();
    }

    public void Execute()
    {
        saadhu.Saadhu.ToggleIsWalkingAnimation(true);

        if (saadhu.FacilityVisitQueue.TryDequeue(out var facility))
        {
            saadhu.CheckIfCharacterShouldProceedToNextFacility(facility);
        }
        else
        {
            saadhu.OnSaadhuTrailCompleted();
        }
    }

    public void Exit()
    {
        saadhu.Saadhu.ToggleIsWalkingAnimation(false);
    }
}