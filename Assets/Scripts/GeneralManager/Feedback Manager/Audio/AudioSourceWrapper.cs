using UnityEngine;
using UnityEngine.Audio;

namespace gamedev.AudioManager
{
    public class AudioSourceWrapper : IAudioService
    {
        private AudioSource audioSource;

        public AudioSourceWrapper(AudioSource source)
        {
            audioSource = source;
        }

        public void Play(AudioClip clip)
        {
            if (clip == null) return;
            audioSource.clip = clip;
            audioSource.Play();
        }

        public void PlayOneShot(AudioClip clip, float volume = 0.4f)
        {
            if (clip == null) return;

            audioSource.PlayOneShot(clip, volume);
        }

        public void Stop()
        {
            audioSource.clip = null;
            audioSource.Stop();
        }

        public void Pause() => audioSource.Pause();

        public void Resume()
        {
           audioSource.Play();
        }

        public void SetVolume(float volume) => audioSource.volume = volume;
        public bool IsPlaying => audioSource.isPlaying;

        public AudioClip CurrentClip => audioSource.clip;
        public float Volume => audioSource.volume;
        public GameObject GameObjectReference => audioSource?.gameObject;

        public AudioSource GetAudioSource()
        {
            return audioSource;
        }
    }
}
