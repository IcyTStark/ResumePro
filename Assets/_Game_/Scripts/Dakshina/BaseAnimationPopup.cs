using System;
using UnityEngine;

namespace Nukebox.Games.Dakshina
{
    public abstract class BaseAnimationPopup :  MonoBehaviour
    {
        [Header("Animation Components")]
        [SerializeField] protected GameObject particleContainer;
        [SerializeField] protected float animationDuration = 3.0f;
        [SerializeField] protected AnimationCurve animationCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        protected IBaseVFXService vfxService;
        protected Action onAnimationComplete;
        protected bool isAnimating = false;

        public virtual void Initialize(IBaseVFXService vfxService)
        {
            this.vfxService = vfxService;
            gameObject.SetActive(false);
        }

        public virtual void ShowAnimation(string offeringId, Action onComplete = null)
        {
            if (isAnimating) return;

            onAnimationComplete = onComplete;
            gameObject.SetActive(true);
            StartAnimation();
        }

        protected virtual void StartAnimation()
        {
            isAnimating = true;

            // Always enable particle effects
            if (particleContainer != null)
            {
                particleContainer.SetActive(true);
                var particleSystem = particleContainer.GetComponentInChildren<ParticleSystem>();
                particleSystem?.Play();
            }

            StartCoroutine(AnimateElements());
        }

        protected abstract System.Collections.IEnumerator AnimateElements();

        protected virtual void CompleteAnimation()
        {
            isAnimating = false;

            // Stop particle effects
            if (particleContainer != null)
            {
                var particleSystem = particleContainer.GetComponentInChildren<ParticleSystem>();
                particleSystem?.Stop();
                particleContainer.SetActive(false);
            }

            onAnimationComplete?.Invoke();
            onAnimationComplete = null;
            gameObject.SetActive(false);
        }

        protected virtual void OnDestroy()
        {
            StopAllCoroutines();
            onAnimationComplete = null;
        }
    }
}
