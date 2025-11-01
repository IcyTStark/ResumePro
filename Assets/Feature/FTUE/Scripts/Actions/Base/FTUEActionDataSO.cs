using Cysharp.Threading.Tasks;
using Nukebox.Games.Core;
using UnityEngine;

namespace Nukebox.Games.Actions.Base
{
    public abstract class FTUEActionDataSO : ScriptableObject
    {
        #region Variables
        [SerializeField] private string analyticEventName;
        [SerializeField] private float _delay = 0f;
        [SerializeField] private bool _waitForCompletion = true;

        public float Delay => _delay;
        public bool WaitForCompletion => _waitForCompletion;
        public string AnalyticEventName => analyticEventName;
        #endregion

        #region Methods
        // Each action must implement its execute logic
        public abstract UniTask Execute(FTUEContext context);

        // Optional method for cleanup
        public virtual UniTask Cleanup(FTUEContext context)
        {
            return UniTask.CompletedTask;
        }
        #endregion
    }
}
