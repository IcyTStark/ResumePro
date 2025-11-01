using Nukebox.Games.BoosterEffects.Abstract;
using UnityEngine;

namespace Nukebox.Games.BoosterEffects.Controller
{
    public class BoosterAnimationEventHandler : MonoBehaviour
    {
        #region Variables
        [SerializeField] private BoosterTrailEffect boosterEffect;

        #endregion

        #region Methods
        public void MoveToTarget()
        {
            if (boosterEffect != null)
                boosterEffect.StartMoveToTarget();
        }
        #endregion
    }
}
