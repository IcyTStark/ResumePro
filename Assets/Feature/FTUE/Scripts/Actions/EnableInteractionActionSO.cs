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
    [CreateAssetMenu(fileName = "EnableInteractionAction", menuName = "FTUE/Actions/EnableInteraction")]
    public class EnableInteractionActionSO : FTUEActionDataSO
    {
        #region Variables
        private ISignalManager signalManager;
        #endregion
        #region Methods
        public override async UniTask Execute(FTUEContext context)
        {
            Debug.Log("FTUE: Enabling interaction.");
            GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(false);
            await UniTask.Delay(TimeSpan.FromSeconds(Delay), cancellationToken: context.Manager.GetCancellationToken());
        }
        public override UniTask Cleanup(FTUEContext context)
        {
            return UniTask.CompletedTask;
        }
        #endregion
    }

    public class EnableInteractionSignal { }
    
}


