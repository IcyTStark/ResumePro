using System;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Aarathi
{
    public abstract class AartiEffectHandler : MonoBehaviour, IAartiEffectHandler
    {
        private ISignalManager signalManager;

        public void OnEnable()
        {
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            Subscribe();
            CheckAndStartAarthiEffect();
        }

        private void CheckAndStartAarthiEffect()
        {
            var templeBoosterManager = ServiceLocator.GetService<TempleBoosterManager>();

            if (templeBoosterManager)
            {
                var isAartiActive = templeBoosterManager.IsAartiActive();

                if (isAartiActive)
                {
                    StartEffect();
                }
                else
                {
                    EndEffect();
                }
            }
        }

        public void OnDisable()
        {
            UnSubscribe();
        }

        private void Subscribe()
        {
            signalManager.AddListener<OnBoosterActivatedSignal>(OnBoosterActivated);
            signalManager.AddListener<OnBoosterDeactivatedSignal>(OnBoosterDeactivated);
            signalManager.AddListener<OnBoosterResumedSignal>(OnBoosterResumed);
        }

        private void UnSubscribe()
        {
            signalManager.RemoveListener<OnBoosterActivatedSignal>(OnBoosterActivated);
            signalManager.RemoveListener<OnBoosterDeactivatedSignal>(OnBoosterDeactivated);
            signalManager.RemoveListener<OnBoosterResumedSignal>(OnBoosterResumed);
        }

        public void OnBoosterActivated(OnBoosterActivatedSignal signal)
        {
            if (signal.booster is AartiBooster)
            {
                StartEffect();
            }
        }

        public void OnBoosterDeactivated(OnBoosterDeactivatedSignal signal)
        {
            if (signal.booster is AartiBooster)
            {
                EndEffect();
            }
        }

        public void OnBoosterResumed(OnBoosterResumedSignal signal)
        {
            if (signal.booster is AartiBooster)
            {
                StartEffect();
            }
        }

        public virtual void StartEffect()
        {

        }

        public virtual void EndEffect()
        {

        }
    }
}
