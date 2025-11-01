using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;
using System;
using System.Collections.Generic;

using NaughtyAttributes;

[Serializable]
public class WatchAdPopUpContent
{
    [Header("Pop Up Details: ")]
    [SerializeField] [ResizableTextArea] private string heading;
    [SerializeField] private string headingLoca;

    [SerializeField] [ResizableTextArea] private string description;
    [SerializeField] private string descriptionLoca;

    [SerializeField] private Sprite image;
    [SerializeField] private float timeInSeconds;

    [Header("Reward Details: ")]
    [SerializeField] private int reward;

    public string Heading => heading;
    public string HeadingLoca => headingLoca;

    public string DescriptionLoca => descriptionLoca;
    public string Description => description;

    public Sprite Image => image;

    public float TimeInSeconds => timeInSeconds;
    public int Reward => reward;

}