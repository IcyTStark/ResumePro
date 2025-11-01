using System;
using System.Collections.Generic;
using System.IO;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;

namespace Nukebox.Games.Core
{
    public class FTUEProgressTracker
    {       

        #region Methods
        // Save progress for a sequence at a specific step
        public void SaveStepProgress(string sequenceId, int stepIndex)
        {
            SaveSystemHelper.FTUEProgressDataHandler.Data.SetSequenceProgress(sequenceId, stepIndex);
            SaveProgress();
        }

        // Mark a sequence as completed
        public void MarkSequenceCompleted(string sequenceId)
        {
            SaveSystemHelper.FTUEProgressDataHandler.Data.MarkSequenceCompleted(sequenceId);
            SaveProgress();
        }

        // Check if a sequence is completed
        public bool IsSequenceCompleted(string sequenceId)
        {
            return SaveSystemHelper.FTUEProgressDataHandler.Data.IsSequenceCompleted(sequenceId);
        }

        // Save action progress
        public void SaveActionProgress(string sequenceId, string stepId, int actionIndex)
        {
            SaveSystemHelper.FTUEProgressDataHandler.Data.MarkActionCompleted(sequenceId, stepId, actionIndex);
            SaveProgress();
        }

        // Check if action is completed
        public bool IsActionCompleted(string sequenceId, string stepId, int actionIndex)
        {
            return SaveSystemHelper.FTUEProgressDataHandler.Data.IsActionCompleted(sequenceId, stepId, actionIndex);
        }

        // Get the progress for a sequence
        public int GetSequenceProgress(string sequenceId)
        {
            return SaveSystemHelper.FTUEProgressDataHandler.Data.GetSequenceProgress(sequenceId);
        }

        // Reset progress for a specific sequence or all sequences
        public void ResetProgress(string sequenceId = null)
        {
            if (string.IsNullOrEmpty(sequenceId))
            {
                SaveSystemHelper.FTUEProgressDataHandler.Data.ClearAllProgress();
            }
            else
            {
                SaveSystemHelper.FTUEProgressDataHandler.Data.ClearSequenceProgress(sequenceId);
            }
            SaveProgress();
        }

        // Save progress to JSON file
        private void SaveProgress()
        {
            SaveSystemHelper.FTUEProgressDataHandler.MarkAsDirty();
        }
        #endregion
    }   
}
