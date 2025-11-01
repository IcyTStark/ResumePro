using UnityEngine;

namespace Nukebox.Games.BoosterEffects.Interface
{
    public interface IBoosterTrailEffect
    {
        Vector3? GetHudPosition();
        void OnComplete();
        void PlaySfx();
        void StartBoosterPopup();
        void StartMoveToTarget();
    }
}