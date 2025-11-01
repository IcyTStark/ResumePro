using System;
using Utils.ServiceLocator;
using Utils.Signals;

[Serializable]
public class ActivityStateMachine
{
    public IState CurrentState { get; private set; }

    public ShoeLockerState visitingShoeLocker;
    public FlowerShopState visitingFlowerShop;
    public CleanseState visitingCleanse;
    public PrasadShopState visitingPrasadCounter;
    public BhojanSevaState visitingBhojanSeva;

    private ISignalManager signalManager;

    //Constructor
    public ActivityStateMachine(DevoteeStateManager devotee)
    {
        this.visitingShoeLocker = new ShoeLockerState(devotee);
        this.visitingFlowerShop = new FlowerShopState(devotee);
        this.visitingCleanse = new CleanseState(devotee);
        this.visitingPrasadCounter = new PrasadShopState(devotee);
        this.visitingBhojanSeva = new BhojanSevaState(devotee);

        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    //Destructor
    ~ActivityStateMachine()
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
        OnDevoteeActivityStateChangedSignal signal = new OnDevoteeActivityStateChangedSignal
        {
            CurrentState = state
        };

        signalManager.SendSignal(signal);
    }
}

