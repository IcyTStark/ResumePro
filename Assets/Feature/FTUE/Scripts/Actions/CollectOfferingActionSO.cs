using Cysharp.Threading.Tasks;
using NaughtyAttributes;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using Nukebox.Games.Utils;
using System;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "CollectOfferingAction", menuName = "FTUE/Actions/CollectOfferingAction")]
    public class CollectOfferingActionSO : HandTapActionSO
    {
        private ISignalManager signalManager;

        public override async UniTask Execute(FTUEContext context)
        {
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            signalManager.SendSignal<OnCollectOfferingAction>();
            await base.Execute(context);
        }
    }

    public class OnCollectOfferingAction
    { }
}
