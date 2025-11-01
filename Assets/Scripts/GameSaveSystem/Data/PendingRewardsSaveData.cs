using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using UnityEngine;

namespace Nukebox.Games.GameSaveSystem.Data
{
    [System.Serializable]
    public class PendingRewardsSaveData
    {
        // Replace Dictionary with serializable list
        //[SerializeField][JsonProperty] private List<PendingRewardEntry> pendingRewards = new List<PendingRewardEntry>();
        [JsonProperty]
        public List<long> punyaToAdd;

        public PendingRewardsSaveData()
        {
            punyaToAdd = new();
        }

        // Helper class that Unity can serialize
        //    [System.Serializable]
        //    public class PendingRewardEntry
        //    {
        //        public RewardTypes rewardType;
        //        public double mantissa;
        //        public int exponent;

        //        public PendingRewardEntry(RewardTypes type, double mantissa, int exponent)
        //        {
        //            this.rewardType = type;
        //            this.mantissa = mantissa;
        //            this.exponent = exponent;
        //        }
        //    }

        //    public List<PendingRewardEntry> GetAllPendingRewards()
        //    {
        //        return pendingRewards;
        //    }

        //    public (double mantissa, int exponent) GetPendingRewardForType(RewardTypes rewardType)
        //    {
        //        if (pendingRewards.Count == 0)
        //        {
        //            Debug.Log("[PendingRewards] No pending rewards");
        //            return (0, 0);
        //        }

        //        var entry = pendingRewards.FirstOrDefault(x => x.rewardType == rewardType);
        //        return entry != null ? (entry.mantissa, entry.exponent) : (0, 0);
        //    }

        //    public void AddPendingReward(RewardTypes rewardType, (double mantissa, int exponent) amount)
        //    {
        //        if (amount.mantissa <= 0)
        //        {
        //            Debug.LogWarning($"[PendingRewards] Attempted to add invalid amount: {amount} for {rewardType}");
        //            return;
        //        }

        //        // Find existing entry
        //        var existingEntry = pendingRewards.FirstOrDefault(x => x.rewardType == rewardType);

        //        if (existingEntry != null)
        //        {
        //            // Update existing entry - ACCUMULATE the rewards instead of overwriting
        //            var existingAmount = new MantissaExponent(existingEntry.mantissa, existingEntry.exponent);
        //            var newAmount = new MantissaExponent(amount.mantissa, amount.exponent);
        //            var totalAmount = existingAmount.Add(newAmount);

        //            existingEntry.mantissa = totalAmount.Mantissa;
        //            existingEntry.exponent = totalAmount.Exponent;

        //            Debug.Log($"[PendingRewards] Updated {rewardType}: {existingAmount} + {newAmount} = {totalAmount}");
        //        }
        //        else
        //        {
        //            // Add new entry
        //            var newEntry = new PendingRewardEntry(rewardType, amount.mantissa, amount.exponent);
        //            pendingRewards.Add(newEntry);

        //            Debug.Log($"[PendingRewards] Added new {rewardType}: {amount}");
        //        }

        //        SaveManager.Instance.SaveAsync();

        //        string saveData = JsonConvert.SerializeObject(SaveManager.Instance.SaveData.pendingRewardsSaveData);

        //        Debug.LogError($"[Data] [After Processing Rewards] [Save String]: {saveData}");
        //    }

        //    // Overload for convenience - accepts double and converts to MantissaExponent
        //    public void AddPendingReward(RewardTypes rewardType, double amount)
        //    {
        //        var totalAmount = new MantissaExponent(amount, 0);
        //        AddPendingReward(rewardType, (totalAmount.Mantissa, totalAmount.Exponent));
        //    }

        //    // Overload for convenience - accepts long and converts to MantissaExponent
        //    public void AddPendingReward(RewardTypes rewardType, long amount)
        //    {
        //        var totalAmount = new MantissaExponent(amount, 0);
        //        AddPendingReward(rewardType, (totalAmount.Mantissa, totalAmount.Exponent));
        //    }

        //    public void RemovePendingReward(RewardTypes rewardType)
        //    {
        //        var entryToRemove = pendingRewards.FirstOrDefault(x => x.rewardType == rewardType);
        //        if (entryToRemove != null)
        //        {
        //            Debug.Log($"[PendingRewards] Removed pending reward: {rewardType} (amount: {entryToRemove.mantissa}, {entryToRemove.exponent})");
        //            pendingRewards.Remove(entryToRemove);
        //        }
        //    }

        public void ClearAllPendingRewards()
        {
            Debug.Log($"[PendingRewards] Cleared {punyaToAdd.Count} pending reward types");
            punyaToAdd.Clear();
        }

        //    public bool HasPendingRewards()
        //    {
        //        return pendingRewards.Count > 0;
        //    }

        //    public bool HasPendingRewardOfType(RewardTypes rewardType)
        //    {
        //        var entry = pendingRewards.FirstOrDefault(x => x.rewardType == rewardType);
        //        return entry != null && entry.mantissa > 0;
        //    }
        //}

        //public enum RewardTypes
        //{
        //    Punya
        //}
    }
}