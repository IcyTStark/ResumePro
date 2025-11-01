using Cysharp.Threading.Tasks;
using System;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using UnityEngine;
using Nukebox.Games.Utils;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "DisablePanZoomAction", menuName = "FTUE/Actions/DisablePanZoom")]
    public class DisablePanZoomActionSO : FTUEActionDataSO
    {
        #region Variables
        private ISignalManager signalManager;
        #endregion

        #region Methods
        public override async UniTask Execute(FTUEContext context)
        {
            Debug.Log("FTUE: Disabling pan and zoom.");

            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            signalManager.SendSignal<DisablePanZoomSignal>();

            await UniTask.Delay(TimeSpan.FromSeconds(Delay), cancellationToken: context.Manager.GetCancellationToken());
        }

        public override UniTask Cleanup(FTUEContext context)
        {
            return UniTask.CompletedTask;
        }
        #endregion
    }

    public class DisablePanZoomSignal { }
}
