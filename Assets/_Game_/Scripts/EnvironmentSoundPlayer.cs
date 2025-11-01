using UnityEngine;

using Utils.ServiceLocator;

using NaughtyAttributes;

public class EnvironmentSoundPlayer : MonoBehaviour
{
    [SerializeField] private AudioClip ambientMusicClip;

    [SerializeField] [ReadOnly] private FeedbackManager feedbackManager;

    private void Awake()
    {
        feedbackManager = ServiceLocator.GetService<FeedbackManager>();
    }

    private void Start()
    {
        PlayAmbientMusic();
    }

    private void PlayAmbientMusic()
    {
        feedbackManager.PlayMusic(ambientMusicClip);
    }
}
