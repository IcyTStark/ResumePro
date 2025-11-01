using System.Text;
using Nukebox.Games.Analytics.Core;
using UnityEngine;

namespace Nukebox.Games.Analytics.Providers
{
    public class DebugAnalyticsProvider : IAnalyticsProvider
    {
        #region Variables
        public AnalyticsProviders GetProviderType
        {
            get => AnalyticsProviders.DebugOnly;
        }
        #endregion

        #region Contructor
        public DebugAnalyticsProvider()
        {

        }
        #endregion

        #region Methods
        public void Initialize()
        {
            Debug.Log("[Debug Analytics] Initialized");
        }

        public void LogEvent(string eventName)
        {
            Debug.Log($"[Debug Analytics] Event: {eventName}");
        }

        public void LogEvent(string eventName, AnalyticsParameter[] parameters)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"[Debug Analytics] Event: {eventName}");
            sb.AppendLine("Parameters:");

            foreach (var param in parameters)
            {
                sb.AppendLine($"  - {param.Name}: {param.Value} ({param.Value?.GetType().Name ?? "null"})");
            }

            Debug.Log(sb.ToString());
        }

        public void SetUserProperty(string name, string value)
        {
            Debug.Log($"[Debug Analytics] User Property: {name} = {value}");
        }

        public void SetUserId(string userId)
        {
            Debug.Log($"[Debug Analytics] User ID: {userId}");
        }
        #endregion
    }
}
