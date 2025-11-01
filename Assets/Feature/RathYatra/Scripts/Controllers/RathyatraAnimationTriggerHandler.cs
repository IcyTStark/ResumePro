using Nukebox.Input;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

public class RathyatraAnimationTriggerHandler : MonoBehaviour
{
    private ISignalManager signalManager;

    public void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    public void OnRathMove()
    {
        signalManager.SendSignal(new OnRathMoveStatus(true));
    }

    public void OnRathStop()
    {
        signalManager.SendSignal(new OnRathMoveStatus(false));
    }

    public void OpenRathRewardScreen()
    {
        signalManager.SendSignal(new OpenRathYatraRewardPopUpSignal());
    }
}

public class OnRathMoveStatus
{
    public bool isMoving;
    public OnRathMoveStatus(bool isOnMove)
    {
        isMoving = isOnMove;
    }
}