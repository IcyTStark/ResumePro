using Facebook.Unity;
using UnityEngine;

namespace Nukebox.Games.FacebookSDK
{
    public class FBInit :  MonoBehaviour
    {
        #region Variables
        public static FBInit Instance { get; private set; }
        #endregion

        #region Methods
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeFacebook();
        }
        #endregion

        #region Facebook Initialization
        private void InitializeFacebook()
        {
            if (!FB.IsInitialized)
            {
                FB.Init(OnInitComplete, OnHideUnity);
            }
            else
            {
                FB.ActivateApp();
            }
        }

        private void OnApplicationPause(bool pause)
        {
            if (!pause)
            {
                if (FB.IsInitialized)
                    FB.ActivateApp();
            }
        }
        #endregion

        #region Facebook Callbacks
        private void OnInitComplete()
        {
            Debug.Log("FB SDK initialized successfully.");

            if (FB.IsInitialized)
            {
                FB.ActivateApp();
            }
            else
            {
                Debug.LogError("FB SDK initialization failed.");
            }
        }

        private void OnHideUnity(bool isGameShown)
        {
            Debug.Log($"Facebook UI visibility changed: {isGameShown}");
        }
        #endregion
    }
}
