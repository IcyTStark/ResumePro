using System;
using Nukebox.Games.BoosterEffects.Signals;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.BoosterEffects.Controller
{
    public class TempleBoosterVFXHandler : MonoBehaviour
    {
        #region Variables
        private ISignalManager signalManager;
        private TempleBoosterManager templeBoosterManager;
        [SerializeField] private GameObject boosterVfxObj;
        [SerializeField] private GameObject vipBoosterVfxObj;
        [SerializeField] private GameObject bhajanBoosterVfxObj;
        #endregion

        #region Methods
        private void Awake()
        {
            signalManager = ServiceLocator.GetService<ISignalManager>();
            if (signalManager == null)
                Debug.LogWarning("SignalManager not found via ServiceLocator.");

            templeBoosterManager = ServiceLocator.GetService<TempleBoosterManager>();
            if (templeBoosterManager == null)
                Debug.LogWarning("TempleBoosterManager not found via ServiceLocator.");

            ServiceLocator.RegisterService(this);
        }

        private void OnEnable()
        {
            CheckForBoosterVFX();
            if (signalManager != null)
            {
                signalManager.AddListener<OnBoosterEffectActivatedSignal>(OnBoosterActivated);
                signalManager.AddListener<OnBoosterResumedSignal>(OnBoosterResumed);
                signalManager.AddListener<OnBoosterDeactivatedSignal>(OnBoosterDeactivated);
            }
        }

        private void OnDisable()
        {
            if (signalManager != null)
            {
                signalManager.RemoveListener<OnBoosterEffectActivatedSignal>(OnBoosterActivated);
                signalManager.RemoveListener<OnBoosterResumedSignal>(OnBoosterResumed);
                signalManager.RemoveListener<OnBoosterDeactivatedSignal>(OnBoosterDeactivated);
            }
        }

        private void OnBoosterResumed(OnBoosterResumedSignal signal)
        {
            CheckForBoosterVFX();
        }

        private void OnBoosterActivated(OnBoosterEffectActivatedSignal signal)
        {
            CheckForBoosterVFX();
        }

        private void OnBoosterDeactivated(OnBoosterDeactivatedSignal signal)
        {
            CheckForBoosterVFX();
        }

        private void CheckForBoosterVFX()
        {
            CheckAndSetBoosterVfx();
            CheckAndSetVipBoosterVfx();
            CheckAndSetBhajanBoosterVfx();
        }

        private void CheckAndSetBoosterVfx()
        {
            templeBoosterManager ??= ServiceLocator.GetService<TempleBoosterManager>();
            if (templeBoosterManager != null && boosterVfxObj != null)
            {
                bool isActive = templeBoosterManager.IsAartiActive() || templeBoosterManager.IsBhajanActive();
                if (boosterVfxObj.activeSelf != isActive)
                    boosterVfxObj.SetActive(isActive);
            }
        }

        private void CheckAndSetVipBoosterVfx()
        {
            templeBoosterManager ??= ServiceLocator.GetService<TempleBoosterManager>();
            if (templeBoosterManager != null && vipBoosterVfxObj != null)
            {
                bool isActive = templeBoosterManager.IsVipDarshanActive();
                if (vipBoosterVfxObj.activeSelf != isActive)
                    vipBoosterVfxObj.SetActive(isActive);
            }
        }

        private void CheckAndSetBhajanBoosterVfx()
        {
            templeBoosterManager ??= ServiceLocator.GetService<TempleBoosterManager>();
            if (templeBoosterManager != null && bhajanBoosterVfxObj != null)
            {
                bool isActive = templeBoosterManager.IsBhajanActive();
                if (bhajanBoosterVfxObj.activeSelf != isActive)
                    bhajanBoosterVfxObj.SetActive(isActive);
            }
        }
        #endregion
    }
}
