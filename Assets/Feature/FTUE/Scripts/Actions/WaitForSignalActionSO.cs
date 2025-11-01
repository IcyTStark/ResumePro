using Cysharp.Threading.Tasks;
using System;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using UnityEngine;
using Nukebox.Games.Utils;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "WaitForSignalAction", menuName = "FTUE/Actions/Wait For Signal")]
    public class WaitForSignalActionSO : FTUEActionDataSO
    {
        #region Variables
        [SerializeField] private string _signalId;
        #endregion

        #region Methods
        public override async UniTask Execute(FTUEContext context)
        {
            if (string.IsNullOrEmpty(_signalId))
            {
                Debug.LogWarning("FTUE: WaitForSignalActionSO has no signal ID assigned.");
                return;
            }

            var token = context.Manager.GetCancellationToken();

            // Wait for the signal to be received
            var tcs = new UniTaskCompletionSource();

            void OnSignalReceived(string receivedId)
            {
                if (receivedId == _signalId)
                {
                    FTUEManager.SignalBus -= OnSignalReceived;
                    tcs.TrySetResult();
                }
            }

            Debug.Log($"FTUE: Waiting for signal '{_signalId}'");
            FTUEManager.SignalBus += OnSignalReceived;

            try
            {
                await tcs.Task.AttachExternalCancellation(token);
            }
            catch (OperationCanceledException)
            {
                FTUEManager.SignalBus -= OnSignalReceived;
                Debug.LogWarning("FTUE: WaitForSignalActionSO was cancelled.");
            }
        }

        public override UniTask Cleanup(FTUEContext context)
        {
            // Nothing to clean up after waiting
            return UniTask.CompletedTask;
        }
        #endregion
    }
}
