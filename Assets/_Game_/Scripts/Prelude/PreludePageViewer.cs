using System;
using Nukebox.Games.Localization.Mono;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nukebox.Games.Prelude
{
    public class PreludePageViewer :  MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI preludePageText;
        [SerializeField] private Image preludeImg;
        private PreludeData data;

        public void InitializeData(PreludeData item)
        {
            data = item;
            InitializeText(data.preludeLoca);
            InitializeImage(data.preludeSprite);
        }

        private void InitializeText(string locaKey)
        {
            if (LocalizationManager.Instance != null)
            {
                preludePageText.text = LocalizationManager.Instance.Service.Get(locaKey, preludePageText);
            }
            else
            {
                preludePageText.text = locaKey;
            }
        }

        private void InitializeImage(Sprite sprite)
        {
            preludeImg.sprite = sprite;
        }
    }
}
