using UnityEngine;
using TMPro;
using UnityEngine.UI;

namespace Nukebox.Games.Localization.Mono
{
    [DisallowMultipleComponent]
    public class LocalizedText : MonoBehaviour
    {
        #region Variables
        [SerializeField] private string localizationKey;
        [SerializeField] private string fallbackText = "Missing text";

        private TextMeshProUGUI _tmpText;
        private Text _uiText;
        #endregion

        #region Methods
        private void Awake()
        {
            _tmpText = GetComponent<TextMeshProUGUI>();
            _uiText = GetComponent<Text>();

            if (_tmpText == null && _uiText == null)
            {
                Debug.LogError($"LocalizedText on {gameObject.name} requires either a Text or TextMeshProUGUI component.");
            }

            LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += UpdateText;
            UpdateText();
        }

        private void OnDestroy()
        {
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= UpdateText;
            }
        }

        private void UpdateText()
        {
            var localizedValue = LocalizationManager.Instance.Service.Get(localizationKey, _tmpText, _uiText);

            if (string.IsNullOrEmpty(localizedValue))
            {
                localizedValue = fallbackText;
            }

            if (_tmpText != null) _tmpText.text = localizedValue;
            if (_uiText != null) _uiText.text = localizedValue;
        }
        #endregion
    }
}
