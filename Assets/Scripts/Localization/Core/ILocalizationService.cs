using TMPro;
using UnityEngine.UI;

namespace Nukebox.Games.Localization.Core
{
    public interface ILocalizationService
    {
        string Get(string key,TextMeshProUGUI textMeshProUGUI=null,Text unityText=null);
        void SetFont(TextMeshProUGUI textMeshProUGUI = null, Text unityText = null);
    }
}
