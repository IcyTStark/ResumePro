using Cysharp.Threading.Tasks;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using Nukebox.Games.Utils;
using UnityEngine;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "UpgradeCounterAction", menuName = "FTUE/Actions/UpgradeCounter")]
    public class UpgradeCounterActionSO : FTUEActionDataSO
    {
        [Header("Upgrade Counter Settings")]
        [SerializeField] private int requiredUpgrades = 5;
        [SerializeField] private string facilityType = "ShoeLocker";
        [SerializeField] private bool autoCloseOnComplete = true;

        private int currentCount = 0;
        private bool upgradeCompleted = false;

        public override async UniTask Execute(FTUEContext context)
        {
            currentCount = 0;

            // Listen for upgrade completion
            FTUEManager.SignalBus += OnUpgradeSignal;

            // Wait until required upgrades are done
            await UniTask.WaitUntil(() => currentCount >= requiredUpgrades ||
                context.Manager.GetCancellationToken().IsCancellationRequested,
                cancellationToken: context.Manager.GetCancellationToken());

            // Cleanup
            FTUEManager.SignalBus -= OnUpgradeSignal;

            if (autoCloseOnComplete && currentCount >= requiredUpgrades)
            {
                FTUEManager.SignalBus?.Invoke("CloseShoeLocker");
            }
        }

        private void OnUpgradeSignal(string signalId)
        {
            if (signalId == "FacilityUpgradeCompleted")
            {
                currentCount++;
                Debug.Log($"FTUE: Upgrade {currentCount}/{requiredUpgrades} completed");
            }
        }

        public override UniTask Cleanup(FTUEContext context)
        {
            FTUEManager.SignalBus -= OnUpgradeSignal;
            return UniTask.CompletedTask;
        }
    }
}