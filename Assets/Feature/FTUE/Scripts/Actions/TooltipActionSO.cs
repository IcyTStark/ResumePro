using System.Threading;
using Cysharp.Threading.Tasks;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Utils;
using TMPro;
using UnityEngine;
using static UnityEngine.Rendering.DebugUI;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "TooltipAction", menuName = "FTUE/Actions/Tooltip")]
    public class TooltipActionSO : FTUEActionDataSO
    {
        #region Variables
        [SerializeField] private string _localizedText;
        [SerializeField] private string _tooltipPanelId = "TooltipPanel";
        [SerializeField] private float _tooltipYPosition = -1;
        [SerializeField] private bool _waitForSignal = false;
        [SerializeField] private string _signalId = "FTUE_TooltipActionDone";
        private GameObject panel;
        #endregion

        #region Methods
        public override async UniTask Execute(FTUEContext context)
        {
            GameObject tooltipPanel = context.GetCachedUIElement(_tooltipPanelId);

            if (tooltipPanel == null)
            {
                tooltipPanel = context.Manager.Utilities.FindElementById(_tooltipPanelId);
                if (tooltipPanel != null)
                    context.CacheUIElement(_tooltipPanelId, tooltipPanel);
            }

            if (tooltipPanel != null)
            {
                string localizedTooltip = LocalizationManager.Instance.Service.Get(_localizedText);
                ShowTooltip(tooltipPanel, localizedTooltip);

                if (_waitForSignal)
                {
                    await WaitForSignal(_signalId, context.Manager.GetCancellationToken());
                    HideTooltip(tooltipPanel);
                }
            }
            else
            {
                Debug.LogWarning("FTUE: Tooltip panel not found!");
            }
        }

        private void ShowTooltip(GameObject panel, string text)
        {
            panel.SetActive(true);
            this.panel = panel;
            if (_tooltipYPosition >= 0)
            {
                Vector3 currentPos = panel.transform.localPosition;
                panel.transform.localPosition = new Vector3(currentPos.x, _tooltipYPosition, currentPos.z);
            }

            TextMeshProUGUI textComponent = panel.GetComponentInChildren<TextMeshProUGUI>();
            if (textComponent != null)
            {
                LocalizationManager.Instance.Service.SetFont(textComponent);
                textComponent.text = text;
            }
        }

        private void HideTooltip(GameObject panel)
        {
            panel.SetActive(false);
        }

        private async UniTask WaitForSignal(string signalToWaitFor, CancellationToken token)
        {
            var tcs = new UniTaskCompletionSource();

            void OnSignalReceived(string receivedSignal)
            {
                if (receivedSignal == signalToWaitFor)
                {
                    FTUEManager.SignalBus -= OnSignalReceived;
                    tcs.TrySetResult();
                }
            }

            FTUEManager.SignalBus += OnSignalReceived;

            token.Register(() =>
            {
                FTUEManager.SignalBus -= OnSignalReceived;
                tcs.TrySetCanceled();
            });

            await tcs.Task;
        }

        public override UniTask Cleanup(FTUEContext context)
        {
            GameObject tooltipPanel = context.GetCachedUIElement(_tooltipPanelId);
            if (tooltipPanel != null)
                HideTooltip(tooltipPanel);

            return UniTask.CompletedTask;
        }

        [NaughtyAttributes.Button]
        public void SetCallout()
        {
            Vector3 currentPos = panel.transform.localPosition;
            panel.transform.localPosition = new Vector3(currentPos.x, _tooltipYPosition, currentPos.z);
        }
        #endregion
    }
}
