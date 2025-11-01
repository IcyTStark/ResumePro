using System;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Aarathi
{
	public class AarthiThaliEffect : AartiEffectHandler
	{
        [SerializeField] private Animator thaliAnimator;
        [SerializeField] private string animParameterName;
        [SerializeField] private AratiThaliController aratiThaliController;

        public override void StartEffect()
        {
            thaliAnimator.SetBool(animParameterName,true);

        }

        public override void EndEffect()
        {
            thaliAnimator.SetBool(animParameterName, false);
        }

        public void EnableThaliInteraction()
        {
            if (aratiThaliController == null)
                return;

            aratiThaliController.SetThaliInteraction(false);
        }

        public void DisableThaliInteraction()
        {
            if (aratiThaliController == null)
                return;

            aratiThaliController.SetThaliInteraction(true);
        }
    }
}
