using Cysharp.Threading.Tasks;
using System;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;
using Nukebox.Games.Utils;
using PrimaryMeta;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "StartCameraFollowAction", menuName = "FTUE/Actions/CameraFollow")]
    public class StartCameraFollowActionSO : FTUEActionDataSO
    {
        #region Variables
        private ISignalManager signalManager;
        private UniTaskCompletionSource taskCompletionSource;
        #endregion

        #region Methods
        public override async UniTask Execute(FTUEContext context)
        {
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            var camera = ServiceLocator.GetService<CameraMovement>();
            var devoteeSpawnManager = ServiceLocator.GetService<DevoteeSpawnManager>();
            var spawnParentTransform = devoteeSpawnManager.DevoteeSpawnParent;

            var firstDevotee = spawnParentTransform.Cast<Transform>()
                .Where(child => child.gameObject.activeSelf)
                .Select(child => child.gameObject)
                .FirstOrDefault();

            if (firstDevotee == null)
            {
                Debug.LogWarning("No active devotee found to follow");
                return;
            }

            taskCompletionSource = new UniTaskCompletionSource();

            // Start following with our callback
            camera.StartFollowing(firstDevotee.transform, true,onFollowComplete: OnCameraFollowComplete);

            // If we have a delay, wait for both the delay AND the callback
            if (Delay > 0)
            {
                await UniTask.WhenAll(
                    taskCompletionSource.Task,
                    UniTask.Delay(TimeSpan.FromSeconds(Delay), cancellationToken: context.Manager.GetCancellationToken())
                );
            }
            else
            {
                // Otherwise just wait for the callback
                await taskCompletionSource.Task;
            }
        }

        private void OnCameraFollowComplete()
        {
            // Complete the task when the camera follow is done
            taskCompletionSource?.TrySetResult();
        }

        public override UniTask Cleanup(FTUEContext context)
        {
            return UniTask.CompletedTask;
        }
        #endregion
    }

    public class StartCameraFollowSignal { }
}
