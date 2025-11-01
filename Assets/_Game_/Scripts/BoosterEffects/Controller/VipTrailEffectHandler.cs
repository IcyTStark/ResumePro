using Nukebox.Games.BoosterEffects.Abstract;
using UnityEngine;
using DG.Tweening;
using Utils.ServiceLocator;
using System;

namespace Nukebox.Games.BoosterEffects.Controller
{
    public class VipTrailEffectHandler : BoosterTrailEffect
    {
        #region Methods
        public override void OnComplete()
        {
            base.OnComplete();
            boosterIcon.SetActive(false);
            boosterHUDManager.SetVipContent();
        }

        public override Vector3? GetHudPosition()
        {
            boosterHUDManager ??= ServiceLocator.GetService<BoosterHUDManager>();
            return boosterHUDManager?.GetVipHudPos();
        }
        #endregion
    }
}