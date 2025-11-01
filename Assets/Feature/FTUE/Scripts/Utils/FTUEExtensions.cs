using Cysharp.Threading.Tasks;
using Nukebox.Games.Actions;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using Nukebox.Games.Data;
using System.Threading;
using UnityEngine;

namespace Nukebox.Games.Utils
{
    public static class FTUEExtensions
    {
        #region Methods
        public static CancellationToken GetCancellationToken(this FTUEManager manager)
        {
            var field = manager.GetType().GetField("_cancellationTokenSource",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

            if (field != null)
            {
                var cts = field.GetValue(manager) as CancellationTokenSource;
                return cts?.Token ?? CancellationToken.None;
            }

            return CancellationToken.None;
        }

        public static UniTask StartSequenceAsync(this FTUEManager manager, string sequenceId)
        {
            var sequence = Resources.Load<FTUESequenceDataSO>($"FTUE/Sequences/{sequenceId}");
            if (sequence == null)
            {
                Debug.LogError($"FTUE: Sequence '{sequenceId}' not found in Resources/FTUE/Sequences folder");
                return UniTask.CompletedTask;
            }

            return manager.StartSequence(sequence);
        }

        public static bool IsCompleted(this FTUESequenceDataSO sequence, FTUEManager manager)
        {
            return manager.IsSequenceCompleted(sequence.SequenceId);
        }

        public static void ResetProgress(this FTUESequenceDataSO sequence, FTUEManager manager)
        {
            manager.ResetProgress(sequence.SequenceId);
        }

        public static CompositeActionSO CreateComposite(this FTUEManager manager, params FTUEActionDataSO[] actions)
        {
            var composite = ScriptableObject.CreateInstance<CompositeActionSO>();
            composite.SetActions(actions);
            return composite;
        }
        #endregion
    }
}
