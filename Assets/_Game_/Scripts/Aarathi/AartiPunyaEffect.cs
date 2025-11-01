using UnityEngine;

namespace Nukebox.Games.Aarathi
{
    public class AartiPunyaEffect : AartiEffectHandler
    {
        [SerializeField] private GameObject punyaEffect;

        public void Start()
        {
            punyaEffect.SetActive(false);            
        }

        public override void StartEffect()
        {
            punyaEffect.SetActive(true);
        }

        public override void EndEffect()
        {
            punyaEffect.SetActive(false);
        }
    }
}
