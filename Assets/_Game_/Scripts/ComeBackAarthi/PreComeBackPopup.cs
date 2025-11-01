using System;
using System.Collections;
using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games.Localization.Mono;
using TMPro;
using UnityEngine;

namespace Nukebox.Games.ComeBackAarthi
{
    public class PreComeBackPopup : MonoBehaviour
    {
        [SerializeField] private ComeBackAarthiFirebaseData firebaseData;
        [SerializeField] private TextMeshProUGUI countdownText;
        [SerializeField] private TextMeshProUGUI descriptionTxt;
        [SerializeField] private string timerKey;
        private ComeBackAarthiData aarthiData;

        public void OnEnable()
        {
            LocalizationManager.Instance.LanguageProvider.OnLanguageChanged += OnLanguageChange;

        }

        public void OnDisable()
        {
            LocalizationManager.Instance.LanguageProvider.OnLanguageChanged -= OnLanguageChange;

        }

        private void OnLanguageChange()
        {
            SetDescription();
        }

        public void ShowPopup(ComeBackAarthiData data, Action action)
        {
            aarthiData = data;
            SetDescription();
            gameObject.SetActive(true);
            StartCoroutine(CountdownCoroutine(data, action));
        }

        private void SetDescription()
        {          
            if (aarthiData!=null && descriptionTxt != null)
                descriptionTxt.text = LocalizationManager.Instance.Service.Get(aarthiData.aarthiDesckey, descriptionTxt);
        }

        private IEnumerator CountdownCoroutine(ComeBackAarthiData data, Action action)
        {
            float timeLeft = firebaseData.CountDownForPreAarthi;

            while (timeLeft > 0)
            {
                var convertedData = LocalizationManager.Instance.Service.Get(timerKey, countdownText);
                countdownText.text = string.Format(convertedData, Mathf.Ceil(timeLeft));
                yield return YieldInstructionPool.WaitForSecondsPooled(1f);
                timeLeft -= 1f;
            }

            countdownText.text = "0";
            Debug.Log("Countdown Complete!");
            ComeBackAarthiScreen.Instance.InitializeSequence(data, action);
            gameObject.SetActive(false);
        }
    }
}
