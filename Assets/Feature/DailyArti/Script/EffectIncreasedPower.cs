using UnityEngine;

namespace Nukebox.Games.FeatureDailyArtiScript
{
    public class EffectIncreasedPower : MonoBehaviour
    {
        [SerializeField] public GameObject LingaEffect;
        [SerializeField] public Animator EmberFx1;

        public void FXGlowOn()
        {
            LingaEffect.SetActive(false);
        }

        public void FXEmberUP()
        {
            EmberFx1.SetTrigger("Gratify");
        }

    }
}
