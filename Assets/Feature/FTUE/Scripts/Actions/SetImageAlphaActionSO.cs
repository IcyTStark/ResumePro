using Cysharp.Threading.Tasks;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using Nukebox.Games.Utils;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "SetImageAlphaAction", menuName = "FTUE/Actions/SetImageAlpha")]
    public class SetImageAlphaActionSO : FTUEActionDataSO
    {
        #region Variables
        [SerializeField] private bool useDifferentBlocker = false;
        [SerializeField] private bool enableDifferentBlocker = false;
        [SerializeField] private string blockerElementId;
        [SerializeField] private string tempElementId;

        [Header("Target Settings")]
        [SerializeField] private string _targetElementId;
        private string TargetElementId
        {
            get => useDifferentBlocker ? blockerElementId : _targetElementId;
        }

        [Header("Alpha Settings")]
        [SerializeField][Range(0f, 1f)] private float _targetAlpha = 1f;
        [SerializeField] private bool _animateAlpha = false;
        [SerializeField] private float _animationDuration = 0.5f;
        [SerializeField] private AnimationCurve _animationCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        [Header("Component Type")]
        [SerializeField] private AlphaTargetType _targetType = AlphaTargetType.Auto;

        [Header("Options")]
        [SerializeField] private bool _affectChildImages = false;
        [SerializeField] private bool _restoreOnCleanup = true;

        // Storage for restoration
        private GameObject _targetElement;
        private float _originalAlpha;
        private Image _targetImage;
        private SpriteRenderer _targetSpriteRenderer;
        private CanvasGroup _targetCanvasGroup;
        private Image[] _childImages;
        private float[] _originalChildAlphas;
        #endregion

        #region Enums
        public enum AlphaTargetType
        {
            Auto,           // Automatically detect Image, SpriteRenderer, or CanvasGroup
            Image,          // Target Image component only
            SpriteRenderer, // Target SpriteRenderer component only
            CanvasGroup     // Target CanvasGroup component only
        }
        #endregion

        #region Methods
        public override async UniTask Execute(FTUEContext context)
        {
            // Find the target element
            _targetElement = context.GetCachedUIElement(TargetElementId);
            if (_targetElement == null)
            {
                _targetElement = context.Manager.Utilities.FindElementById(TargetElementId);
                if (_targetElement != null)
                {
                    context.CacheUIElement(TargetElementId, _targetElement);
                }
            }
            GameObject _targetElement1 = null;

            if (tempElementId != null)
            {
                _targetElement1 = context.GetCachedUIElement(tempElementId);
                if (_targetElement1 == null)
                {
                    _targetElement1 = context.Manager.Utilities.FindElementById(tempElementId);
                    if (_targetElement1 != null)
                    {
                        context.CacheUIElement(tempElementId, _targetElement1);
                    }
                }
            }

            if (_targetElement == null)
            {
                Debug.LogError($"FTUE: Could not find element with ID '{TargetElementId}'");
                return;
            }

            if (useDifferentBlocker)
            {
                Debug.Log($"FTUE Alpha: Enable: "+_targetElement.activeSelf);
                Debug.Log($"FTUE Alpha: Parent: "+_targetElement.transform.parent.name);
                Debug.Log($"FTUE Alpha: Parent: "+_targetElement.transform.parent.parent.name);
                _targetElement.SetActive(enableDifferentBlocker);

                Debug.Log($"FTUE Alpha: Enable11: "+ _targetElement1.activeSelf);
                _targetElement1.SetActive(enableDifferentBlocker);
                Debug.Log($"FTUE Alpha: Enable12: "+ _targetElement1.activeSelf);

                Debug.Log($"FTUE Alpha: Enabled: " + _targetElement.activeSelf);
                return;
            }

            // Find the appropriate component to modify
            FindTargetComponent();

            if (_targetImage == null && _targetSpriteRenderer == null && _targetCanvasGroup == null)
            {
                Debug.LogWarning($"FTUE: Element '{TargetElementId}' has no Image, SpriteRenderer, or CanvasGroup component to modify alpha");
                return;
            }

            // Handle child images if needed
            if (_affectChildImages)
            {
                SetupChildImages();
            }

            // Store original alpha values
            StoreOriginalValues();

            // Apply alpha change
            if (_animateAlpha && _animationDuration > 0)
            {
                await AnimateToAlpha(context);
            }
            else
            {
                SetAlphaImmediate();
            }

            // Apply delay if specified
            if (Delay > 0)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(Delay), cancellationToken: context.Manager.GetCancellationToken());
            }
        }

        private void FindTargetComponent()
        {
            switch (_targetType)
            {
                case AlphaTargetType.Auto:
                    _targetImage = _targetElement.GetComponent<Image>();
                    if (_targetImage == null)
                    {
                        _targetSpriteRenderer = _targetElement.GetComponent<SpriteRenderer>();
                        if (_targetSpriteRenderer == null)
                        {
                            _targetCanvasGroup = _targetElement.GetComponent<CanvasGroup>();
                        }
                    }
                    break;

                case AlphaTargetType.Image:
                    _targetImage = _targetElement.GetComponent<Image>();
                    break;

                case AlphaTargetType.SpriteRenderer:
                    _targetSpriteRenderer = _targetElement.GetComponent<SpriteRenderer>();
                    break;

                case AlphaTargetType.CanvasGroup:
                    _targetCanvasGroup = _targetElement.GetComponent<CanvasGroup>();
                    break;
            }
        }

        private void SetupChildImages()
        {
            if (_targetType == AlphaTargetType.Image || _targetType == AlphaTargetType.Auto)
            {
                _childImages = _targetElement.GetComponentsInChildren<Image>(true);
                _originalChildAlphas = new float[_childImages.Length];
            }
        }

        private void StoreOriginalValues()
        {
            if (_restoreOnCleanup)
            {
                if (_targetImage != null)
                {
                    _originalAlpha = _targetImage.color.a;
                }
                else if (_targetSpriteRenderer != null)
                {
                    _originalAlpha = _targetSpriteRenderer.color.a;
                }
                else if (_targetCanvasGroup != null)
                {
                    _originalAlpha = _targetCanvasGroup.alpha;
                }

                // Store child alphas
                if (_childImages != null)
                {
                    for (int i = 0; i < _childImages.Length; i++)
                    {
                        _originalChildAlphas[i] = _childImages[i].color.a;
                    }
                }
            }
        }

        private void SetAlphaImmediate()
        {
            if (_targetImage != null)
            {
                Color color = _targetImage.color;
                color.a = _targetAlpha;
                _targetImage.color = color;
                Debug.Log($"FTUE: Set Image alpha to {_targetAlpha} on '{TargetElementId}'");
            }
            else if (_targetSpriteRenderer != null)
            {
                Color color = _targetSpriteRenderer.color;
                color.a = _targetAlpha;
                _targetSpriteRenderer.color = color;
                Debug.Log($"FTUE: Set SpriteRenderer alpha to {_targetAlpha} on '{TargetElementId}'");
            }
            else if (_targetCanvasGroup != null)
            {
                _targetCanvasGroup.alpha = _targetAlpha;
                Debug.Log($"FTUE: Set CanvasGroup alpha to {_targetAlpha} on '{TargetElementId}'");
            }

            // Apply to child images
            if (_childImages != null && _affectChildImages)
            {
                foreach (var childImage in _childImages)
                {
                    Color color = childImage.color;
                    color.a = _targetAlpha;
                    childImage.color = color;
                }
                Debug.Log($"FTUE: Set alpha to {_targetAlpha} on {_childImages.Length} child images");
            }
        }

        private async UniTask AnimateToAlpha(FTUEContext context)
        {
            float startAlpha = _originalAlpha;
            float elapsedTime = 0f;

            var cancellationToken = context.Manager.GetCancellationToken();

            while (elapsedTime < _animationDuration)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                elapsedTime += Time.deltaTime;
                float progress = elapsedTime / _animationDuration;
                float curveValue = _animationCurve.Evaluate(progress);
                float currentAlpha = Mathf.Lerp(startAlpha, _targetAlpha, curveValue);

                // Apply current alpha
                SetAlphaValue(currentAlpha);

                await UniTask.Yield(cancellationToken);
            }

            // Ensure we end at the exact target alpha
            SetAlphaValue(_targetAlpha);

            Debug.Log($"FTUE: Animated alpha from {startAlpha} to {_targetAlpha} over {_animationDuration} seconds on '{TargetElementId}'");
        }

        private void SetAlphaValue(float alpha)
        {
            if (_targetImage != null)
            {
                Color color = _targetImage.color;
                color.a = alpha;
                _targetImage.color = color;
            }
            else if (_targetSpriteRenderer != null)
            {
                Color color = _targetSpriteRenderer.color;
                color.a = alpha;
                _targetSpriteRenderer.color = color;
            }
            else if (_targetCanvasGroup != null)
            {
                _targetCanvasGroup.alpha = alpha;
            }

            // Apply to child images
            if (_childImages != null && _affectChildImages)
            {
                foreach (var childImage in _childImages)
                {
                    Color color = childImage.color;
                    color.a = alpha;
                    childImage.color = color;
                }
            }
        }

        public override UniTask Cleanup(FTUEContext context)
        {
            if (!_restoreOnCleanup || _targetElement == null)
                return UniTask.CompletedTask;

            // Restore original alpha
            if (_targetImage != null)
            {
                Color color = _targetImage.color;
                color.a = _originalAlpha;
                _targetImage.color = color;
                Debug.Log($"FTUE: Restored Image alpha to {_originalAlpha} on '{TargetElementId}'");
            }
            else if (_targetSpriteRenderer != null)
            {
                Color color = _targetSpriteRenderer.color;
                color.a = _originalAlpha;
                _targetSpriteRenderer.color = color;
                Debug.Log($"FTUE: Restored SpriteRenderer alpha to {_originalAlpha} on '{TargetElementId}'");
            }
            else if (_targetCanvasGroup != null)
            {
                _targetCanvasGroup.alpha = _originalAlpha;
                Debug.Log($"FTUE: Restored CanvasGroup alpha to {_originalAlpha} on '{TargetElementId}'");
            }

            // Restore child alphas
            if (_childImages != null && _originalChildAlphas != null)
            {
                for (int i = 0; i < _childImages.Length && i < _originalChildAlphas.Length; i++)
                {
                    if (_childImages[i] != null)
                    {
                        Color color = _childImages[i].color;
                        color.a = _originalChildAlphas[i];
                        _childImages[i].color = color;
                    }
                }
                Debug.Log($"FTUE: Restored alpha on {_childImages.Length} child images");
            }

            // Clear references
            _targetElement = null;
            _targetImage = null;
            _targetSpriteRenderer = null;
            _targetCanvasGroup = null;
            _childImages = null;
            _originalChildAlphas = null;

            return UniTask.CompletedTask;
        }

        #region Editor Helpers
        [NaughtyAttributes.Button("Preview Alpha Change")]
        private void PreviewAlpha()
        {
            if (Application.isPlaying && _targetElement != null)
            {
                FindTargetComponent();
                SetAlphaImmediate();
                Debug.Log($"Preview: Set alpha to {_targetAlpha} on '{TargetElementId}'");
            }
        }

        [NaughtyAttributes.Button("Restore Original Alpha")]
        private void RestoreAlpha()
        {
            if (Application.isPlaying && _targetElement != null && _restoreOnCleanup)
            {
                SetAlphaValue(_originalAlpha);
                Debug.Log($"Restored: Set alpha to {_originalAlpha} on '{TargetElementId}'");
            }
        }

        [NaughtyAttributes.Button("Find Current Alpha")]
        private void FindCurrentAlpha()
        {
            if (_targetElement != null)
            {
                FindTargetComponent();

                if (_targetImage != null)
                {
                    Debug.Log($"Current Image alpha: {_targetImage.color.a}");
                }
                else if (_targetSpriteRenderer != null)
                {
                    Debug.Log($"Current SpriteRenderer alpha: {_targetSpriteRenderer.color.a}");
                }
                else if (_targetCanvasGroup != null)
                {
                    Debug.Log($"Current CanvasGroup alpha: {_targetCanvasGroup.alpha}");
                }
                else
                {
                    Debug.LogWarning("No alpha-supporting component found");
                }
            }
        }

        [NaughtyAttributes.Button("Set Alpha to 0 (Hide)")]
        private void SetToTransparent()
        {
            _targetAlpha = 0f;
        }

        [NaughtyAttributes.Button("Set Alpha to 1 (Show)")]
        private void SetToOpaque()
        {
            _targetAlpha = 1f;
        }

        [NaughtyAttributes.Button("Set Alpha to 0.5 (Semi-transparent)")]
        private void SetToSemiTransparent()
        {
            _targetAlpha = 0.5f;
        }
        #endregion
        #endregion
    }
}