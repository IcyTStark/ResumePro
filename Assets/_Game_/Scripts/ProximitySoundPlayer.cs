using System;
using UnityEngine;

using Utils.ServiceLocator;
using Utils.Signals;

public class ProximitySoundPlayer : MonoBehaviour
{
    [SerializeField] private string audioClipName;
    [SerializeField] private bool shouldLoop;
    [SerializeField] private AudioPriority audioPriority = AudioPriority.Medium;

    [SerializeField] private Sound3DSettingConfig sound3DSettingConfig;

    [SerializeField] private bool shouldAttachToGameObject;
    [SerializeField] private bool dontPlayOnStart;
    private AudioSource audioSource;
    private AudioSource proximityAudioSource;
    private ISignalManager signalManager;
    public string AudioClipName => audioClipName;
    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
        signalManager?.AddListener<OnSFXMuteToggled>(OnSFXToggle);
    }

    private void OnDestroy()
    {
        signalManager?.RemoveListener<OnSFXMuteToggled>(OnSFXToggle);
    }

    private void OnSFXToggle(OnSFXMuteToggled toggled)
    {
        if (audioSource)
            audioSource.mute = !toggled.toggleValue;
    }

    private void OnEnable()
    {
        if (!dontPlayOnStart)
            StartProximitySound();
    }

    [NaughtyAttributes.Button]
    public void StartProximitySound()
    {
        if (audioSource)
            audioSource.mute = false;

        var feedbackManager = ServiceLocator.GetService<FeedbackManager>();

        if (!feedbackManager.IsSFXOn())
            return;

        proximityAudioSource = feedbackManager.PlaySpatialSound(audioClipName,
            transform.position,
            sound3DSettingConfig,
            shouldAttachToGameObject ?
            this.gameObject : null,
            shouldLoop,
            audioPriority);
    }

    [NaughtyAttributes.Button]
    public void StopAndRemoveSpatialSound()
    {
        if (proximityAudioSource != null)
        {
            var feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            feedbackManager.StopAndRemoveSpatialSound(proximityAudioSource);
        }
    }

    private void OnDisable()
    {
        audioSource ??= gameObject.GetComponentInChildren<AudioSource>();
        if (audioSource)
            audioSource.mute=true;
    }
}