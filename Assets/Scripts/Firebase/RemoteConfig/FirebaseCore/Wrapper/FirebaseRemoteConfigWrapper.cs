using System;
using System.IO;
using Cysharp.Threading.Tasks;
using Firebase;
using Firebase.Analytics;
using Firebase.RemoteConfig;
using Nukebox.Games.SceneManagers;
using UnityEngine;
using UnityEngine.SceneManagement;
using Utils.ServiceLocator;
using Utils.Signals;
using FirebaseMessaging = Firebase.Messaging;

namespace Nukebox.Games.Firebase.RemoteConfig.FirebaseCore.Wrapper
{
    public class FirebaseRemoteConfigWrapper : Singleton<FirebaseRemoteConfigWrapper>
    {
        #region Variables
        [Header("Config")]
        [SerializeField] private ForceUpdateConfig config;

        public static bool IsOldUser { get; private set; } = false;

        public static event Action OnRemoteConfigFetched;
        [SerializeField] private string loadStepKey0 = "FirebaseInitStart";
        [SerializeField] private string loadStepKey1 = "FirebaseInitComplete";
        private ISignalManager signalManager;


        private bool isInitializing = false;
        private bool isInitialized = false;
        #endregion

        #region Methods
        private void Start()
        {
            PerformMigrationIfNeeded();
            if (isInitializing || isInitialized)
            {
                Debug.Log("Firebase already initializing or initialized, skipping...");
                return;
            }

            InitializeFirebase().Forget();
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            LogAnalyticsForSceneChange(SceneManager.GetActiveScene().name);
            SceneManager.activeSceneChanged += OnSceneChanged;
        }

        private void ClearAllData()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save(); // Ensure changes are saved immediately

            // Delete all files and directories in PersistentDataPath
            string persistentDataPath = Application.persistentDataPath;

            if (Directory.Exists(persistentDataPath))
            {
                try
                {
                    Directory.Delete(persistentDataPath, true);
                    Directory.CreateDirectory(persistentDataPath); // Recreate the directory to avoid issues
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"Failed to clear PersistentDataPath: {e.Message}");
                    return;
                }
            }

            Debug.Log("All PlayerPrefs and PersistentDataPath data have been cleared.");
        }

        private const string MigrationFlagKey = "DataMigrationDone";
        private const string LastKnownVersionKey = "LastKnownAppVersion";
        private const string VersionRequiringMigration = "0.1.1"; // Replace with actual version

        private void PerformMigrationIfNeeded()
        {
            if (!PlayerPrefs.HasKey(MigrationFlagKey))
            {
                string currentVersion = Application.version;
                string lastKnownVersion = PlayerPrefs.GetString(LastKnownVersionKey, "0.1.0"); // default to old version

                if (IsVersionOlder(lastKnownVersion, VersionRequiringMigration))
                {
                    ClearAllData();

                    IsOldUser = true; // Mark this user as old (migration happened)

                    PlayerPrefs.SetInt(MigrationFlagKey, 1);
                    PlayerPrefs.SetString(LastKnownVersionKey, currentVersion);
                    PlayerPrefs.Save();

                    Debug.Log("Migration performed and flag set.");
                }
            }
            else
            {
                IsOldUser = false; // User has either been migrated already or is a new user
            }
        }

        private bool IsVersionOlder(string current, string target)
        {
            System.Version curr = new System.Version(current);
            System.Version tgt = new System.Version(target);
            return curr < tgt;
        }


        private void OnSceneChanged(Scene currentScene, Scene nextScene)
        {
            LogAnalyticsForSceneChange(nextScene.name);
        }

        private static void LogAnalyticsForSceneChange(string currentScene)
        {
            //#if UNITY_EDITOR
            //            Debug.Log($"[Analytics] [screen_view] Loging for :{currentScene}");
            //            return;
            //#endif
            //            try
            //            {
            //                Parameter[] screenParameters = { new Parameter(FirebaseAnalytics.ParameterScreenName, currentScene) };
            //                FirebaseAnalytics.LogEvent(FirebaseAnalytics.EventScreenView, screenParameters);

            //            }
            //            catch (Exception e)
            //            {
            //                Debug.LogError($"[Analytics] Unable to send screen view event. Error : {e}");
            //            }
        }

        private async UniTaskVoid InitializeFirebase()
        {
            if (isInitializing || isInitialized)
            {
                Debug.Log("Firebase initialization already in progress or completed.");
                return;
            }

            isInitializing = true;

            try
            {
                Debug.Log("Starting Firebase dependency check...");

                // Wait for dependency check to complete BEFORE doing anything else
                var dependencyStatus = await FirebaseApp.CheckAndFixDependenciesAsync().AsUniTask();

                Debug.Log($"Firebase dependency check completed with status: {dependencyStatus}");

                if (dependencyStatus == DependencyStatus.Available)
                {
                    // Add a small delay to ensure Firebase is fully ready
                    await UniTask.Delay(50);
                    await SetupFirebaseServices();
                    isInitialized = true;
                    Debug.Log("Firebase initialization completed successfully!");
                }
                else
                {
                    Debug.LogError($"Firebase Remote Config: Failed to initialize - {dependencyStatus}");
                    LoadNextScene();
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Firebase initialization failed: {ex.Message}\n{ex.StackTrace}");
                LoadNextScene();
            }
            finally
            {
                isInitializing = false;
                signalManager?.SendSignal<LoadStepCompleteSignal>(new LoadStepCompleteSignal(stepKey: loadStepKey0));
            }
        }

        private async UniTask SetupFirebaseServices()
        {
            try
            {
                // Setup Firebase Messaging
                Debug.Log("Setting up Firebase Messaging...");
                FirebaseMessaging.FirebaseMessaging.TokenReceived += OnTokenReceived;
                FirebaseMessaging.FirebaseMessaging.MessageReceived += OnMessageReceived;

                // Small delay between service setups
                await UniTask.Delay(50);

                // Fetch Remote Config
                Debug.Log("Fetching Remote Config...");
                await FetchRemoteConfig();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error setting up Firebase services: {ex.Message}");
                throw; // Re-throw to be handled by caller
            }
        }

        public async UniTask FetchRemoteConfig()
        {
            try
            {
                await FirebaseRemoteConfig.DefaultInstance.FetchAsync(TimeSpan.Zero).AsUniTask();
                await FirebaseRemoteConfig.DefaultInstance.ActivateAsync().AsUniTask();
                OnRemoteConfigFetched?.Invoke();
                Debug.Log("Firebase Remote Config Updated!");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Firebase Remote Config Fetch Failed: {ex.Message}");
            }
            finally
            {
                Debug.Log("CurrentActiveScene:" + SceneManager.GetActiveScene().name);
                LoadNextScene();
            }
        }

        public string GetRemoteConfigValue(string key)
        {
            try
            {
                return FirebaseRemoteConfig.DefaultInstance.GetValue(key).StringValue;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error getting remote config value for key '{key}': {ex.Message}");
                return string.Empty;
            }
        }

        public bool IsRemoteValueAvailable(string key)
        {
            return !string.IsNullOrEmpty(key) ? FirebaseRemoteConfig.DefaultInstance.GetValue(key).Source == ValueSource.RemoteValue : false;
        }

        private async void LoadNextScene()
        {
            if (SceneManager.GetActiveScene().name != "Bootstrap")
                return;

            await UniTask.Delay(50);

            //if (!CheckForceUpdate())
            signalManager.SendSignal<LoadStepCompleteSignal>(new LoadStepCompleteSignal(stepKey: loadStepKey1));
        }

        private bool CheckForceUpdate()
        {
            string localVersion = Application.version; // real app version
            if (IsUpdateRequired(localVersion, config.versionStr))
            {
                string updateUrl = "";
#if UNITY_ANDROID
                updateUrl = config.platformToStores.Find(p => p.platform == 11)?.url;
#elif UNITY_IOS
            updateUrl = config.platformToStores.Find(p => p.platform == 20)?.url;
#else
            updateUrl = config.platformToStores.Count > 0 ? config.platformToStores[0].url : "";
#endif

                signalManager ??= ServiceLocator.GetService<ISignalManager>();
                signalManager.SendSignal(new ForceUpdateSignal(config.versionStr, updateUrl));
                return true;
            }

            return false;
        }

        private bool IsUpdateRequired(string local, string remote)
        {
            Version localVer = new Version(local);
            Version remoteVer = new Version(remote);
            return localVer < remoteVer;
        }

        public void OnTokenReceived(object sender, FirebaseMessaging.TokenReceivedEventArgs token)
        {
            Debug.Log("Received Registration Token: " + token.Token);

            DebugMenu.fcmToken = token.Token;
            DebugPlayerDetails.fcmToken = token.Token;
        }

        public void OnMessageReceived(object sender, FirebaseMessaging.MessageReceivedEventArgs e)
        {
            Debug.Log("Received a new message from: " + e.Message.From);
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
        }
        #endregion
    }

    public class ForceUpdateSignal
    {
        public readonly string requiredVersion;
        public readonly string updateUrl;

        public ForceUpdateSignal(string requiredVersion, string updateUrl)
        {
            this.requiredVersion = requiredVersion;
            this.updateUrl = updateUrl;
        }
    }

}
