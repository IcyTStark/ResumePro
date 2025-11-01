using System;
using UnityEngine;

[Serializable]
public class AudioCategory
{
    public string name;
    [Range(0f, 1f)] public float volume = 1f;
    public AudioClip[] clips = new AudioClip[0];
    public string mixerParameter; // For advanced mixer control
}
