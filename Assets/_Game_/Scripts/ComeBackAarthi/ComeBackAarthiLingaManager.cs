using UnityEngine;
using UnityEngine.UI;

namespace Nukebox.Games.ComeBackAarthi
{
    public class ComeBackAarthiLingaManager :  MonoBehaviour
    {
        [SerializeField] private Animator lingamAnim;
        [SerializeField] private string animeKeyFadeIn;
        [SerializeField] private string animeKeyFadeOut;
        [SerializeField] private string animeKeyIdle;
        [SerializeField] private Image lingamImg;

        //public void SetDivinityBasedLinga() // for futire usecase
        //{

        //}

        public void Start()
        {
            ForceEnableDivinityLinga();
        }

        public void EnableDivinityLinga()
        {
            lingamAnim.SetTrigger(animeKeyFadeIn);
        }

        public void DisableDivinityLinga()
        {
            lingamAnim.SetTrigger(animeKeyFadeOut);
        }

        public void ForceEnableDivinityLinga()
        {
            lingamAnim.SetTrigger(animeKeyIdle);
        }
    }
}
