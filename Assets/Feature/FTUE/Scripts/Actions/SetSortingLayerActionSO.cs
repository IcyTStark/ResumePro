using Cysharp.Threading.Tasks;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using Nukebox.Games.Utils;
using System;
using UnityEngine;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "SetSortingLayerAction", menuName = "FTUE/Actions/SetSortingLayer")]
    public class SetSortingLayerActionSO : FTUEActionDataSO
    {
        #region Variables
        [Header("Target Settings")]
        [SerializeField] private string _targetElementId;

        [Header("Sorting Settings")]
        [SerializeField] private string _sortingLayerName = "Default";
        [SerializeField] private int _sortingOrder = 0;
        [SerializeField] private bool _overrideSorting = true;

        [Header("Component Type")]
        [SerializeField] private ComponentType _componentType = ComponentType.Auto;

        // Storage for original values
        private GameObject _targetElement;
        private SpriteRenderer _spriteRenderer;
        private Canvas _canvas;
        private string _originalSortingLayerName;
        private int _originalSortingOrder;
        private bool _originalOverrideSorting;
        private bool _hadCanvas;
        #endregion

        #region Enums
        public enum ComponentType
        {
            Auto,           // Automatically detect SpriteRenderer or Canvas
            SpriteRenderer, // Force SpriteRenderer
            Canvas          // Force Canvas
        }
        #endregion

        #region Methods
        public override async UniTask Execute(FTUEContext context)
        {
            // Find the target element
            _targetElement = context.GetCachedUIElement(_targetElementId);
            if (_targetElement == null)
            {
                _targetElement = context.Manager.Utilities.FindElementById(_targetElementId);
                if (_targetElement != null)
                {
                    context.CacheUIElement(_targetElementId, _targetElement);
                }
            }

            if (_targetElement == null)
            {
                Debug.LogError($"FTUE: Could not find element with ID '{_targetElementId}'");
                return;
            }

            // Determine which component to work with
            if (_componentType == ComponentType.Auto || _componentType == ComponentType.SpriteRenderer)
            {
                _spriteRenderer = _targetElement.GetComponent<SpriteRenderer>();
                if (_spriteRenderer != null)
                {
                    SetSpriteRendererSorting();
                }
            }

            if ((_componentType == ComponentType.Auto && _spriteRenderer == null) || _componentType == ComponentType.Canvas)
            {
                _canvas = _targetElement.GetComponent<Canvas>();
                if (_canvas == null && (_componentType == ComponentType.Canvas || _componentType == ComponentType.Auto))
                {
                    // Create canvas if it doesn't exist and we need one
                    _canvas = _targetElement.AddComponent<Canvas>();
                    _hadCanvas = false;

                    // Add GraphicRaycaster if needed
                    if (_targetElement.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
                    {
                        _targetElement.AddComponent<UnityEngine.UI.GraphicRaycaster>();
                    }
                }
                else
                {
                    _hadCanvas = true;
                }

                if (_canvas != null)
                {
                    SetCanvasSorting();
                }
            }

            if (_spriteRenderer == null && _canvas == null)
            {
                Debug.LogWarning($"FTUE: Element '{_targetElementId}' has no SpriteRenderer or Canvas component");
            }

            // Apply delay if specified
            if (Delay > 0)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(Delay), cancellationToken: context.Manager.GetCancellationToken());
            }
        }

        private void SetSpriteRendererSorting()
        {
            // Store original values
            _originalSortingLayerName = _spriteRenderer.sortingLayerName;
            _originalSortingOrder = _spriteRenderer.sortingOrder;

            // Apply new values
            _spriteRenderer.sortingLayerName = _sortingLayerName;
            _spriteRenderer.sortingOrder = _sortingOrder;

            Debug.Log($"FTUE: Set SpriteRenderer sorting - Layer: {_sortingLayerName}, Order: {_sortingOrder}");
        }

        private void SetCanvasSorting()
        {
            // Store original values
            _originalSortingLayerName = _canvas.sortingLayerName;
            _originalSortingOrder = _canvas.sortingOrder;
            _originalOverrideSorting = _canvas.overrideSorting;

            // Apply new values
            _canvas.overrideSorting = _overrideSorting;
            _canvas.sortingLayerName = _sortingLayerName;
            _canvas.sortingOrder = _sortingOrder;

            Debug.Log($"FTUE: Set Canvas sorting - Override: {_overrideSorting}, Layer: {_sortingLayerName}, Order: {_sortingOrder}");
        }

        public override UniTask Cleanup(FTUEContext context)
        {
            // Restore original sorting for SpriteRenderer
            if (_spriteRenderer != null)
            {
                _spriteRenderer.sortingLayerName = _originalSortingLayerName;
                _spriteRenderer.sortingOrder = _originalSortingOrder;
                Debug.Log($"FTUE: Restored SpriteRenderer sorting - Layer: {_originalSortingLayerName}, Order: {_originalSortingOrder}");
            }

            // Restore original sorting for Canvas
            if (_canvas != null)
            {
                if (_hadCanvas)
                {
                    // Restore original values if canvas existed before
                    _canvas.overrideSorting = _originalOverrideSorting;
                    _canvas.sortingLayerName = _originalSortingLayerName;
                    _canvas.sortingOrder = _originalSortingOrder;
                    Debug.Log($"FTUE: Restored Canvas sorting - Override: {_originalOverrideSorting}, Layer: {_originalSortingLayerName}, Order: {_originalSortingOrder}");
                }
                else
                {
                    // Remove canvas if we created it
                    var graphicRaycaster = _targetElement.GetComponent<UnityEngine.UI.GraphicRaycaster>();
                    if (graphicRaycaster != null)
                    {
                        UnityEngine.Object.Destroy(graphicRaycaster);
                    }
                    UnityEngine.Object.Destroy(_canvas);
                    Debug.Log($"FTUE: Removed dynamically created Canvas from element '{_targetElementId}'");
                }
            }

            // Clear references
            _targetElement = null;
            _spriteRenderer = null;
            _canvas = null;

            return UniTask.CompletedTask;
        }
        #endregion
    }
}