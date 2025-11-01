using System;
using System.Collections.Generic;
using Nukebox.Games.API.Core.Interfaces;
using UnityEngine;

namespace Nukebox.Games.API.Configuration.ScriptableObjects
{
    public class DynamicApiConfiguration : IApiConfig
    {
        private readonly EnvironmentConfiguration envConfig;

        public DynamicApiConfiguration(EnvironmentConfiguration envConfig)
        {
            this.envConfig = envConfig ?? throw new ArgumentNullException(nameof(envConfig));
        }

        public string BaseUrl => envConfig.GetBaseUrl();
        public float RequestTimeout => envConfig.GetRequestTimeout();
        public int MaxRetryAttempts => envConfig.GetMaxRetryAttempts();

        public Dictionary<string, string> DefaultHeaders => new Dictionary<string, string>
        {
            ["Accept-Language"] = "EN",
            ["COUNTRY"] = "INDIA",
            ["CITY"] = "BANGALORE",
            ["APP_VERSION"] = Application.version,
            ["DEVICE_ID"] = SystemInfo.deviceUniqueIdentifier,
            ["DEVICE_TYPE"] = Application.platform == RuntimePlatform.Android ? "ANDROID" : "IOS",
            ["GAME_ID"] = "SMM",
            ["Content-Type"] = "application/json"
        };
    }
}
