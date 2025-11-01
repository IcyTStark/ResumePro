using System.Collections.Generic;
using Nukebox.Games.Analytics.Core;
using Singular;
using UnityEngine;

public class SingularAnalyticsProvider : IAnalyticsProvider
{
    public AnalyticsProviders GetProviderType
    {
        get => AnalyticsProviders.Singular;
    }

    private Dictionary<string, object> args = new();

    public void Initialize()
    {
        // Auto Initialized
        args.Clear();
    }

    public void LogEvent(string eventName)
    {
        SingularSDK.Event(eventName);
    }

    public void LogEvent(string eventName, AnalyticsParameter[] parameters)
    {
        foreach (var param in parameters)
            args.Add(param.Name, param.Value);

        SingularSDK.Event(args,eventName);
        args.Clear();
    }

    public void SetUserId(string userId)
    {
        Debug.LogWarning("Firebase Analytics not initialized. User ID not set");
    }

    public void SetUserProperty(string name, string value)
    {
        Debug.LogWarning("Firebase Analytics not initialized. User Property not set");
    }
}
