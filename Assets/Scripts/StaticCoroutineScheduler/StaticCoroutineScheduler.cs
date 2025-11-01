using System;
using System.Collections;
using Nukebox.Games.CustomYieldInstructions;
using UnityEngine;

namespace Nukebox.Games.StaticCoroutineScheduler
{
    public class StaticCoroutineScheduler :  MonoBehaviour
    {
        #region Variables
        private static StaticCoroutineScheduler _instance;

        private static StaticCoroutineScheduler Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject obj = new GameObject("StaticCoroutineScheduler");
                    _instance = obj.AddComponent<StaticCoroutineScheduler>();
                    DontDestroyOnLoad(obj);
                }
                return _instance;
            }
        }
        #endregion

        #region Methods
        public static Coroutine Start(IEnumerator coroutine)
        {
            return Instance.StartCoroutine(coroutine);
        }

        public static void Stop(Coroutine coroutine)
        {
            if (coroutine != null)
                Instance.StopCoroutine(coroutine);
        }

        public static void StopAll()
        {
            Instance.StopAllCoroutines();
        }

        public static Coroutine Schedule(Action action, float delay)
        {
            return Instance.StartCoroutine(ScheduleRoutine(action, delay));
        }

        public static Coroutine ScheduleRepeat(Action action, float interval, int repeatCount = -1)
        {
            return Instance.StartCoroutine(ScheduleRepeatRoutine(action, interval, repeatCount));
        }

        public static bool IsRunning(Coroutine coroutine)
        {
            return coroutine != null;
        }

        private static IEnumerator ScheduleRoutine(Action action, float delay)
        {
            yield return YieldInstructionPool.WaitForSecondsPooled(delay);
            action?.Invoke();
        }

        private static IEnumerator ScheduleRepeatRoutine(Action action, float interval, int repeatCount)
        {
            int count = 0;
            while (repeatCount == -1 || count < repeatCount)
            {
                yield return YieldInstructionPool.WaitForSecondsPooled(interval);
                action?.Invoke();
                count++;
            }
        }
        #endregion
    }
}
