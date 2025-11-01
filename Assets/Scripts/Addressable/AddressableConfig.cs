using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "AddressableConfig", menuName = "Addressables/Config")]
public class AddressableConfig : ScriptableObject
{
    [Header("Mode Configuration")]
    public bool useRemoteMode = false;
    public bool autoInitialize = true;
    public bool logVerbose = true;

    [Header("Remote Settings")]
    public string catalogBaseUrl = "https://your-bucket.s3.amazonaws.com";
    public float requestTimeout = 30f;

    [Header("Critical Assets")]
    public List<string> criticalLabels = new List<string> { "CoreUI", "GameplayCore", "Audio" };

    [Header("Feature Assets")]
    public List<string> featureLabels = new List<string> { "Level1", "Level2", "Characters", "Skins" };

    [Header("Version Settings")]
    public string versionKey = "addressable_version";
    public string fallbackVersion = "1.0.0";
    public float versionCheckTimeout = 10f;

    [Header("Download Settings")]
    public int maxConcurrentOperations = 10;
    public float progressUpdateInterval = 0.1f;
}