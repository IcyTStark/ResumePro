using Nukebox.Games.Localization.Core;
using Nukebox.Games.Localization.Data;
using System.Collections.Generic;
using UnityEngine;

namespace Nukebox.Games.Localization.Implementation
{
    public class ResourceLocalizationLoader : ILocalizationLoader
    {
        #region Variables
        #endregion

        #region Contructor
        public ResourceLocalizationLoader()
        {

        }
        #endregion

        #region Methods
        public Dictionary<string, string> Load(Language language)
        {
            string fileName = $"ConfigJson/Localization/lang_{GetLanguageCode(language)}";
            TextAsset jsonFile = Resources.Load<TextAsset>(fileName);

            if (jsonFile == null)
            {
                Debug.LogError($"Localization file not found: {fileName}");
                return new Dictionary<string, string>();
            }

            // Wrap as JSON object for Unity JSONUtility
            string wrappedJson = "{\"entries\":" + jsonFile.text + "}";
            LocalizationData data = JsonUtility.FromJson<LocalizationData>(wrappedJson);

            return data.ToDictionary();
        }

        private string GetLanguageCode(Language lang) => lang switch
        {
            Language.English => "en",
            Language.Hindi => "hi",
            _ => "en"
        };
        #endregion
    }
}
