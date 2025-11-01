using System;
using System.Security.Cryptography;
using System.Text;
using Nukebox.Games.Feature.Astrology.Firebase;
using Nukebox.Games.Feature.Astrology.View;
using Nukebox.Games.Feature.WallPaper.WebView;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Playfab.Controller;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Feature.Astrology.Controller
{
    public class AstrologyIconHandler : Singleton<AstrologyIconHandler>
    {
        private string encryptionKey = "STGNukeboxt7Fp45";

        [SerializeField] private AstrologyFirebaseConfig firebaseConfig;

        private ISignalManager signalManager;

        private const string BIRTH_DAY_KEY = "AstrologyBirthDay";
        private const string BIRTH_MONTH_KEY = "AstrologyBirthMonth";
        private const string BIRTH_YEAR_KEY = "AstrologyBirthYear";

        private const string HINDI_URL_KEY = "&lang=hi";

        private void OnEnable()
        {

        }

        public void OpenAstrologyView()
        {
            if (!ValidateComponents())
                return;

            if (SaveSystemHelper.GameData.Data == null)
            {
                Debug.LogError("Cannot open astrology view - game data not available");
                return;
            }

            int currentDivinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
            if (!firebaseConfig.IsEnabled(currentDivinityLevel))
            {
                Debug.LogWarning("Attempting to open astrology view but feature is disabled");
                return;
            }

            string baseURL = firebaseConfig.GetAstrologyUrl();

            int savedDay = PlayerPrefs.GetInt(BIRTH_DAY_KEY, 15);
            int savedMonth = PlayerPrefs.GetInt(BIRTH_MONTH_KEY, 8);
            int savedYear = PlayerPrefs.GetInt(BIRTH_YEAR_KEY, 1947);

            var currentLanguage = SaveSystemHelper.Preferences.Data.savedLanguage;

            string selectedLanguage = currentLanguage == Localization.Core.Language.English ? "en" : "hi";

            string playFabId = GetPlayFabId();

            string encDay = Encrypt(savedDay.ToString());
            string encMonth = Encrypt(savedMonth.ToString());
            string encYear = Encrypt(savedYear.ToString());
            string encId = Encrypt(playFabId);
            string encLang = Encrypt(selectedLanguage);

            // Fill placeholders first
            string astrologyUrl = string.Format(baseURL, encId, encLang, encDay, encMonth, encYear);

            if (string.IsNullOrEmpty(baseURL))
            {
                Debug.LogError("Cannot open astrology view - invalid URL");
                return;
            }

            Debug.Log($"[Astrologer Redirect] Opening astrology URL: {astrologyUrl}");
            WebViewOverlayController.Instance.ShowWebView(astrologyUrl);
        }

        public string GetPlayFabId()
        {
            var authManager = PlayFabAuthManager.Instance;
            if (authManager == null)
            {
                return Guid.NewGuid().ToString();
            }

            string playFabId = authManager.CurrentPlayFabId;
            if (string.IsNullOrEmpty(playFabId))
            {
                return Guid.NewGuid().ToString();
            }

            return playFabId;
        }

        private bool ValidateComponents()
        {
            if (firebaseConfig == null)
            {
                Debug.LogError("Astrology Firebase Config is not assigned", this);
                return false;
            }

            return true;
        }

        public string Encrypt(string plainText)
        {
        
            if (string.IsNullOrEmpty(plainText))
                return string.Empty;

            using (Aes aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(encryptionKey.PadRight(32).Substring(0, 32));
                aes.IV = new byte[16]; // must match server side

                ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

                byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
                byte[] encryptedBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

                return Uri.EscapeDataString(Convert.ToBase64String(encryptedBytes));
            }
        }
    }
}