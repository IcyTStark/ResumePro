using System;
using Nukebox.Games.Core;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore.Manager;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.StaticCoroutineScheduler;
using UnityEditor;
using UnityEngine;
using Utils.ServiceLocator;

namespace Nukebox.Games.WelcomeBack
{
    public class IdlePunyaCollectionUI : MonoBehaviour
    {
        #region Variables
        private const string FirebaseAssetName = "EconomyConfig";
        [SerializeField] private GameObject popup;
        private EconomyConfig offlineCollectionData;
        #endregion

        #region Methods
        private void Start()
        {
            offlineCollectionData = FirebaseAssetManager.Instance.GetFirebaseAsset<EconomyConfig>();
            StaticCoroutineScheduler.StaticCoroutineScheduler.Schedule(() => CheckAndShowPopup(), 0);
        }

        public void CheckAndShowPopup()
        {
            TimeSpan afkTime = AFKTimeTracker.GetAFKDuration();
            var gameData = SaveSystemHelper.GameData.Data;
            var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();

            if (afkTime.TotalSeconds >= offlineCollectionData.AwayFromGameThresholdSeconds &&
                gameData.divinityLevel >= offlineCollectionData.DivinityLevelToShowOfflineCollectionPopup)
            {
                if (ftueManager != null && ftueManager.IsRunning)
                {
                    ftueManager.OnFTUEFinished += ShowPopupOnce;
                }
                else
                {
                    ShowPopup();
                }
            }
        }

        private void ShowPopupOnce()
        {
            var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            if (ftueManager != null)
                ftueManager.OnFTUEFinished -= ShowPopupOnce;

            ShowPopup();
        }

        private void ShowPopup()
        {
            popup.SetActive(true);
        }

#if UNITY_EDITOR
        private void OnApplicationFocus(bool focus)
        {
            if (focus)
                AFKTimeTracker.SaveCurrentTime();
            else
                CheckAndShowPopup();
        }
#endif

        void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
                AFKTimeTracker.SaveCurrentTime();
            else
                CheckAndShowPopup();
        }

        void OnApplicationQuit()
        {
            AFKTimeTracker.SaveCurrentTime();
        }
        #endregion
    }
}