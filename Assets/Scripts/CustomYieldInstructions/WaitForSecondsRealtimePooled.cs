using UnityEngine;

namespace Nukebox.Games.CustomYieldInstructions
{
    public class WaitForSecondsRealtimePooled : CustomYieldInstruction
    {
        #region Variables
        private float waitTime;
        private float startTime;
        #endregion

        #region Methods
        public void Init(float seconds)
        {
            waitTime = seconds;
            startTime = Time.realtimeSinceStartup;
        }

        public override bool keepWaiting => Time.realtimeSinceStartup - startTime < waitTime;
        #endregion
    }
}
