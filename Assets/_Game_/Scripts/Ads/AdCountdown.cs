using System;
using System.Collections;
using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games.Localization.Mono;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nukebox.Games.Ads
{
    public class AdCountdown : MonoBehaviour
    {
        #region Variables
        [SerializeField] private TextMeshProUGUI countdownText;
        [SerializeField] private float intervalSeconds = 1f;
        [SerializeField] private Animator animator;
        [SerializeField] private Slider progressSlider;

        private Action onCountdownComplete;
        private bool isPaused = false;
        private Coroutine countdownCoroutine;
        #endregion

        #region Public Methods
        /// <summary>
        /// Starts the countdown and sets the callback for when it's done.
        /// </summary>
        /// <param name="seconds">How many seconds to count down from.</param>
        /// <param name="onComplete">Callback to invoke when countdown ends.</param>
        public void StartCountdown(int seconds, Action onComplete)
        {
            if (countdownText == null)
            {
                Debug.LogError("Countdown Text is not assigned.");
                return;
            }

            // Stop any existing countdown
            if (countdownCoroutine != null)
            {
                StopCoroutine(countdownCoroutine);
            }

            onCountdownComplete = onComplete;
            isPaused = false;
            countdownCoroutine = StartCoroutine(CountdownCoroutine(seconds));
        }

        /// <summary>
        /// Pauses the countdown timer.
        /// </summary>
        public void PauseCountdown()
        {
            isPaused = true;
        }

        /// <summary>
        /// Resumes the countdown timer.
        /// </summary>
        public void ResumeCountdown()
        {
            isPaused = false;
        }

        /// <summary>
        /// Stops the countdown timer completely.
        /// </summary>
        public void StopCountdown()
        {
            if (countdownCoroutine != null)
            {
                StopCoroutine(countdownCoroutine);
                countdownCoroutine = null;
            }
            isPaused = false;
        }

        /// <summary>
        /// Checks if countdown is currently running.
        /// </summary>
        public bool IsCountdownRunning()
        {
            return countdownCoroutine != null;
        }

        /// <summary>
        /// Checks if countdown is currently paused.
        /// </summary>
        public bool IsCountdownPaused()
        {
            return isPaused;
        }
        #endregion

        #region Private Methods
        private IEnumerator CountdownCoroutine(int seconds)
        {
            for (int i = seconds; i > 0; i--)
            {
                countdownText.text = i.ToString();

                // Handle pause first
                if (isPaused)
                {
                    yield return new WaitUntil(() => !isPaused);
                }

                // Smooth slider animation over 1 second
                float startValue = (float)i / seconds;
                float endValue = (float)(i - 1) / seconds;

                float elapsedTime = 0f;
                while (elapsedTime < 1f)
                {
                    elapsedTime += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsedTime);
                    progressSlider.value = Mathf.Lerp(startValue, endValue, t);
                    yield return null;
                }

                progressSlider.value = endValue; // Ensure final value
            }

            countdownCoroutine = null;
            onCountdownComplete?.Invoke();
            gameObject.SetActive(false);
        }

        private float GetCurrentPlayingClipLength()
        {
            if (animator.GetCurrentAnimatorClipInfo(0).Length > 0)
            {
                var clipInfo = animator.GetCurrentAnimatorClipInfo(0)[0];
                return clipInfo.clip.length;
            }
            return 0f;
        }
        #endregion
    }
}