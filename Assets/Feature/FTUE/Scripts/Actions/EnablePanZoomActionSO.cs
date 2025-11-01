using Cysharp.Threading.Tasks;
using System;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;
using Nukebox.Games.Utils;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "EnablePanZoomAction", menuName = "FTUE/Actions/EnablePanZoom")]
    public class EnablePanZoomActionSO : FTUEActionDataSO
    {
        #region Variables
        private ISignalManager signalManager;
        #endregion

        #region Methods
        public override async UniTask Execute(FTUEContext context)
        {
            Debug.Log("FTUE: Enabling pan and zoom.");

            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            signalManager.SendSignal<EnablePanZoomSignal>();

            await UniTask.Delay(TimeSpan.FromSeconds(Delay), cancellationToken: context.Manager.GetCancellationToken());
        }

        public override UniTask Cleanup(FTUEContext context)
        {
            return UniTask.CompletedTask;
        }
        #endregion
    }

    public class EnablePanZoomSignal { }
}
