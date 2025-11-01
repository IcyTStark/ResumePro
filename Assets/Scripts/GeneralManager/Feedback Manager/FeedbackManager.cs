using UnityEngine;

using Utils.ServiceLocator;
using Utils.Signals;
using System;
using Nukebox.Games.GameSaveSystem.Data;

public class FeedbackManager : Singleton<FeedbackManager>
{
    [Header("Save Data: ")]
    [SerializeField] private FeedbackSaveData feedbackSaveData;

    [Header("Dependencies: ")]
    [SerializeField] private Transform audioHolder;

    private ISignalManager signalManager;

    [Header("Audio Settings: ")]
    [SerializeField] private AudioSettings audioSettings;
    private AudioManager audioManager;
    public AudioManager AudioManager=>audioManager;

    [Header("Haptic Settings: ")]
    private HapticsManager hapticsManager;

    protected override void Awake()
    {
        base.Awake();
        ServiceLocator.RegisterService(this);

        audioManager ??= new AudioManager(audioSettings);
        //hapticsManager ??= new HapticsManager();

        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    public void OnEnable()
    {
        signalManager.AddListener<OnDataLoadedSignal>(OnDataLoaded);
    }

    public void OnDisable()
    {
        signalManager.RemoveListener<OnDataLoadedSignal>(OnDataLoaded);
    }

    #region Audio Calls
    public bool IsMusicOn() => feedbackSaveData?.isMusicOn ?? true;

    public bool IsSFXOn() => feedbackSaveData?.isSFXOn ?? true;

    public void PlayMusic(AudioClip clip)
    {
        if (IsMusicOn())
        {
            audioManager.PlayMusic(clip);
        }
    }

    public void PlayAarthi(AudioClip clip, bool fadeIn = false, float fadeDuration = 1.0f)
    {
        if (IsMusicOn())
        {
            audioManager.PlayAarthi(clip, fadeIn, fadeDuration);
        }
    }

    public void StopAarthi(float fadeDuration = 1.0f)
    {
        audioManager.StopAarthi(fadeDuration);
    }

    // Add a new method for immediate stop if needed
    public void StopAarthiImmediate()
    {
        audioManager.StopAarthi(0f);
    }


    public AudioSource PlaySpatialSound(string clipName, Vector3 position, Sound3DSettingConfig sound3DSettingConfig, GameObject attachTo = null, bool shouldAudioLoop = false, AudioPriority priority = AudioPriority.Medium)
    {
        var audioSource = audioManager.SetupSpacialSoundSettings(clipName, position, sound3DSettingConfig, attachTo, shouldAudioLoop, priority);

        if(IsSFXOn())
        {
            if(audioSource == null)
            {
                Debug.LogError("[Audio] Audio Source null for setting up Spatial Audio. Returning without playing");
                return null;
            }
            audioManager.PlaySpacialMusic(audioSource);
        }
        return audioSource;
    }

    public void StopAndRemoveSpatialSound(AudioSource audioSource)
    {
        audioManager.StopAndRemoveSpatialSound(audioSource);
    }

    public void PlayAudioClip(string clipName, AudioPriority priority = AudioPriority.Medium)
    {
        if (IsSFXOn())
        {
            audioManager.PlayAudioClip(clipName, priority);
        }
    }

    public void PlayAudioClipOneShot(string clipName)
    {
        if (IsSFXOn())
        {
            audioManager.PlayAudioClipAtOneShot(clipName);
        }
    }

    public AudioClip GetSfxAudioClip(string clipName)
    {
        return audioManager.GetSfxAudioClip(clipName);
    }

    public void PlayUIButtonSound(bool isCloseButton = false)
    {
        if (IsSFXOn())
        {
            audioManager.PlayUIButtonSound(isCloseButton);
        }
    }

    public void PlayUISound(AudioClip clip,bool waitIfPlaying=false)
    {
        if (IsSFXOn())
        {
            audioManager.PlayUISound(clip, waitIfPlaying);
        }
    }

    internal void PlayVoiceover(AudioClip clipToPlay, GameObject subtitlePanel=null)
    {
        if (IsSFXOn())
        {
            audioManager.PlayVoiceover(clipToPlay, subtitlePanel);
        }
    }
    #endregion

    #region Toggle Feedbacks
    public void ToggleAarthi()
    {
        var templeBoosterManager = ServiceLocator.GetService<TempleBoosterManager>();

        if (templeBoosterManager)
        {
            var isAartiActive = templeBoosterManager.IsAartiActive();

            if (!isAartiActive)
                return;
        }

        if (feedbackSaveData.isMusicOn)
        {
            audioManager.ResumeAarthi();
        }
        else
        {
            audioManager.PauseAarthi();
        }
    }
    public void ToggleMusic()
    {
        ToggleSetting(ref feedbackSaveData.isMusicOn);

        if (feedbackSaveData.isMusicOn)
        {
            audioManager.ResumeMusic();
        }
        else
        {
            audioManager.PauseMusic();
        }
    }

    public void ToggleSFX()
    {
        ToggleSetting(ref feedbackSaveData.isSFXOn);

        if (feedbackSaveData.isSFXOn)
        {
            audioManager.ResumeSFX();
        }
        else
        {
            audioManager.PauseSFX();
        }

        signalManager?.SendSignal(new OnSFXMuteToggled { toggleValue = feedbackSaveData.isSFXOn });
    }

    public void ToggleHaptics()
    {
        ToggleSetting(ref feedbackSaveData.isHapticOn, true);

        hapticsManager.ToggleHaptic(feedbackSaveData.isHapticOn);
    }

    private void ToggleSetting(ref bool setting, bool isHaptics = false)
    {
        setting = !setting;

        Save();
    }
    #endregion

    #region Haptic Calls
    public bool IsHapticsOn() => feedbackSaveData?.isHapticOn ?? true;

    public void PlayHapticsFromPreset()
    {
        return;
        
    }
    #endregion

    #region Load and Save
    private void OnDataLoaded(OnDataLoadedSignal signal)
    {
        feedbackSaveData = SaveSystemHelper.Feedback.Data ?? new FeedbackSaveData();
    }

    public async void Save()
    {
        SaveSystemHelper.Feedback.Data = feedbackSaveData;
    }
    #endregion
}

public class OnSFXMuteToggled { public bool toggleValue; }