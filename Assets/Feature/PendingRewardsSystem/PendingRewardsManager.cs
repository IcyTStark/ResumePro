using System.Threading.Tasks;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Feature.PendingRewardsSystem
{
    public class PendingRewardsManager :  Singleton<PendingRewardsManager>
    {
        [Header("Debug Info")]
        [SerializeField] private bool debugLogs = true;
        [SerializeField] private bool processOnStart = true;

        private ISignalManager signalManager;
        private bool hasProcessedPendingRewards = false;

        protected override void Awake()
        {
            base.Awake();
            ServiceLocator.RegisterService(this);
            signalManager = ServiceLocator.GetService<ISignalManager>();
        }

        private void Start()
        {
            if (processOnStart)
            {
                ProcessPendingRewardsAsync();
            }
        }

        public async void AddPendingReward(long amount)
        {
            AddPendingRewardAsync(amount);
        }

        /// <summary>
        /// Async version for internal use
        /// </summary>
        private async void AddPendingRewardAsync(long amount)
        {
            if (amount <= 0)
            {
                LogDebug($"Invalid reward amount: {amount}");
                return;
            }
            SaveSystemHelper.PendingRewards.Data.punyaToAdd.Add(amount);
              
            LogDebug($"Added pending reward: {amount}");
        }

        /// <summary>
        /// Process all pending rewards and add them to the player's currency
        /// </summary>
        public async Task ProcessPendingRewardsAsync()
        {
            if (hasProcessedPendingRewards)
            {
                LogDebug("Pending rewards already processed this session");
                return;
            }
            var pendingRewards = SaveSystemHelper.PendingRewards.Data;

            if (pendingRewards.punyaToAdd.Count <= 0)
            {
                LogDebug("No pending rewards to process");
                hasProcessedPendingRewards = true;
                return;
            }

            var allPendingRewards = pendingRewards.punyaToAdd;
            bool rewardsProcessed = false;

            foreach (var reward in allPendingRewards)
            {
                if (ProcessRewardType(reward))
                {
                    rewardsProcessed = true;
                    LogDebug($"Processed {reward} to wallet ");
                }
            }

            if (rewardsProcessed)
            {
                // Clear all pending rewards after processing
                pendingRewards.ClearAllPendingRewards();
                //SaveSystemHelper.SaveAllData();

                // Send signal to notify other systems that rewards were processed
                signalManager?.SendSignal(new OnPendingRewardsProcessedSignal());

                LogDebug("All pending rewards processed and cleared");
            }

            hasProcessedPendingRewards = true;
        }


        public void ClearPendingRewards()
        {
            var pendingRewards = SaveSystemHelper.PendingRewards.Data;

            pendingRewards.ClearAllPendingRewards();
            SaveSystemHelper.PendingRewards.MarkAsDirty();
            SaveSystemHelper.SaveAllData();
        }
        
        private bool ProcessRewardType(long amount)
        {
            var economyManager = EconomyManager.Instance;
            try
            {
               economyManager.AddCurrency(CurrencyType.punya, amount);
                return true;
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[PendingRewards] Failed to process reward: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Check if there are any pending rewards
        /// </summary>
        /// <returns>True if there are pending rewards</returns>
        public bool HasPendingRewards()
        {
            var saveData = SaveSystemHelper.PendingRewards.Data;
            return saveData.punyaToAdd.Count > 0;
        }

        /// <summary>
        /// Manually trigger processing of pending rewards (useful for testing or specific scenarios)
        /// </summary>
        public void ManuallyProcessPendingRewards()
        {
            hasProcessedPendingRewards = false;
            ProcessPendingRewardsAsync();
        }

        private void LogDebug(string message)
        {
            if (debugLogs)
            {
                Debug.Log($"[PendingRewards] {message}");
            }
        }

        private void OnDestroy()
        {
            Debug.Log("Someone is killing me. Save me");
        }
    }

    public class OnPendingRewardsProcessedSignal
    {
        public OnPendingRewardsProcessedSignal()
        {
        }
    }
}
