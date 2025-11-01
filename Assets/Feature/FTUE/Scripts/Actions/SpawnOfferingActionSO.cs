using Cysharp.Threading.Tasks;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using Nukebox.Games.Utils;
using System;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;


namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "SpawnOfferingAction", menuName = "FTUE/Actions/SpawnOffering")]
    public class SpawnOfferingActionSO : FTUEActionDataSO
    {
        #region Variables
        [SerializeField] private string _signalId;
        private ISignalManager signalManager;
        #endregion

        #region Methods
        public override async UniTask Execute(FTUEContext context)
        {
            if (string.IsNullOrEmpty(_signalId))
            {
                Debug.LogWarning("FTUE: SignalActionSO has no signal ID assigned.");
                return;
            }
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            signalManager.SendSignal<OnSpawnOfferingAction>();
            // Fire signal
            Debug.Log($"FTUE: Triggering signal '{_signalId}'");
            FTUEManager.SignalBus?.Invoke(_signalId);

            // Optional delay
            if (WaitForCompletion)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(Delay), cancellationToken: context.Manager.GetCancellationToken());
            }
        }

        public override UniTask Cleanup(FTUEContext context)
        {
            // No cleanup necessary for signal trigger
            return UniTask.CompletedTask;
        }
        #endregion
    }

    public class OnSpawnOfferingAction
    { }
}
