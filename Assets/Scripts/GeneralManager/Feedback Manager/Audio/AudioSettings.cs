using System;
using UnityEngine;
using UnityEngine.Audio;

[Serializable] 
public class AudioSettings
{
    [Header("Volume Settings")]
    [Range(0f, 1f)] public float masterVolume = 1f;
    [Range(0f, 1f)] public float musicVolume = 1f;
    [Range(0f, 1f)] public float sfxVolume = 1f;
    [Range(0f, 1f)] public float uiSoundVolume = 1f;
    [Range(0f, 1f)] public float voiceoverVolume = 1f; 
    [Range(0f, 1f)] public float aarthiVolume = 1f;

    public float crossfadeDuration = 1f;

    [Header("Audio Clips")]
    public AudioClip[] sfxClips = new AudioClip[] { };

    [Header("Audio Holder: ")]
    public Transform audioHolder;

    [Header("UI Sounds: ")]
    public AudioClip uiOpen;
    public AudioClip uiClose;

    [Header("BG Music: ")]
    public AudioClip bgMusic;

    public AudioClip[] aarthiClips;

    [Header("BG Music: ")]
    public AudioClip aarthiMusic;

    [Header("Audio Mixer (Optional)")]
    public AudioMixer audioMixer;
    public AudioMixerGroup musicMixerGroup;
    public AudioMixerGroup sfxMixerGroup;
    public AudioMixerGroup uiMixerGroup;
    public AudioMixerGroup voiceoverMixerGroup;
    public AudioMixerGroup proximityMixerGroup;
    public AudioMixerGroup aarthiMixerGroup;
    public string masterVolumeParam = "MasterVolume";
    public string musicVolumeParam = "MusicVolume";
    public string sfxVolumeParam = "SFXVolume";
    public string uiVolumeParam = "UIVolume";
    public string aarthiVolumeParam = "AarthiVolume";
    public string voiceoverVolumeParam = "VoiceoverVolume";

    [Header("3D Sound Settings")]
    public bool enableSpatialAudio = false;
    public float dopplerLevel = 1f;
    public float spread = 0;
    public float spatialBlend = 1.0f; // 0 = 2D, 1 = 3D
    public float minDistance = 1.0f;
    public float maxDistance = 50.0f;

    [Header("Categories")]
    public AudioCategory[] categories = new AudioCategory[0];

    [Header("Sound Variations")]
    public SoundVariation[] soundVariations = new SoundVariation[0];

    [Header("Priority System")]
    public int maxConcurrentSounds = 10;

    [Header("Debugging")]
    public LogLevel logLevel = LogLevel.Warnings;
}
