using System.Collections.Generic;
using Nukebox.Games.API.Core.Interfaces;
using UnityEngine;

namespace Nukebox.Games.API.Configuration.ScriptableObjects
{
    [CreateAssetMenu(fileName = "ApiConfig", menuName = "SevaId/API Configuration")]
    public class ApiConfiguration : ScriptableObject, IApiConfig
    {
        [Header("Base Configuration")]
        [SerializeField] private string baseUrl = "https://your-api-base-url.com";
        [SerializeField] private float requestTimeout = 30f;
        [SerializeField] private int maxRetryAttempts = 3;

        [Header("Default Headers")]
        [SerializeField] private string gameId = "SMM";
        [SerializeField] private string country = "INDIA";
        [SerializeField] private string city = "BANGALORE";
        [SerializeField] private string appVersion = "1.4.2";

        public string BaseUrl => baseUrl;
        public float RequestTimeout => requestTimeout;
        public int MaxRetryAttempts => maxRetryAttempts;

        public Dictionary<string, string> DefaultHeaders => new Dictionary<string, string>
        {
            ["Accept-Language"] = "EN",
            ["COUNTRY"] = country,
            ["CITY"] = city,
            ["APP_VERSION"] = appVersion,
            ["DEVICE_ID"] = SystemInfo.deviceUniqueIdentifier,
            ["DEVICE_TYPE"] = Application.platform == RuntimePlatform.Android ? "ANDROID" : "IOS",
            ["GAME_ID"] = gameId,
            ["Content-Type"] = "application/json"
        };
    }
}
