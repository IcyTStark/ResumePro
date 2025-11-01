using UnityEngine;

namespace Nukebox.Games.Aarathi
{
    public class AarthiGaneshInterationHandler : AartiEffectHandler
    {
        [SerializeField] private GameObject activeBtnObject;
        [SerializeField] private GameObject disableBtnObject;
        [SerializeField] private GameObject tooltip;

        public override void StartEffect()
        {
            activeBtnObject.SetActive(false);
            disableBtnObject.SetActive(true);
            tooltip.SetActive(true);
        }

        public override void EndEffect()
        {
            activeBtnObject.SetActive(true);
            disableBtnObject.SetActive(false);
            tooltip.SetActive(false);
        }
    }
}