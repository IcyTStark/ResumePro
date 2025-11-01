using Firebase;
using Firebase.Analytics;
using System.Collections.Generic;
using Nukebox.Games.Analytics.Core;
using UnityEngine;
using static UnityEngine.Rendering.DebugUI;
using Utils.ServiceLocator;
using Nukebox.Games.MissionSystem;
using Nukebox.Games.GameSaveSystem.Data;
using System.Globalization;

namespace Nukebox.Games.Analytics.Providers
{
    public class FirebaseAnalyticsProvider : IAnalyticsProvider
    {
        #region Variables
        private bool _isInitialized = false;

        public AnalyticsProviders GetProviderType
        {
            get => AnalyticsProviders.Firebase;
        }
        #endregion

        #region Contructor
        public FirebaseAnalyticsProvider()
        {

        }
        #endregion

        #region Methods
        public void Initialize()
        {
            _isInitialized = true;

            if (FirebaseApp.DefaultInstance != null)
            {
                _isInitialized = true;
                Debug.Log("Firebase Analytics ready (using existing initialization)");

#if DEVELOPMENT_BUILD || UNITY_EDITOR
                FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
#endif
                return;
            }

            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(task =>
            {
                var dependencyStatus = task.Result;
                if (dependencyStatus == DependencyStatus.Available)
                {
                    _isInitialized = true;
                    Debug.Log("Firebase Analytics ready");

#if DEVELOPMENT_BUILD || UNITY_EDITOR
                    FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
#endif
                }
                else
                {
                    Debug.LogError($"Could not resolve Firebase dependencies: {dependencyStatus}");
                }
            });
        }

        public void LogEvent(string eventName)
        {
            if (!_isInitialized)
            {
                Debug.LogWarning("Firebase Analytics not initialized. Event not logged: " + eventName);
                return;
            }

            FirebaseAnalytics.LogEvent(eventName);
            SendUserProperties();
        }

        public void LogEvent(string eventName, AnalyticsParameter[] parameters)
        {
            if (!_isInitialized)
            {
                Debug.LogWarning("Firebase Analytics not initialized. Event not logged: " + eventName);
                return;
            }

            Parameter[] firebaseParameters = ConvertToFirebaseParameters(parameters);
            FirebaseAnalytics.LogEvent(eventName, firebaseParameters);
            SendUserProperties();
        }

        public void SetUserProperty(string name, string value)
        {
            if (!_isInitialized)
            {
                Debug.LogWarning("Firebase Analytics not initialized. User property not set: " + name);
                return;
            }

            FirebaseAnalytics.SetUserProperty(name, value);
        }

        public void SetUserId(string userId)
        {
            if (!_isInitialized)
            {
                Debug.LogWarning("Firebase Analytics not initialized. User ID not set");
                return;
            }

            FirebaseAnalytics.SetUserId(userId);
        }

        private Parameter[] ConvertToFirebaseParameters(AnalyticsParameter[] parameters)
        {
            List<Parameter> firebaseParameters = new List<Parameter>();

            foreach (var param in parameters)
            {
                if (param.Value is string stringValue)
                    firebaseParameters.Add(new Parameter(param.Name, stringValue));
                else if (param.Value is int intValue)
                    firebaseParameters.Add(new Parameter(param.Name, intValue));
                else if (param.Value is long longValue)
                    firebaseParameters.Add(new Parameter(param.Name, longValue));
                else if (param.Value is double doubleValue)
                    firebaseParameters.Add(new Parameter(param.Name, doubleValue));
                else if (param.Value is float floatValue)
                    firebaseParameters.Add(new Parameter(param.Name, floatValue));
                else if (param.Value is bool boolValue)
                    firebaseParameters.Add(new Parameter(param.Name, boolValue ? "true" : "false"));
            }

            return firebaseParameters.ToArray();
        }

        private void SendUserProperties()
        {
            var divinityLevel = SaveSystemHelper.GameData?.Data?.divinityLevel ?? 0;
            SetUserProperty("DivnityLevel", divinityLevel.ToString(CultureInfo.InvariantCulture));
            var totalPurchaseCount = SaveSystemHelper.GameData.Data.totalPurchaseDone;
            SetUserProperty("Zone", "1");
            SetUserProperty("DaysSinceInstall", SaveSystemHelper.Analytics.Data.daysSinceInstall.ToString() ?? "");
            SetUserProperty("DaysPlayed", SaveSystemHelper.Analytics.Data.daysPlayed.ToString() ?? "");
            SetUserProperty("IsPayer", totalPurchaseCount > 0 ? "true" : "false");
            SetUserProperty("PlayerLTV", SaveSystemHelper.Analytics.Data.playerLTV.ToString() ?? "");
            SetUserProperty("RewardedAdsCount", SaveSystemHelper.Analytics.Data.totalAdsPlayed.ToString() ?? "");
            SetUserProperty("Language", SaveSystemHelper.Preferences.Data.savedLanguage.ToString());

            var facilityManager = ServiceLocator.GetService<FacilityManager>();
            if (facilityManager != null)
            {
                SetUserProperty("UnitsUnlocked", facilityManager.AvailableFacilities.Count.ToString());
            }

            var MissionManagerLong = GameMissionListener.Instance.MissionManagerLong;
            if (MissionManagerLong != null)
            {
                SetUserProperty("TasksCompleted", MissionManagerLong.TotalNumberOfMissionClaimed().ToString());
            }
        }

        /*
DaysSinceInstall	How many days past since 'First Launch'	
DaysPlayed	Count the number of days the user played/launched the app	
IsPayer	Values can be: True/False	
PlayerLTV	Total sum of all IAP purchase made by user in USD	
         */
        #endregion
    }
}
