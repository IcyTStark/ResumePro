using System;
using UnityEngine;

[Serializable]
public class SoundVariation
{
    public string baseClipName;
    public AudioClip[] variations = new AudioClip[0];
    [Range(0.5f, 1.5f)] public float minPitch = 0.9f;
    [Range(0.5f, 1.5f)] public float maxPitch = 1.1f;
}