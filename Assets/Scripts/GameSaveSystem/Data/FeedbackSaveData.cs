using System;

[System.Serializable]
public class FeedbackSaveData
{
    [Newtonsoft.Json.JsonProperty]
    public bool isMusicOn = true;

    [Newtonsoft.Json.JsonProperty]
    public bool isSFXOn = true;

    [Newtonsoft.Json.JsonProperty]
    public bool isHapticOn = true;

    public FeedbackSaveData()
    {
        // Initialize with sensible defaults
        isMusicOn = true;
        isSFXOn = true;
        isHapticOn = true;
    }
}