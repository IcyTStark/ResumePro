using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Localization.Core;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Localization.Implementation
{
    public class LocalizationService : ILocalizationService, ILanguageProvider
    {
        #region Variables

        private readonly ILocalizationLoader _loader;
        private Dictionary<string, string> _localizedValues;

        public Language CurrentLanguage { get; private set; }

        private TMP_FontAsset krutiDevFont;
        private TMP_FontAsset defaultFont;
        private readonly ISignalManager signalManager;
        #endregion

        #region Contructor
        public LocalizationService(ILocalizationLoader loader)
        {
            _loader = loader;

            signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager.AddListener<OnDataLoadedSignal>(ChangeLanguage);
        }

        ~LocalizationService()
        {
            signalManager.RemoveListener<OnDataLoadedSignal>(ChangeLanguage);
        }

        #endregion

        #region Methods
        private void ChangeLanguage(OnDataLoadedSignal signal)
        {
            var savedLanguage = SaveSystemHelper.Preferences.Data.savedLanguage;
            if (savedLanguage == Language.None)
            {
                var systemLang = Application.systemLanguage;
                savedLanguage = systemLang == SystemLanguage.Hindi ? Language.Hindi : Language.English;
            }
            SetLanguage(savedLanguage);
        }

        public void SetLanguage(Language language)
        {
            CurrentLanguage = language;
            _localizedValues = _loader.Load(language);

            if (language != SaveSystemHelper.Preferences.Data.savedLanguage)
            {
                SaveSystemHelper.Preferences.Data.savedLanguage = language;
                SaveSystemHelper.Preferences.MarkAsDirty();
                Save();
            }

            OnLanguageChanged?.Invoke();
        }

        private async void Save()
        {
            //SaveSystemHelper.SaveAllData();
        }

        public string Get(string key,TextMeshProUGUI textMeshProUGUI =null,Text unityText=null)
        {
            string localizaedString = _localizedValues != null && _localizedValues.TryGetValue(key, out var value) ? value : $"#{key}";

            if (CurrentLanguage == Language.Hindi)
            {
                krutiDevFont ??= Resources.Load<TMP_FontAsset>("KrutiDev");

                if (textMeshProUGUI)
                {
                    defaultFont ??= textMeshProUGUI.font;
                    textMeshProUGUI.font = krutiDevFont;
                }
            }
            else
            {
                if (textMeshProUGUI)
                    textMeshProUGUI.font = defaultFont;
            }

            return localizaedString;
        }

        public void SetFont(TextMeshProUGUI textMeshProUGUI = null, Text unityText = null)
        {
            if (CurrentLanguage == Language.Hindi)
            {
                krutiDevFont ??= Resources.Load<TMP_FontAsset>("KrutiDev");

                if (textMeshProUGUI)
                {
                    defaultFont ??= textMeshProUGUI.font;
                    textMeshProUGUI.font = krutiDevFont;
                }
            }
            else
            {
                if (textMeshProUGUI)
                    textMeshProUGUI.font = defaultFont;
            }

            return;
        }

        public event Action OnLanguageChanged;
        #endregion
    }
}
