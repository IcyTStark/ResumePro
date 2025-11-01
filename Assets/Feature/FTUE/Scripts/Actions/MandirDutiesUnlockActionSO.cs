using Cysharp.Threading.Tasks;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using Utils.ServiceLocator;
using Nukebox.Games.Utils;
using Nukebox.Games.Localization.Implementation;
using Nukebox.Games.Localization.Mono;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "MandirDutiesUnlockAction", menuName = "FTUE/Actions/MandirDutiesUnlock")]
    public class MandirDutiesUnlockActionSO : FTUEActionDataSO
    {
        [Header("UI Element IDs")]
        [SerializeField] private string notificationPanelId = "AchievementNotificationPanel";
        [SerializeField] private string notificationTextId = "NotificationText";
        [SerializeField] private string mandirDutiesIconId = "MandirDutiesIcon";
        [SerializeField] private string uiCanvasId = "MainUICanvas";

        [Header("Notification Settings")]
        [SerializeField] private string notificationMessage = "MANDIR DUTIES UNLOCKED!";
        [SerializeField] private float notificationDisplayTime = 2f;

        [Header("Icon Animation Settings")]
        [SerializeField] private float iconAppearDelay = 0.5f;
        [SerializeField] private float iconFlyDuration = 1.2f;
        [SerializeField] private Vector2 iconSize = new Vector2(120, 120);
        [SerializeField] private Ease iconFlyEase = Ease.OutCubic;

        [Header("SFX Settings")]
        [SerializeField] private string unlockSFXName = "MandirDutiesUnlock";
        [SerializeField] private string iconFlySFXName = "IconFly";

        private GameObject centerIcon;
        private GameObject mandirDutiesIcon;
        private GameObject notificationPanel;
        private GameObject uiCanvas;

        public override async UniTask Execute(FTUEContext context)
        {
            // Step 1: Show notification using element ID
            ShowNotificationUI(context);

            // Step 2: Wait for notification delay
            await UniTask.Delay(System.TimeSpan.FromSeconds(iconAppearDelay),
                cancellationToken: context.Manager.GetCancellationToken());

            // Step 3: Show center icon
            //await ShowCenterIcon(context);

            // Step 4: Wait for user tap anywhere
            await WaitForAnyTap(context);

            // Step 5: Animate icon flying to final position
            await AnimateIconToFinalPosition(context);

            // Step 6: Hide notification and cleanup
            HideNotificationUI(context);
            CleanupCenterIcon();
        }

        private void ShowNotificationUI(FTUEContext context)
        {
            // Find notification panel using element ID
            notificationPanel = context.Manager.Utilities.FindElementById(notificationPanelId);

            if (notificationPanel != null)
            {
                // Enable notification panel
                notificationPanel.SetActive(true);

                // Update notification text if text element exists
                GameObject notificationTextObj = context.Manager.Utilities.FindElementById(notificationTextId);
                if (notificationTextObj != null)
                {
                    var textComponent = notificationTextObj.GetComponent<TMPro.TextMeshProUGUI>();
                    if (textComponent != null)
                    {
                        var localizationService = LocalizationManager.Instance.Service;
                        var locaText = localizationService.Get(notificationMessage, textComponent);
                        textComponent.text = locaText;
                    }
                }

                // Play unlock sound
                var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
                feedbackManager?.PlayAudioClip(unlockSFXName);

                Debug.Log($"[FTUE] Notification panel '{notificationPanelId}' enabled with message: {notificationMessage}");
            }
            else
            {
                Debug.LogWarning($"[FTUE] Notification panel with ID '{notificationPanelId}' not found");
            }
        }

        private void HideNotificationUI(FTUEContext context)
        {
            //if (notificationPanel != null)
            //{
            //    notificationPanel.SetActive(false);
            //    Debug.Log($"[FTUE] Notification panel '{notificationPanelId}' disabled");
            //}
        }

        private async UniTask ShowCenterIcon(FTUEContext context)
        {
            // Find elements using IDs
            mandirDutiesIcon = context.Manager.Utilities.FindElementById(mandirDutiesIconId);
            uiCanvas = context.Manager.Utilities.FindElementById(uiCanvasId);

            if (mandirDutiesIcon == null)
            {
                Debug.LogError($"FTUE: Could not find Mandir Duties icon with ID '{mandirDutiesIconId}'");
                return;
            }

            if (uiCanvas == null)
            {
                Debug.LogError($"FTUE: Could not find UI canvas with ID '{uiCanvasId}'");
                return;
            }

            // Create center icon
            await CreateCenterIcon();
        }

        private async UniTask CreateCenterIcon()
        {
            centerIcon = new GameObject("FTUE_CenterIcon");
            centerIcon.transform.SetParent(uiCanvas.transform, false);

            // Copy appearance from target icon
            Image originalImage = mandirDutiesIcon.GetComponent<Image>();
            if (originalImage != null)
            {
                Image centerImage = centerIcon.AddComponent<Image>();
                centerImage.sprite = originalImage.sprite;
                centerImage.color = originalImage.color;

                RectTransform centerRect = centerIcon.GetComponent<RectTransform>();
                centerRect.sizeDelta = iconSize;
                centerRect.anchoredPosition = Vector2.zero; // Center of screen
                centerRect.localScale = Vector3.zero;

                // Animate appearance
                centerIcon.transform.DOScale(Vector3.one, 0.8f).SetEase(Ease.OutElastic);

                // Wait for scale animation then add pulsing
                await UniTask.Delay(800);

                centerIcon.transform.DOScale(Vector3.one * 1.1f, 1f)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine);

                Debug.Log("[FTUE] Center icon created and animated");
            }
        }

        private async UniTask WaitForAnyTap(FTUEContext context)
        {
            bool tapped = false;

            while (!tapped && !context.Manager.GetCancellationToken().IsCancellationRequested)
            {
                if (UnityEngine.Input.GetMouseButtonDown(0) ||
                    (UnityEngine.Input.touchCount > 0 && UnityEngine.Input.GetTouch(0).phase == TouchPhase.Began))
                {
                    tapped = true;
                    break;
                }

                await UniTask.Yield(PlayerLoopTiming.Update, context.Manager.GetCancellationToken());
            }

            Debug.Log("[FTUE] Screen tapped - starting icon fly animation");
        }

        private async UniTask AnimateIconToFinalPosition(FTUEContext context)
        {
            if (centerIcon == null || mandirDutiesIcon == null) return;

            // Play fly sound
            var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            feedbackManager?.PlayAudioClip(iconFlySFXName);

            // Stop pulsing animation
            centerIcon.transform.DOKill();

            // Get target position in canvas space
            Vector2 targetPosition = GetCanvasPosition(mandirDutiesIcon.transform);

            // Create fly animation sequence
            Sequence flySequence = DOTween.Sequence();

            flySequence.Append(centerIcon.transform.DOScale(Vector3.one * 0.8f, iconFlyDuration * 0.3f));
            flySequence.Join(
                centerIcon.GetComponent<RectTransform>()
                    .DOAnchorPos(targetPosition, iconFlyDuration)
                    .SetEase(iconFlyEase)
            );
            flySequence.Insert(iconFlyDuration * 0.8f,
                centerIcon.GetComponent<Image>().DOFade(0f, iconFlyDuration * 0.2f));

            flySequence.OnComplete(() => ActivateMandirDutiesIcon(context));

            await flySequence.AsyncWaitForCompletion();
        }

        private void ActivateMandirDutiesIcon(FTUEContext context)
        {
            if (mandirDutiesIcon != null)
            {
                // Enable the icon
                mandirDutiesIcon.SetActive(true);

                // Add highlight effect
                mandirDutiesIcon.transform.DOPunchScale(Vector3.one * 0.3f, 0.6f, 10, 1f);

                // Enable button interaction if it has one
                Button button = mandirDutiesIcon.GetComponent<Button>();
                if (button != null)
                {
                    button.interactable = true;
                }

                Debug.Log($"[FTUE] Mandir Duties icon '{mandirDutiesIconId}' activated");
            }
        }

        private Vector2 GetCanvasPosition(Transform targetTransform)
        {
            RectTransform canvasRect = uiCanvas.GetComponent<RectTransform>();
            RectTransform targetRect = targetTransform.GetComponent<RectTransform>();

            if (canvasRect != null && targetRect != null)
            {
                // Convert target position to canvas local position
                Vector3 worldPos = targetTransform.position;
                Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(null, worldPos);

                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRect, screenPos, null, out Vector2 localPos);

                return localPos;
            }

            return Vector2.zero;
        }

        private void CleanupCenterIcon()
        {
            if (centerIcon != null)
            {
                centerIcon.transform.DOKill();
                Object.Destroy(centerIcon);
                centerIcon = null;
            }
        }

        public override UniTask Cleanup(FTUEContext context)
        {
            HideNotificationUI(context);
            CleanupCenterIcon();
            return UniTask.CompletedTask;
        }
    }
}