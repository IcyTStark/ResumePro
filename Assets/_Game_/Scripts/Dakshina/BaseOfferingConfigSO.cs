using System.Collections.Generic;
using UnityEngine;

namespace Nukebox.Games.Dakshina
{
    public abstract class BaseOfferingConfigSO<T> : ScriptableObject where T : BaseOfferingData
    {
        [Header("Unlock Settings")]
        [SerializeField] protected int unlockDivinityLevel = 1;

        [Header("Feature Toggle")]
        [SerializeField] protected bool killSwitch = false;

        [Header("Offering Configuration")]
        [SerializeField] protected List<T> offeringConfigs;

        [Header("Animation Settings")]
        [SerializeField] protected float animationDuration = 3.0f;
        [SerializeField] protected bool showParticleEffects = true;

        public int UnlockDivinityLevel => unlockDivinityLevel;
        public bool KillSwitch => killSwitch;
        public List<T> OfferingConfigs => offeringConfigs;
        public float AnimationDuration => animationDuration;
        public bool ShowParticleEffects => showParticleEffects;
    }

    // Base UI Element
    [System.Serializable]
    public class BaseOfferingUIElement
    {
        [Header("Identification")]
        public string offeringId;

        [Header("Button References")]
        public UnityEngine.UI.Button offeringButton;

        [Header("Visual Elements")]
        public GameObject overlay;
        public GameObject shineEffect;

        [Header("Optional Components")]
        public UnityEngine.UI.Image iconImage;
    }

    // Base Offering State
    public enum BaseOfferingState
    {
        Locked,
        UnlockedAdOnly,
        UnlockedIAPOnly,
        Processing
    }

    // Base Interfaces
    public interface IBaseOfferingService<T> where T : BaseOfferingData
    {
        bool IsOfferingUnlocked(string offeringId, int currentDivinityLevel);
        T GetOfferingData(string offeringId);
        void ConsumeOffering(string offeringId);
    }

    public interface IBaseVFXService
    {
        void PlayOfferingVFX(string offeringId);
        void PlayAnimationVFX();
        void StopAllVFX();
    }

    public interface IBaseUIService<T> where T : BaseOfferingUIElement
    {
        void UpdateOfferingDisplay(T element, BaseOfferingState state);
        void ShowMessage(string message);
        void PlaySuccessEffect();
        void PlayErrorEffect();
    }
}
