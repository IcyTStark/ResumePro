using Cysharp.Threading.Tasks;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using Nukebox.Games.Utils;
using System;
using UnityEngine;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "SignalAction", menuName = "FTUE/Actions/Signal")]
    public class SignalActionSO : FTUEActionDataSO
    {
        #region Variables
        [SerializeField] private string _signalId;
        #endregion

        #region Methods
        public override async UniTask Execute(FTUEContext context)
        {
            if (string.IsNullOrEmpty(_signalId))
            {
                Debug.LogWarning("FTUE: SignalActionSO has no signal ID assigned.");
                return;
            }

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
}
