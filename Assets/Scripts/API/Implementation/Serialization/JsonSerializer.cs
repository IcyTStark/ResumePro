using System;
using Nukebox.Games.API.Core.Interfaces;
using UnityEngine;

namespace Nukebox.Games.API.Implementation.Serialization
{
    public class JsonSerializer : ISerializer
    {
        public string Serialize<T>(T obj)
        {
            try
            {
                return Newtonsoft.Json.JsonConvert.SerializeObject(obj);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Serialization failed: {ex.Message}");
                throw;
            }
        }

        public T Deserialize<T>(string json)
        {
            try
            {
                return Newtonsoft.Json.JsonConvert.DeserializeObject<T>(json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Deserialization failed: {ex.Message}. JSON: {json}");
                throw;
            }
        }
    }
}
