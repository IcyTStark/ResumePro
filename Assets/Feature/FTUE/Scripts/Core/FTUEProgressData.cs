using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Nukebox.Games.Core
{
    [Serializable]
    public class FTUEProgressData
    {
        [SerializeField]
        [JsonProperty]
        public Dictionary<string, int> sequenceProgress = new Dictionary<string, int>();

        [SerializeField]
        [JsonProperty]
        public List<string> completedSequences = new List<string>();

        [SerializeField]
        [JsonProperty]
        public Dictionary<string, bool> actionProgress = new Dictionary<string, bool>();

        // Constructor
        public FTUEProgressData()
        {
            sequenceProgress = new Dictionary<string, int>();
            completedSequences = new List<string>();
            actionProgress = new Dictionary<string, bool>();
        }

        // Helper method to check if sequence is completed
        public bool IsSequenceCompleted(string sequenceId)
        {
            return completedSequences.Contains(sequenceId);
        }

        // Helper method to mark sequence as completed
        public void MarkSequenceCompleted(string sequenceId)
        {
            if (!completedSequences.Contains(sequenceId))
            {
                completedSequences.Add(sequenceId);
            }
        }

        // Helper method to get sequence progress
        public int GetSequenceProgress(string sequenceId)
        {
            return sequenceProgress.TryGetValue(sequenceId, out int progress) ? progress : 0;
        }

        // Helper method to set sequence progress
        public void SetSequenceProgress(string sequenceId, int stepIndex)
        {
            sequenceProgress[sequenceId] = stepIndex;
        }

        // Helper method to check if action is completed
        public bool IsActionCompleted(string sequenceId, string stepId, int actionIndex)
        {
            string key = $"FTUE_ACTION_{sequenceId}_{stepId}_{actionIndex}";
            return actionProgress.TryGetValue(key, out bool completed) && completed;
        }

        // Helper method to mark action as completed
        public void MarkActionCompleted(string sequenceId, string stepId, int actionIndex)
        {
            string key = $"FTUE_ACTION_{sequenceId}_{stepId}_{actionIndex}";
            actionProgress[key] = true;
        }

        // Clear progress for specific sequence
        public void ClearSequenceProgress(string sequenceId)
        {
            sequenceProgress.Remove(sequenceId);
            completedSequences.Remove(sequenceId);

            // Remove all actions for this sequence
            var keysToRemove = new List<string>();
            foreach (var key in actionProgress.Keys)
            {
                if (key.StartsWith($"FTUE_ACTION_{sequenceId}_"))
                {
                    keysToRemove.Add(key);
                }
            }

            foreach (var key in keysToRemove)
            {
                actionProgress.Remove(key);
            }
        }

        // Clear all progress
        public void ClearAllProgress()
        {
            sequenceProgress.Clear();
            completedSequences.Clear();
            actionProgress.Clear();
        }
    }

}
