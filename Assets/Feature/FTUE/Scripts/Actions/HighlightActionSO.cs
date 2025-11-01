using Cysharp.Threading.Tasks;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using Nukebox.Games.Utils;
using System;
using UnityEngine;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "HighlightAction", menuName = "FTUE/Actions/Highlight")]
    public class HighlightActionSO : FTUEActionDataSO
    {
        #region Variables
        #endregion

        #region Methods
        [SerializeField] private string _targetElementId;
        [SerializeField] private Color _highlightColor = new Color(1f, 1f, 0f, 0.3f);
        [SerializeField] private bool _dimOtherUI = true;
        [SerializeField] private float _duration = 0f; // 0 means it stays until cleanup

        private GameObject _highlightOverlay;
        private GameObject _targetElement;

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

            // Bring element to front
            context.Manager.Utilities.BringToFront(_targetElement);

            // Create highlight overlay
            _highlightOverlay = context.Manager.Utilities.CreateHighlightOverlay(_targetElement, _highlightColor);

            // Dim other UI if needed
            if (_dimOtherUI)
            {
                context.Manager.Utilities.SetUIVisibility(false, _targetElement, _highlightOverlay, context.Manager.gameObject);
            }

            // Wait for duration if specified
            if (_duration > 0)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(_duration), cancellationToken: context.Manager.GetCancellationToken());
                await Cleanup(context);
            }
        }

        public override UniTask Cleanup(FTUEContext context)
        {
            // Restore UI visibility
            if (_dimOtherUI)
            {
                context.Manager.Utilities.SetUIVisibility(true);
            }

            // Remove highlight overlay
            if (_highlightOverlay != null)
            {
                Destroy(_highlightOverlay);
                _highlightOverlay = null;
            }

            // Restore original ordering
            if (_targetElement != null)
            {
                context.Manager.Utilities.RestoreOriginalOrder(_targetElement);
            }

            return UniTask.CompletedTask;
        }
        #endregion
    }
}
