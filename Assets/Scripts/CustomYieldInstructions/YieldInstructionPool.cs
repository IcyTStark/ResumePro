using System;
using System.Collections;
using System.Collections.Generic;

namespace Nukebox.Games.CustomYieldInstructions
{
    public static class YieldInstructionPool
    {
        #region Variables
        private static readonly Stack<WaitForSecondsPooled> pooledWaits = new();
        private static readonly Stack<WaitForSecondsRealtimePooled> pooledRealtimeWaits = new();
        private static readonly Stack<WaitUntilPooled> pooledWaitUntils = new();
        #endregion

        #region Methods
        public static IEnumerator WaitForSecondsPooled(float seconds)
        {
            var pooled = Get(seconds);
            yield return pooled;
            Return(pooled);
        }

        public static IEnumerator WaitForSecondsRealtimePooled(float seconds)
        {
            var pooled = GetRealtime(seconds);
            yield return pooled;
            Return(pooled);
        }

        public static IEnumerator WaitUntilPooled(Func<bool> predicate)
        {
            var pooled = GetWaitUntil(predicate);
            yield return pooled;
            Return(pooled);
        }

        private static WaitForSecondsPooled Get(float seconds)
        {
            WaitForSecondsPooled wait;
            if (pooledWaits.Count > 0)
            {
                wait = pooledWaits.Pop();
            }
            else
            {
                wait = new WaitForSecondsPooled();
            }

            wait.Init(seconds);
            return wait;
        }

        private static void Return(WaitForSecondsPooled wait)
        {
            pooledWaits.Push(wait);
        }

        private static WaitForSecondsRealtimePooled GetRealtime(float seconds)
        {
            var wait = pooledRealtimeWaits.Count > 0 ? pooledRealtimeWaits.Pop() : new WaitForSecondsRealtimePooled();
            wait.Init(seconds);
            return wait;
        }

        private static void Return(WaitForSecondsRealtimePooled wait)
        {
            pooledRealtimeWaits.Push(wait);
        }

        private static WaitUntilPooled GetWaitUntil(Func<bool> predicate)
        {
            var wait = pooledWaitUntils.Count > 0 ? pooledWaitUntils.Pop() : new WaitUntilPooled();
            wait.Init(predicate);
            return wait;
        }

        private static void Return(WaitUntilPooled wait)
        {
            pooledWaitUntils.Push(wait);
        }
        #endregion
    }
}
