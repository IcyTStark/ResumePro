using Nukebox.Games.Dakshina.Nukebox.Games.Facility.Core.OfferingSystem;
using UnityEngine;

namespace Nukebox.Games.Dakshina
{
    public abstract class BaseOfferingSystemInitializer<TData, TConfig, TPopup, THUDIcon, TAnimationPopup> : MonoBehaviour
      where TData : BaseOfferingData
      where TConfig : BaseOfferingConfigSO<TData>
      where TPopup : BaseOfferingPopup<TData, TConfig>
      where THUDIcon : MonoBehaviour
      where TAnimationPopup : BaseAnimationPopup
    {
        [Header("UI Components")]
        [SerializeField] protected TPopup offeringPopup;
        [SerializeField] protected THUDIcon hudIcon;
        [SerializeField] protected TAnimationPopup animationPopup;

        [Header("Configuration")]
        [SerializeField] protected TConfig offeringConfigSO;

        protected virtual void Awake()
        {
            InitializeServices();
        }

        protected virtual void OnEnable()
        {
            InitializeComponents();
        }

        protected abstract void InitializeServices();
        protected abstract void InitializeComponents();

        public virtual void OnDivinityLevelChanged()
        {
            // Override in derived classes to refresh UI
        }
    }
}
