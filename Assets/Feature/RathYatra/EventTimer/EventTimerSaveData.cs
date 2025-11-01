using System;

namespace Nukebox.Games.EventSystem.Time
{
    /// <summary>
    /// Save data for event timer
    /// </summary>
    [Serializable]
    public class EventTimerSaveData
    {
        public bool hasUserStarted;
        public long userStartTimeBinary;
        public bool isForceCompleted;
    }
}
