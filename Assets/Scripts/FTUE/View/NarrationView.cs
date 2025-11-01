using System;
using System.Collections;
using System.Text;
using Nukebox.Games.CustomYieldInstructions;
using TMPro;
using UnityEngine;

namespace Nukebox.Games.FTUE.View
{
    public class NarrationView : MonoBehaviour
    {
        #region Variables
        public TextMeshProUGUI dialogueText;
        public AudioSource audioSource;
        private Coroutine typewriterCoroutine;
        #endregion

        #region Methods
        public void SetDialogue(string text, AudioClip clip)
        {
            if (typewriterCoroutine != null)
            {
                StopCoroutine(typewriterCoroutine);
            }

            dialogueText.text = "";
            typewriterCoroutine = StartCoroutine(TypewriterEffect(text, clip));
        }

        private IEnumerator TypewriterEffect(string text, AudioClip clip)
        {
            dialogueText.text = ""; // Clear text

            // Play audio if provided
            if (clip != null && audioSource != null)
            {
                audioSource.clip = clip;
                audioSource.Play();
            }

            // Pre-split to avoid doing it during animation
            string[] words = text.Split(' ');
            string currentText = "";

            for (int i = 0; i < words.Length; i++)
            {
                // Add word and space
                currentText += words[i] + " ";
                dialogueText.text = currentText;

                // Determine pause length based on punctuation
                float delay = 0.05f; // Default delay

                char lastChar = words[i].Length > 0 ? words[i][words[i].Length - 1] : ' ';
                switch (lastChar)
                {
                    case ',':
                        delay = UnityEngine.Random.Range(1.0f, 1.5f);
                        break;
                    case '.':
                    case '!':
                    case '?':
                        delay = UnityEngine.Random.Range(1.5f, 2.0f);
                        break;
                }

                yield return YieldInstructionPool.WaitForSecondsPooled(delay);
            }

            // Ensure complete text is displayed
            dialogueText.text = text;
        }

        public void SkipDialogue()
        {
            if (typewriterCoroutine != null)
            {
                StopCoroutine(typewriterCoroutine);
            }

            if (audioSource.isPlaying)
            {
                audioSource.Stop();
            }

            dialogueText.text = "";
        }

        public void ClearDialogue()
        {
            dialogueText.text = "";
        }

        internal void Show()
        {
            gameObject.SetActive(true);
        }

        internal void Hide()
        {
            gameObject.SetActive(false);
        }
        #endregion
    }
}
