using UnityEngine;
using UnityEngine.Audio;
using Utils.ServiceLocator;
using System.Collections;
using System.Collections.Generic;
using Nukebox.Games.CustomYieldInstructions;

namespace Nukebox.Games.Aarathi
{
    public class AarthiMusicController : AartiEffectHandler
    {
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioClip[] aarthiClips;

        [Header("Fade Settings")]
        [SerializeField] private float fadeInDuration = 1.0f;
        [SerializeField] private float fadeOutDuration = 1.5f;
        [SerializeField] private float mixerFadeDuration = 0.5f;

        private FeedbackManager feedbackManager;
        private string[] groupsToMute = { "MusicVol", "UIVol", "VoiceVol", "ProximityVol" };

        public override void StartEffect()
        {
            feedbackManager ??= ServiceLocator.GetService<FeedbackManager>();

            // Start the smooth transition
            StartCoroutine(StartAarthiWithFade());
        }

        public override void EndEffect()
        {
            feedbackManager ??= ServiceLocator.GetService<FeedbackManager>();

            // End with smooth transition
            StartCoroutine(EndAarthiWithFade());
        }

        private IEnumerator StartAarthiWithFade()
        {
            // First, fade out other audio groups
            yield return StartCoroutine(FadeAudioGroups(-80f, mixerFadeDuration));

            var clip = aarthiClips[Random.Range(0, aarthiClips.Length)];
            // Then start Aarthi with fade-in
            feedbackManager.PlayAarthi(clip, fadeIn: true, fadeInDuration);
        }

        private IEnumerator EndAarthiWithFade()
        {
            // Fade out Aarthi audio
            feedbackManager.StopAarthi(fadeOutDuration);

            // Wait for Aarthi to fade out, then restore other audio
            yield return YieldInstructionPool.WaitForSecondsPooled(fadeOutDuration * 0.8f); // Start restoring a bit before Aarthi is fully faded
            
            // Fade other audio groups back in
            yield return StartCoroutine(FadeAudioGroups(0f, mixerFadeDuration));
        }

        private IEnumerator FadeAudioGroups(float targetVolume, float duration)
        {
            // Get current volumes
            Dictionary<string, float> currentVolumes = new Dictionary<string, float>();
            foreach (var param in groupsToMute)
            {
                mixer.GetFloat(param, out float currentVol);
                currentVolumes[param] = currentVol;
            }

            float time = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float t = time / duration;

                foreach (var param in groupsToMute)
                {
                    float newVolume = Mathf.Lerp(currentVolumes[param], targetVolume, t);
                    mixer.SetFloat(param, newVolume);
                }

                yield return null;
            }

            // Ensure final values are set
            foreach (var param in groupsToMute)
            {
                mixer.SetFloat(param, targetVolume);
            }
        }

        // Legacy methods for backwards compatibility (now with smooth transitions)
        public void OnAarthiStart()
        {
            StartCoroutine(FadeAudioGroups(-80f, mixerFadeDuration));
        }

        public void OnAarthiStop()
        {
            StartCoroutine(FadeAudioGroups(0f, mixerFadeDuration));
        }
    }
}