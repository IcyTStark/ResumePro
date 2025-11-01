using System.Collections.Generic;
using Nukebox.Games.BoosterEffects.Abstract;
using Nukebox.Games.BoosterEffects.Signals;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.BoosterEffects.Controller
{
    public class BoosterEffectHandler : MonoBehaviour
    {
        #region Variables

        [SerializeField] private BoosterTrailEffect aaratiBoosterEffect;
        [SerializeField] private BoosterTrailEffect vipBoosterEffect;
        [SerializeField] private BoosterTrailEffect bhajanBoosterEffect;

        private ISignalManager signalManager;

        private Dictionary<string, BoosterTrailEffect> boosterEffectMap;

        #endregion

        #region MonoBehaviour Methods

        private void Awake()
        {
            signalManager = ServiceLocator.GetService<ISignalManager>();

            boosterEffectMap = new Dictionary<string, BoosterTrailEffect>
            {
                { "Aarti", aaratiBoosterEffect },
                { "VIP Darshan", vipBoosterEffect },
                { "Bhajan", bhajanBoosterEffect }
            };
        }

        private void OnEnable() => Subscribe();
        private void OnDisable() => Unsubscribe();

        #endregion

        #region Signal Subscriptions

        private void Subscribe()
        {
            signalManager.AddListener<OnBoosterActivatedSignal>(PlayAnimationAndActivateBooster);
        }

        private void Unsubscribe()
        {
            signalManager.RemoveListener<OnBoosterActivatedSignal>(PlayAnimationAndActivateBooster);
        }

        #endregion

        #region Booster Logic

        private void PlayAnimationAndActivateBooster(OnBoosterActivatedSignal signal)
        {
            if (signal?.booster == null)
                return;

            if (boosterEffectMap.TryGetValue(signal.booster.Name, out var effect) && effect != null)
            {
                effect.StartBoosterPopup();
            }
        }

        #endregion
    }
}
