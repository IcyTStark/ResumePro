using Nukebox.Games.Facility.GaneshaTemple.Offerings;
using UnityEngine;

namespace Nukebox.Games.Dakshina
{
    public abstract class BaseOfferingHUDIcon<T> : MonoBehaviour where T : ScriptableObject
    {
        [Header("UI References")]
        [SerializeField] protected UnityEngine.UI.Button iconButton;

        [Header("Configuration")]
        [SerializeField] protected T config;

        protected IGameDataService gameDataService;

        public virtual void Initialize(IGameDataService gameDataService)
        {
            this.gameDataService = gameDataService;
            SetupIcon();
        }

        protected virtual void SetupIcon()
        {
            iconButton?.onClick.AddListener(OnIconClicked);
            RefreshIconVisibility();
        }

        public abstract void RefreshIconVisibility();
        protected abstract void OnIconClicked();

        protected virtual void OnDestroy()
        {
            iconButton?.onClick.RemoveAllListeners();
        }
    }
}
