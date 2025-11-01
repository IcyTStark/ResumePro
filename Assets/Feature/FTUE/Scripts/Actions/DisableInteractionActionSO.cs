using Cysharp.Threading.Tasks;
using System;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;
using Nukebox.Games.Utils;
using Nukebox.Input;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "DisableInteractionAction", menuName = "FTUE/Actions/DisableInteraction")]
    public class DisableInteractionActionSO : FTUEActionDataSO
    {
        #region Variables
        private ISignalManager signalManager;
        #endregion
        #region Methods
        public override async UniTask Execute(FTUEContext context)
        {
            Debug.Log("FTUE: Disabling interaction.");
            GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(true);
            await UniTask.Delay(TimeSpan.FromSeconds(Delay), cancellationToken: context.Manager.GetCancellationToken());
        }
        public override UniTask Cleanup(FTUEContext context)
        {
            return UniTask.CompletedTask;
        }
        #endregion
    }

    public class DisableInteractionSignal { }
}


