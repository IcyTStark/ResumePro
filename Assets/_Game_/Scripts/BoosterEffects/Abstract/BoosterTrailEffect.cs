using System;
using DG.Tweening;
using Nukebox.Games.BoosterEffects.Interface;
using Nukebox.Games.BoosterEffects.Signals;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.BoosterEffects.Abstract
{
    public abstract class BoosterTrailEffect : MonoBehaviour, IBoosterTrailEffect
    {
        #region Inspector Variables

        private ISignalManager signalManager;
        [SerializeField] protected BoosterHUDManager boosterHUDManager;
        [SerializeField] protected GameObject bgImage;
        [SerializeField] protected GameObject boosterIcon;
        [SerializeField] protected GameObject popupEffect;
        [SerializeField] private string sfxClipName;

        [Header("Config")]
        [Tooltip("Duration for booster icon to move to the HUD position.")]
        [SerializeField] private float moveDuration = 1f;

        #endregion

        #region Abstract Members

        public abstract Vector3? GetHudPosition();

        #endregion

        #region Unity Methods

        protected virtual void Awake()
        {
            boosterHUDManager = ServiceLocator.GetService<BoosterHUDManager>();
            signalManager = ServiceLocator.GetService<ISignalManager>();
        }

        #endregion

        #region Public Methods

        public virtual void StartBoosterPopup()
        {
            PlaySfx();

            if (boosterIcon != null) boosterIcon.SetActive(false);
            if (popupEffect != null) popupEffect.SetActive(true);
            if (bgImage != null) bgImage.SetActive(true);
        }

        public virtual void StartMoveToTarget()
        {
            if (boosterIcon == null || popupEffect == null) return;

            if (bgImage != null) bgImage.SetActive(false);
            popupEffect.SetActive(false);

            boosterIcon.SetActive(true);
            boosterIcon.transform.position = popupEffect.transform.position;
            var hudPos = GetHudPosition();
            if (hudPos.HasValue)
            {
                boosterIcon.transform
                    .DOMove(hudPos.Value, moveDuration)
                    .OnComplete(OnComplete)
                    .SetUpdate(UpdateType.Normal, true);
            }
            else
            {
                OnComplete();
            }

        }

        public virtual void OnComplete()
        {
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            try
            {
                signalManager.SendSignal<OnBoosterEffectActivatedSignal>();
            }
            catch (Exception ex)
            {
                Debug.LogError(ex.StackTrace);
            }

        }
        public virtual void PlaySfx()
        {
            ServiceLocator.GetService<FeedbackManager>()?.PlayAudioClip(sfxClipName);
        }

        #endregion
    }
}
