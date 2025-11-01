using Cysharp.Threading.Tasks;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using UnityEngine;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "ToggleInteractionAction", menuName = "FTUE/Actions/Toggle Interaction")]
    public class ToggleInteractionActionSO : FTUEActionDataSO
    {
        #region Variables
        [SerializeField] private bool _enableInteraction = true;
        #endregion

        #region Methods
        public override UniTask Execute(FTUEContext context)
        {
            // Assumes the blocker is the first child of the FTUEManager's GameObject
            if (context?.Manager?.gameObject?.transform?.childCount > 0)
            {
                GameObject blocker = context.Manager.gameObject.transform.GetChild(0).gameObject;
                blocker.SetActive(!_enableInteraction); // Enable interaction = disable blocker
                Debug.Log($"FTUE: Interaction toggled. Blocker Active: {!_enableInteraction}");
            }
            else
            {
                Debug.LogWarning("FTUE: ToggleInteractionActionSO failed to find blocker object.");
            }

            return UniTask.CompletedTask;
        }

        public override UniTask Cleanup(FTUEContext context)
        {
            return UniTask.CompletedTask;
        }
        #endregion
    }
}
