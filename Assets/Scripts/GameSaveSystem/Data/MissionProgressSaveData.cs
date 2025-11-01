using System;
using System.Collections.Generic;
using Newtonsoft.Json;

[Serializable]
public class MissionProgressSaveData
{
    [JsonProperty]
    public Dictionary<string, float> missionProgress = new Dictionary<string, float>();

    [JsonProperty]
    public Dictionary<string, bool> missionClaimStatus = new Dictionary<string, bool>();

    public MissionProgressSaveData()
    {
        missionProgress = new Dictionary<string, float>();
        missionClaimStatus = new Dictionary<string, bool>();
    }
}