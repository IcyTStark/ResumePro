namespace Nukebox.Games.Analytics.Core
{
    public interface IAnalyticsProvider
    {
        public AnalyticsProviders GetProviderType { get; }
        void Initialize();
        void LogEvent(string eventName);
        void LogEvent(string eventName, AnalyticsParameter[] parameters);
        void SetUserProperty(string name, string value);
        void SetUserId(string userId);
    }
}
