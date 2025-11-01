using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.ComeBackAarthi
{
    public class ComebackAarthiDebug : MonoBehaviour
    {
        ISignalManager signalManager;
        public void TryShowComebackAarthi()
        {
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            signalManager?.SendSignal(new ShowComebackAarthi());
        }

        public void TryResetComebackAarthi()
        {
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            signalManager?.SendSignal(new ResetComebackAarthi());
        }
    }
}

public class ShowComebackAarthi
{

}

public class ResetComebackAarthi
{

}
