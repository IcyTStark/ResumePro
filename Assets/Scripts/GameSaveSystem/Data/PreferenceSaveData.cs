using System;
using Newtonsoft.Json;
using Nukebox.Games.Localization.Core;
using UnityEngine;

[Serializable]
public class PreferenceSaveData
{
    [Header("Language Settings")]
    [JsonProperty]
    public Language savedLanguage = Language.None;

    [Header("User Experience")]
    [JsonProperty]
    public bool isFirstTimeUser = true;

    public PreferenceSaveData()
    {
        savedLanguage = Language.None;
        isFirstTimeUser = true;
    }
}
