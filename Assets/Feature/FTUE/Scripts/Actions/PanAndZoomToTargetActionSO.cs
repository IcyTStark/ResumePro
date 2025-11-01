using System;
using Cysharp.Threading.Tasks;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using Nukebox.Games.Utils;
using PrimaryMeta;
using UnityEngine;
using Utils.ServiceLocator;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "PanAndZoomToTargetAction", menuName = "FTUE/Actions/Pan And Zoom To Target")]
    public class PanAndZoomToTargetActionSO : FTUEActionDataSO
    {
        #region Variables
        [SerializeField] private string _targetId;
        [SerializeField] private float _zoomLevel = 1.5f;
        #endregion

        #region Methods
        public override async UniTask Execute(FTUEContext context)
        {
            if (string.IsNullOrEmpty(_targetId))
            {
                Debug.LogWarning("FTUE: PanAndZoomToTargetActionSO has no target ID assigned.");
                return;
            }

            // Locate the target transform
            var _targetElement = context.GetCachedUIElement(_targetId);
            if (_targetElement == null)
            {
                _targetElement = context.Manager.Utilities.FindElementById(_targetId);
                if (_targetElement != null)
                {
                    context.CacheUIElement(_targetId, _targetElement);
                }
            }

            if (_targetElement == null)
            {
                Debug.LogError($"FTUE: Could not find element with ID '{_targetId}'");
                return;
            }

            Transform targetTransform = _targetElement.transform;
            if (targetTransform == null)
            {
                Debug.LogWarning($"FTUE: No target found with ID '{_targetId}'");
                return;
            }

            Debug.Log($"FTUE: Panning and zooming to target '{_targetId}'");

            var tcs = new UniTaskCompletionSource();
            var token = context.Manager.GetCancellationToken();
            var camera = ServiceLocator.GetService<CameraMovement>();

            camera.PanCameraToTargetDestination(targetTransform, _zoomLevel, true, () => tcs.TrySetResult());

            try
            {
                await tcs.Task.AttachExternalCancellation(token);
            }
            catch (OperationCanceledException)
            {
                Debug.LogWarning("FTUE: Pan and zoom cancelled.");
            }
        }

        public override UniTask Cleanup(FTUEContext context)
        {
            // Optional: reset zoom if needed
            return UniTask.CompletedTask;
        }
        #endregion
    }
}
