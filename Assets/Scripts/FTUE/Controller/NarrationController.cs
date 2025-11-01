using System;
using System.Collections;
using NaughtyAttributes;
using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games.FTUE.Model;
using Nukebox.Games.FTUE.View;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.FTUE.Controller
{
    public class NarrationController :  MonoBehaviour
    {
        #region Variables
        public NarrationView view;
        private NarrationDataSO currentNarration;
        private Coroutine narrationCoroutine;
        private Action onNarrationEndCallback;
        private ISignalManager signalManager;
        #endregion

        #region Methods
        private void Awake()
        {
            signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager.AddListener<NarrationInitSignal>(Init);
            signalManager.AddListener<HideNarration>(HideNarrationUI);
        }

        private void OnDisable()
        {
            signalManager.RemoveListener<NarrationInitSignal>(Init);
            signalManager.RemoveListener<HideNarration>(HideNarrationUI);
        }

        private void HideNarrationUI(HideNarration narration)
        {
            view.Hide();
        }

        private void Init(NarrationInitSignal signal)
        {
            Init(signal.narrationDataSO, signal.callback);
        }

        public void Init(NarrationDataSO narrationData, Action onNarrationEnd)
        {
            currentNarration = narrationData;
            onNarrationEndCallback = onNarrationEnd;

            if (narrationCoroutine != null)
            {
                StopCoroutine(narrationCoroutine);
            }

            narrationCoroutine = StartCoroutine(PlayNarration());
        }

        public void DeInit()
        {
            view.Hide();
        }

        [Button]
        public void Skip()
        {
            if (narrationCoroutine != null)
            {
                StopCoroutine(narrationCoroutine);
            }

            EndNarration();
        }

        private IEnumerator PlayNarration()
        {
            if (currentNarration == null || currentNarration.line == null)
            {
                EndNarration();
                yield break;
            }

            var line = currentNarration.line;
            view.ClearDialogue();
            view.Show();
            view.SetDialogue(line.text, line.voiceOver);

            float waitTime = line.voiceOver != null ? line.voiceOver.length : 2f;
            yield return YieldInstructionPool.WaitForSecondsPooled(waitTime);
            yield return YieldInstructionPool.WaitForSecondsPooled(line.delayAfter);

        }

        private void EndNarration()
        {
            narrationCoroutine = null;
            onNarrationEndCallback?.Invoke();
        }
        #endregion
    }
}

public class NarrationInitSignal
{
    public NarrationDataSO narrationDataSO;
    public Action callback;
}

public class HideNarration { }