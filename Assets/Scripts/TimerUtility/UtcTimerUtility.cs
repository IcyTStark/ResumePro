using System;
using System.Collections;
using System.Timers;
using Nukebox.Games.CustomYieldInstructions;
using UnityEngine;

namespace Utils.Timer
{
    public class UtcTimerUtility : MonoBehaviour
    {
        #region Variables
        private DateTime _startTime;
        private DateTime _endTime;
        private Action<TimeSpan, float> _onTick;
        private Action _onTimerEnd;
        private Coroutine _timerCoroutine;

        private bool _shouldUpdateSmoothly = false;
        private bool _hasEnded = false;

        // Original duration and time tracking
        private float _originalTotalDuration;
        private float _adSkippedTime = 0f;

        // Getter for the important values that need to be saved
        public float OriginalTotalDuration => _originalTotalDuration;
        public float AdSkippedTime => _adSkippedTime;
        #endregion

        #region Methods
        /// <summary>
        /// Creates a new timer for standard use.
        /// </summary>
        public static UtcTimerUtility CreateTimer(DateTime endTime, Action<TimeSpan, float> onTick, Action onTimerEnd, DateTime? startTime = null, bool shouldUpdateSmoothly = false)
        {
            GameObject timerObject = new GameObject("UtcTimerUtility");
            UtcTimerUtility timerUtility = timerObject.AddComponent<UtcTimerUtility>();

            timerUtility._startTime = startTime ?? DateTime.UtcNow;
            timerUtility._endTime = endTime;
            timerUtility._onTick = onTick;
            timerUtility._onTimerEnd = onTimerEnd;
            timerUtility._shouldUpdateSmoothly = shouldUpdateSmoothly;
            timerUtility._hasEnded = false;

            // Store the original total duration in seconds
            timerUtility._originalTotalDuration = (float)(endTime - timerUtility._startTime).TotalSeconds;
            timerUtility._adSkippedTime = 0f;

            timerUtility._timerCoroutine = timerUtility.StartCoroutine(timerUtility.TimerCoroutine());

            return timerUtility;
        }

        /// <summary>
        /// Creates a timer with persisted state (use after game restart).
        /// </summary>
        public static UtcTimerUtility CreatePersistedTimer(DateTime endTime, Action<TimeSpan, float> onTick, Action onTimerEnd, DateTime startTime, float originalTotalDuration, float adSkippedTime, bool shouldUpdateSmoothly = false)
        {
            GameObject timerObject = new GameObject("UtcTimerUtility");
            UtcTimerUtility timerUtility = timerObject.AddComponent<UtcTimerUtility>();

            timerUtility._startTime = startTime;
            timerUtility._endTime = endTime;
            timerUtility._onTick = onTick;
            timerUtility._onTimerEnd = onTimerEnd;
            timerUtility._shouldUpdateSmoothly = shouldUpdateSmoothly;
            timerUtility._hasEnded = false;

            // Use the persisted values
            timerUtility._originalTotalDuration = originalTotalDuration;
            timerUtility._adSkippedTime = adSkippedTime;

            timerUtility._timerCoroutine = timerUtility.StartCoroutine(timerUtility.TimerCoroutine());

            return timerUtility;
        }

        private IEnumerator TimerCoroutine()
        {
            while (DateTime.UtcNow < _endTime)
            {
                DateTime currentTime = DateTime.UtcNow;
                TimeSpan remainingTime = _endTime - currentTime;

                // Calculate the progress
                float completionProgress = CalculateCompletionProgress(currentTime);

                // Invoke the tick action
                _onTick?.Invoke(remainingTime, completionProgress);

                if (_shouldUpdateSmoothly)
                {
                    yield return null;
                }
                else
                {
                    yield return YieldInstructionPool.WaitForSecondsPooled(1f);
                }
            }

            EndTimer();
        }

        private float CalculateCompletionProgress(DateTime currentTime)
        {
            float realTimeElapsed = (float)(currentTime - _startTime).TotalSeconds;

            float virtualTimeElapsed = realTimeElapsed + _adSkippedTime;

            float completionProgress = virtualTimeElapsed / _originalTotalDuration;

            return Mathf.Clamp01(completionProgress);
        }

        public void StopTimer()
        {
            if (_timerCoroutine != null)
            {
                StopCoroutine(_timerCoroutine);
                _timerCoroutine = null;
            }

            EndTimer();
        }

        private void EndTimer()
        {
            if (_hasEnded) return;

            _hasEnded = true;
            _onTimerEnd?.Invoke();
            Destroy(gameObject);
        }

        /// <summary>
        /// Increases the running timer by the given number of seconds.
        /// </summary>
        /// <param name="seconds">Seconds to add to the timer.</param>
        /// <returns>The new end time.</returns>
        public DateTime IncreaseTimer(float seconds)
        {
            if (_hasEnded) return _endTime;

            try
            {
                _endTime = _endTime.AddSeconds(seconds);
                _originalTotalDuration += seconds;

                return _endTime;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error in IncreaseTimer: {ex.Message}");
                return _endTime;
            }
        }

        /// <summary>
        /// Reduces the running timer by the given number of seconds. 
        /// Ensures timer doesn't go backward past current time.
        /// </summary>
        /// <param name="seconds">Seconds to subtract from the timer.</param>
        /// <returns>The new end time.</returns>
        public DateTime ReduceTimer(float seconds)
        {
            if (_hasEnded) return _endTime;

            try
            {
                DateTime currentTime = DateTime.UtcNow;
                TimeSpan remainingTime = _endTime - currentTime;
                float maxReduceSeconds = (float)remainingTime.TotalSeconds - 0.1f;

                if (seconds > maxReduceSeconds)
                {
                    seconds = maxReduceSeconds;
                }

                if (seconds <= 0)
                {
                    return _endTime;
                }

                _adSkippedTime += seconds;

                _endTime = _endTime.AddSeconds(-seconds);

                if (_endTime < DateTime.UtcNow)
                {
                    _endTime = DateTime.UtcNow.AddSeconds(0.5f); // Add a small buffer
                }

                // Force an update to show the new progress
                ForceProgressUpdate();

                return _endTime;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error in ReduceTimer: {ex.Message}");
                return _endTime;
            }
        }

        public void ForceProgressUpdate()
        {
            if (_hasEnded) return;

            try
            {
                DateTime currentTime = DateTime.UtcNow;
                TimeSpan remainingTime = _endTime - currentTime;

                float completionProgress = CalculateCompletionProgress(currentTime);

                // Invoke the tick action
                _onTick?.Invoke(remainingTime, completionProgress);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error in ForceProgressUpdate: {ex.Message}");
            }
        }
        #endregion
    }
}