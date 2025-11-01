using System;
using System.Collections.Generic;
using Nukebox.Games.Analytics.Providers;
using UnityEngine;

namespace Nukebox.Games.Analytics.Core
{
    public class AnalyticsManager :  MonoBehaviour
    {
        #region Variables
        private static AnalyticsManager _instance;
        public static AnalyticsManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("AnalyticsManager");
                    _instance = go.AddComponent<AnalyticsManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        private List<IAnalyticsProvider> _providers = new List<IAnalyticsProvider>();
        private bool addedDebugProvider = false;
        #endregion

        #region Methods
        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

#if UNITY_EDITOR || SANDBOX_BUILD
            _providers.Add(new DebugAnalyticsProvider());
#else
            // Add real providers for builds
            _providers.Add(new FirebaseAnalyticsProvider());
            _providers.Add(new SingularAnalyticsProvider());
            // _providers.Add(new GameAnalyticsProvider());  // Uncomment when implemented
            // _providers.Add(new AmplitudeProvider());      // Uncomment when implemented
#endif

            foreach (var provider in _providers)
            {
                provider.Initialize();
            }
        }

        public void LogEventForAllProviders(string eventName)
        {
            Debug.Log($"[Analytics] Logging event: {eventName}");
            foreach (var provider in _providers)
            {
                provider.LogEvent(eventName);
            }
        }

        public void LogEvent(string eventName, AnalyticsProviders providerType)
        {
            Debug.Log($"[Analytics] Logging event: {eventName} for provider : {providerType}");
#if UNITY_EDITOR || SANDBOX_BUILD
            IAnalyticsProvider debugProvider = GetAnalyticsProvider(AnalyticsProviders.DebugOnly);
            debugProvider.LogEvent(eventName);
            return;
#endif

            IAnalyticsProvider provider = GetAnalyticsProvider(providerType);

            if (provider != null)
            {
                provider.LogEvent(eventName);
            }
        }

        public void LogEventForAllProviders(string eventName, params AnalyticsParameter[] parameters)
        {
            Debug.Log($"[Analytics] Logging event with parameters: {eventName}");
            foreach (var provider in _providers)
            {
                provider.LogEvent(eventName, parameters);
            }
        }

        public void LogEvent(string eventName, AnalyticsProviders providerType, params AnalyticsParameter[] parameters)
        {
            Debug.Log($"[Analytics] Logging event: {eventName} for provider : {providerType} with params");

#if UNITY_EDITOR || SANDBOX_BUILD
            IAnalyticsProvider debugProvider = GetAnalyticsProvider(AnalyticsProviders.DebugOnly);
            debugProvider.LogEvent(eventName, parameters);
            return;
#endif

            IAnalyticsProvider provider = GetAnalyticsProvider(providerType);
            provider.LogEvent(eventName,parameters);
        }

        public void SetUserProperty(string name, string value)
        {
            Debug.Log($"[Analytics] Setting user property: {name} = {value}");
            foreach (var provider in _providers)
            {
                provider.SetUserProperty(name, value);
            }
        }

        public void SetUserId(string userId)
        {
            Debug.Log($"[Analytics] Setting user ID: {userId}");
            foreach (var provider in _providers)
            {
                provider.SetUserId(userId);
            }
        }

        private IAnalyticsProvider GetAnalyticsProvider(AnalyticsProviders providerType)
        {
            //if (Debug.isDebugBuild)
            //{
            //    if (addedDebugProvider)
            //    {
            //        addedDebugProvider = true;
            //        _providers.Add(new DebugAnalyticsProvider());
            //    }
            //    return _providers.Find(x => x.GetProviderType == AnalyticsProviders.DebugOnly);
            //}

            var provider = _providers.Find(x => x.GetProviderType == providerType);
            return provider;
        }
#endregion
    }

    public enum AnalyticsProviders
    {
        DebugOnly,
        Firebase,
        Singular
    }
}
