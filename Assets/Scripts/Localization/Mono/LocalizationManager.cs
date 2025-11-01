using Nukebox.Games.Localization.Core;
using Nukebox.Games.Localization.Implementation;
using UnityEngine;
using Utils.Signals;
using Utils.ServiceLocator;
using Nukebox.Games.GameSaveSystem.Data;

namespace Nukebox.Games.Localization.Mono
{
    public class LocalizationManager : MonoBehaviour
    {
        #region Variables
        public static LocalizationManager Instance { get; private set; }

        public ILocalizationService Service { get; private set; }
        public ILanguageProvider LanguageProvider => (ILanguageProvider)Service;

        private ISignalManager signalManager;
        #endregion

        #region Methods
        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            var loader = new ResourceLocalizationLoader();
            Service = new LocalizationService(loader);

            signalManager = ServiceLocator.GetService<ISignalManager>();
        }

        private void OnEnable()
        {
            signalManager.AddListener<OnDataLoadedSignal>(SetSavedLanguage);
        }

        private void OnDisable()
        {
            signalManager.RemoveListener<OnDataLoadedSignal>(SetSavedLanguage);
        }


        private void SetSavedLanguage(OnDataLoadedSignal signal)
        {
            var savedLanguage = SaveSystemHelper.Preferences.Data.savedLanguage;

            if (savedLanguage == Language.None)
                return;

            LanguageProvider.SetLanguage(savedLanguage);
        }
        

        #endregion
    }
}
