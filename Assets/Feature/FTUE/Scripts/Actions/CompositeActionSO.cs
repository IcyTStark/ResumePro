using Cysharp.Threading.Tasks;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using Nukebox.Games.Utils;
using UnityEngine;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "CompositeAction", menuName = "FTUE/Actions/Composite")]
    public class CompositeActionSO : FTUEActionDataSO
    {
        #region Variables
        [SerializeField] private FTUEActionDataSO[] _actions;
        [SerializeField] private bool _executeInParallel = false;
        #endregion

        #region Methods
        public void SetActions(FTUEActionDataSO[] actions)
        {
            _actions = actions;
        }

        public override async UniTask Execute(FTUEContext context)
        {
            if (_executeInParallel)
            {
                // Execute all actions in parallel
                var tasks = new UniTask[_actions.Length];
                for (int i = 0; i < _actions.Length; i++)
                {
                    tasks[i] = _actions[i].Execute(context);
                }

                await UniTask.WhenAll(tasks);
            }
            else
            {
                // Execute actions in sequence
                foreach (var action in _actions)
                {
                    await action.Execute(context);

                    if (context.Manager.GetCancellationToken().IsCancellationRequested)
                    {
                        break;
                    }
                }
            }
        }

        public override async UniTask Cleanup(FTUEContext context)
        {
            // Cleanup all actions in reverse order
            for (int i = _actions.Length - 1; i >= 0; i--)
            {
                await _actions[i].Cleanup(context);
            }
        }
        #endregion
    }
}
