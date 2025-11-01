using Cysharp.Threading.Tasks;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using UnityEngine;
using Utils.ServiceLocator;
using DG.Tweening;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "HideTooltipAction", menuName = "FTUE/Actions/HideTooltip")]
    public class HideTooltipActionSO : FTUEActionDataSO
    {
        [Header("Tooltip Settings")]
        [SerializeField] private string tooltipPanelId = "TooltipPanel";

        [Header("Animation Settings")]
        [SerializeField] private bool animateOut = true;
        [SerializeField] private float animationDuration = 0.2f;
        [SerializeField] private Ease animationEase = Ease.InBack;

        [Header("Audio")]
        [SerializeField] private string tooltipHideSFX = "TooltipHide";

        public override async UniTask Execute(FTUEContext context)
        {
            // Find tooltip panel
            GameObject tooltipPanel = context.Manager.Utilities.FindElementById(tooltipPanelId);

            if (tooltipPanel == null)
            {
                Debug.LogWarning($"[FTUE] Tooltip panel with ID '{tooltipPanelId}' not found");
                return;
            }

            if (!tooltipPanel.activeInHierarchy)
            {
                Debug.LogWarning($"[FTUE] Tooltip panel '{tooltipPanelId}' is already hidden");
                return;
            }

            // Play hide sound effect
            PlayTooltipHideSFX();

            // Hide tooltip with or without animation
            if (animateOut)
            {
                await HideTooltipAnimated(tooltipPanel);
            }
            else
            {
                HideTooltipInstant(tooltipPanel);
            }

            Debug.Log($"[FTUE] Tooltip '{tooltipPanelId}' hidden");
        }

        private async UniTask HideTooltipAnimated(GameObject tooltipPanel)
        {
            // Animate tooltip disappearance
            Tween hideTween = tooltipPanel.transform.DOScale(Vector3.zero, animationDuration)
                .SetEase(animationEase)
                .OnComplete(() => tooltipPanel.SetActive(false));

            await hideTween.AsyncWaitForCompletion();
        }

        private void HideTooltipInstant(GameObject tooltipPanel)
        {
            tooltipPanel.SetActive(false);
        }

        private void PlayTooltipHideSFX()
        {
            if (!string.IsNullOrEmpty(tooltipHideSFX))
            {
                var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
                feedbackManager?.PlayAudioClip(tooltipHideSFX);
            }
        }

        public override UniTask Cleanup(FTUEContext context)
        {
            // Force hide tooltip if still visible
            GameObject tooltipPanel = context.Manager.Utilities.FindElementById(tooltipPanelId);
            if (tooltipPanel != null && tooltipPanel.activeInHierarchy)
            {
                tooltipPanel.transform.DOKill();
                tooltipPanel.SetActive(false);
            }

            return UniTask.CompletedTask;
        }
    }
}