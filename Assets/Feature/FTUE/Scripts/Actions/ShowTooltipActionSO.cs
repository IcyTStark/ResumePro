using Cysharp.Threading.Tasks;
using DG.Tweening;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using Nukebox.Games.Localization.Mono;
using TMPro;
using UnityEngine;
using Utils.ServiceLocator;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "ShowTooltipAction", menuName = "FTUE/Actions/ShowTooltip")]
    public class ShowTooltipActionSO : FTUEActionDataSO
    {
        #region Variables
        [Header("Tooltip Settings")]
        [SerializeField] private string tooltipPanelId = "TooltipPanel";
        [SerializeField] private string tooltipTextId = "TooltipText";
        [SerializeField] private string tooltipMessage = "Hold to upgrade faster!";
        [SerializeField] private bool useLocalization = true;
        [SerializeField] private string localizationKey = "TOOLTIP_HOLD_UPGRADE";

        [Header("Position Settings")]
        [SerializeField] private bool setCustomPosition = false;
        [SerializeField] private Vector2 customPosition = Vector2.zero;
        [SerializeField] private bool useWorldPosition = false;
        [SerializeField] private string targetElementId = ""; // Position tooltip near this element

        [Header("Animation Settings")]
        [SerializeField] private bool animateIn = true;
        [SerializeField] private float animationDuration = 0.3f;
        [SerializeField] private DG.Tweening.Ease animationEase = DG.Tweening.Ease.OutBack;

        [Header("Audio")]
        [SerializeField] private string tooltipSFX = "TooltipShow";
        #endregion

        #region Methods
        public override async UniTask Execute(FTUEContext context)
        {
            // Find tooltip panel
            GameObject tooltipPanel = context.Manager.Utilities.FindElementById(tooltipPanelId);

            if (tooltipPanel == null)
            {
                Debug.LogError($"[FTUE] Tooltip panel with ID '{tooltipPanelId}' not found");
                return;
            }

            // Set tooltip text
            SetTooltipText(context, tooltipPanel);

            // Position tooltip if needed
            if (setCustomPosition || !string.IsNullOrEmpty(targetElementId))
            {
                PositionTooltip(context, tooltipPanel);
            }

            // Show tooltip
            ShowTooltip(tooltipPanel);

            // Play sound effect
            PlayTooltipSFX();

            Debug.Log($"[FTUE] Tooltip shown with message: {GetDisplayText()}");

            await UniTask.CompletedTask;
        }

        private void SetTooltipText(FTUEContext context, GameObject tooltipPanel)
        {
            // Find text component
            GameObject tooltipTextObj = null;

            if (!string.IsNullOrEmpty(tooltipTextId))
            {
                tooltipTextObj = context.Manager.Utilities.FindElementById(tooltipTextId);
            }

            // If no specific text element found, look for text in tooltip panel
            if (tooltipTextObj == null)
            {
                tooltipTextObj = tooltipPanel.GetComponentInChildren<TextMeshProUGUI>()?.gameObject;
            }

            if (tooltipTextObj != null)
            {
                var textComponent = tooltipTextObj.GetComponent<TextMeshProUGUI>();
                if (textComponent != null)
                {
                    string displayText = GetDisplayText();
                    textComponent.text = displayText;

                    // Set font if using localization
                    if (useLocalization)
                    {
                        LocalizationManager.Instance.Service.SetFont(textComponent);
                    }
                }
            }
            else
            {
                Debug.LogWarning($"[FTUE] Could not find text component for tooltip");
            }
        }

        private string GetDisplayText()
        {
            if (useLocalization && !string.IsNullOrEmpty(localizationKey))
            {
                return LocalizationManager.Instance.Service.Get(localizationKey);
            }

            return tooltipMessage;
        }

        private void PositionTooltip(FTUEContext context, GameObject tooltipPanel)
        {
            RectTransform tooltipRect = tooltipPanel.GetComponent<RectTransform>();
            if (tooltipRect == null) return;

            if (setCustomPosition)
            {
                // Use custom position
                if (useWorldPosition)
                {
                    tooltipRect.position = customPosition;
                }
                else
                {
                    tooltipRect.anchoredPosition = customPosition;
                }
            }
            else if (!string.IsNullOrEmpty(targetElementId))
            {
                // Position near target element
                GameObject targetElement = context.Manager.Utilities.FindElementById(targetElementId);
                if (targetElement != null)
                {
                    RectTransform targetRect = targetElement.GetComponent<RectTransform>();
                    if (targetRect != null)
                    {
                        // Position tooltip above the target element
                        Vector2 targetPos = targetRect.anchoredPosition;
                        Vector2 offset = new Vector2(0, targetRect.rect.height + 20); // 20 pixels above
                        tooltipRect.anchoredPosition = targetPos + offset;
                    }
                }
            }
        }

        private void ShowTooltip(GameObject tooltipPanel)
        {
            tooltipPanel.SetActive(true);

            if (animateIn)
            {
                // Animate tooltip appearance
                tooltipPanel.transform.localScale = Vector3.zero;
                tooltipPanel.transform.DOScale(Vector3.one, animationDuration)
                    .SetEase(animationEase);
            }
        }

        private void PlayTooltipSFX()
        {
            if (!string.IsNullOrEmpty(tooltipSFX))
            {
                var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
                feedbackManager?.PlayAudioClip(tooltipSFX);
            }
        }

        public override UniTask Cleanup(FTUEContext context)
        {
            // Don't auto-hide on cleanup - let HideTooltipActionSO handle it
            return UniTask.CompletedTask;
        }
        #endregion
    }
}
