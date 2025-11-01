using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;

[Serializable]
public class GameData
{
    [Header("Player Progress")]
    [JsonProperty]
    public int divinityLevel = 0;

    [JsonProperty]
    public double timeSpentInGame = 0.0;

    [Header("Purchase Data")]
    [JsonProperty]
    public int totalPurchaseDone = 0;

    [Header("Game Info")]
    [JsonProperty]
    public string gameVersion = "";

    [Header("Session Data")]
    [JsonProperty]
    public string lastSessionStart = "";

    [JsonProperty]
    public int totalSessions = 0;

    [JsonProperty]
    public int saveFileVersion = 0;

	[JsonProperty] public SevaIdData SevaIdData = new SevaIdData();

    [JsonProperty] public SerializableDictionary<string, int> miracleStateData = new SerializableDictionary<string, int>();

    public GameData()
    {
        divinityLevel = 0;
        timeSpentInGame = 0;
        saveFileVersion = 0;
		SevaIdData = new SevaIdData(); // ensure instance exists
        miracleStateData = new SerializableDictionary<string, int>();
    }

    // Helper methods
    public int GetMiracleValue(string key, int defaultValue = 0)
    {
        return miracleStateData.TryGetValue(key, out int value) ? value : defaultValue;
    }

    public void SetMiracleValue(string key, int value)
    {
        miracleStateData.Set(key, value);
        SaveSystemHelper.GameData.MarkAsDirty();
    }

    public bool HasMiracleKey(string key) => miracleStateData.ContainsKey(key);
}

[Serializable]
public class SevaIdData
{
    public string SevaID;
    public string AccessToken;
    public string RefreshToken;
    public string NBID;
    public string PlayerName;
    public bool IsSevaIdCreated;
    public string MobileNumber;
    public bool WhatsAppUpdates;
    public string PlayFabId;
}

[Serializable]
public class SerializableDictionary<TKey, TValue> : ISerializationCallbackReceiver
{
    [SerializeField] private List<TKey> keys = new List<TKey>();
    [SerializeField] private List<TValue> values = new List<TValue>();

    private Dictionary<TKey, TValue> dictionary = new Dictionary<TKey, TValue>();

    public Dictionary<TKey, TValue> Dictionary => dictionary;

    public void OnBeforeSerialize()
    {
        keys.Clear();
        values.Clear();
        foreach (var kvp in dictionary)
        {
            keys.Add(kvp.Key);
            values.Add(kvp.Value);
        }
    }

    public void OnAfterDeserialize()
    {
        dictionary.Clear();
        int count = Math.Min(keys.Count, values.Count);
        for (int i = 0; i < count; i++)
        {
            if (!dictionary.ContainsKey(keys[i]))
                dictionary.Add(keys[i], values[i]);
        }
    }

    // Helper Methods
    public bool ContainsKey(TKey key) => dictionary.ContainsKey(key);
    public bool TryGetValue(TKey key, out TValue value) => dictionary.TryGetValue(key, out value);
    public void Set(TKey key, TValue value) => dictionary[key] = value;
    public void Remove(TKey key) => dictionary.Remove(key);
    public void Clear() => dictionary.Clear();
    public int Count => dictionary.Count;
    public TValue this[TKey key] { get => dictionary[key]; set => dictionary[key] = value; }
}

