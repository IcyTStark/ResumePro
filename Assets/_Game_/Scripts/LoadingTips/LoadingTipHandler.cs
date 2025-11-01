using System.Collections;
using System.Collections.Generic;
using Nukebox.Games.Localization.Mono;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.LoadingTips
{
    public class LoadingTipHandler : MonoBehaviour
    {
        #region Variables
        [SerializeField] private TextMeshProUGUI displayName;
        [SerializeField] private int nextTipDelay;
        [SerializeField] private List<string> tipKeys;
        private Coroutine loadingTipCoroutine;
        private ISignalManager signalManager;
        #endregion

        #region Methods

        public void Start()
        {
            OnDataLoadedSignal signal = new();
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            signalManager.SendSignal(signal);

            if (loadingTipCoroutine != null)
                StopCoroutine(loadingTipCoroutine);

            loadingTipCoroutine = StartCoroutine(PlayLoadingTips());
        }

        public void OnDestory()
        {
            if (loadingTipCoroutine != null)
                StopCoroutine(loadingTipCoroutine);
        }


        private IEnumerator PlayLoadingTips()
        {
            if (tipKeys != null && tipKeys.Count > 0)
            {
                while (true)
                {
                    SetDisplayText(tipKeys[Random.Range(0, tipKeys.Count)]);
                    yield return new WaitForSeconds(nextTipDelay);
                }
            }
        }

        private void SetDisplayText(string txt)
        {
            var val = string.IsNullOrEmpty(txt);

            if (val)
                return;

            if (displayName != null)
            {
                //var convertedData = LocalizationManager.Instance.Service.Get(txt, displayName);
                displayName.text = txt;
            }
        }

        private int lastIndex = -1;

        public int GetRandomIndexNoRepeat()
        {
            if (tipKeys.Count <= 1) return 0;

            int randomIndex;
            do
            {
                randomIndex = Random.Range(0, tipKeys.Count);
            }
            while (randomIndex == lastIndex);

            lastIndex = randomIndex;
            return randomIndex;
        }
        #endregion
    }
}
