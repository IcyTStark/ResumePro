using System;
using Newtonsoft.Json;
using UnityEngine;

[Serializable]
public class BoosterSaveData
{
    [Header("Aarti Booster")]
    [JsonProperty]
    public bool isAartiActive = false;

    [JsonProperty]
    public bool isAartiInCooldown = false;

    [JsonProperty]
    public float aartiRemainingActiveTime = 0f;

    [JsonProperty]
    public float aartiRemainingCooldownTime = 0f;

    [Header("VIP Darshan Booster")]
    [JsonProperty]
    public bool isVIPDarshanActive = false;

    [JsonProperty]
    public bool isVIPDarshanInCooldown = false;

    [JsonProperty]
    public float vipDarshanRemainingActiveTime = 0f;

    [JsonProperty]
    public float vipDarshanRemainingCooldownTime = 0f;

    [Header("Bhajan Booster")]
    [JsonProperty]
    public bool isBhajanActive = false;

    [JsonProperty]
    public bool isBhajanInCooldown = false;

    [JsonProperty]
    public float bhajanRemainingActiveTime = 0f;

    [JsonProperty]
    public float bhajanRemainingCooldownTime = 0f;

    [Header("Save Metadata")]
    [JsonProperty]
    public long saveTimestamp = 0;
}

//public class FacilitySaveData
//{
//    public int capacityLevel;
//    public float serveTimeLevel;
//    public int volunteerLevel;
//    public int specialItemLevel;
//}
