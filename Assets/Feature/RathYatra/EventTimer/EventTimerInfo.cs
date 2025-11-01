using System;

namespace Nukebox.Games.EventSystem.Time
{
    /// <summary>
    /// Complete timer information for debugging and display
    /// </summary>
    public struct EventTimerInfo
    {
        public DateTime GlobalStartTime;
        public DateTime GlobalEndTime;
        public DateTime UserStartTime;
        public DateTime UserEndTime;
        public bool IsGlobalActive;
        public bool IsUserActive;
        public bool HasUserStarted;
        public TimeSpan GlobalTimeRemaining;
        public TimeSpan UserTimeRemaining;
        public TimeSpan EffectiveTimeRemaining;
        public bool IsExpired;
        public DateTime CurrentISTTime;

        public override string ToString()
        {
            return $"Global: {IsGlobalActive} ({GlobalTimeRemaining}), User: {IsUserActive} ({UserTimeRemaining}), Effective: {EffectiveTimeRemaining}, Expired: {IsExpired}";
        }
    }
}
