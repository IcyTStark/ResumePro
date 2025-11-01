using UnityEngine;

namespace Nukebox.Games.FTUE.Model
{
    public class FTUEModel
    {
        #region Variables
        private const string FTUE_STEP_KEY = "FTUE_Step";
        #endregion

        #region Methods
        public int GetSavedProgress()
        {
            return PlayerPrefs.GetInt(FTUE_STEP_KEY, 0);
        }

        public void SaveProgress(int stepIndex)
        {
            PlayerPrefs.SetInt(FTUE_STEP_KEY, stepIndex);
            PlayerPrefs.Save();
        }

        public void MarkComplete()
        {
            SaveProgress(int.MaxValue); // Mark FTUE as completed
        }

        public void ResetProgress()
        {
            PlayerPrefs.DeleteKey(FTUE_STEP_KEY);
            PlayerPrefs.Save();
        }
        #endregion
    }
}
