using System;
using Nukebox.Games.API.DependencyInjection;
using Nukebox.Games.Playfab.Controller;
using PlayFab;
using UnityEngine;
using Utils.ServiceLocator;

namespace Nukebox.Games.SevaId.Controllers
{
    public class TrueCallerManager : MonoBehaviour
    {
        private static TrueCallerManager _instance;
        public static TrueCallerManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var obj = new GameObject("truecaller");
                    _instance = obj.AddComponent<TrueCallerManager>();
                    DontDestroyOnLoad(obj);
                }
                return _instance;
            }
        }

        public event Action<TrueCallerResult> OnTrueCallerResult;

#if UNITY_ANDROID && !UNITY_EDITOR
        public void OpenTrueCaller()
        {
            if (EnhancedApiServiceContainer.Instance.TrueCallerKillSwitch)
            {
                var fakeResult = new TrueCallerResult
                {
                    Status = "Failure",
                    AccessToken = "FAKE_ACCESS_TOKEN_12345",
                    RefreshToken = "FAKE_REFRESH_TOKEN_67890"
                };

                // Trigger the callback so listeners get the fake result
                OnTrueCallerResult?.Invoke(fakeResult);
                return;
            }

            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                // Get the current Android Activity
                AndroidJavaObject currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");


                // Create an Intent to start the TrueCaller activity
                using (AndroidJavaClass intentClass = new AndroidJavaClass("android.content.Intent"))
                {
                    // Create a new Intent targeting the TrueCallerActivity in the Truecaller SDK
                    AndroidJavaObject intent = new AndroidJavaObject(
                        "android.content.Intent",
                        currentActivity,
                        new AndroidJavaClass("com.nbs.truecaller.TrueCallerActivity") // Replace with the correct activity class name
                    );


                    // Pass the data to the Intent
                    intent.Call<AndroidJavaObject>("putExtra", "country", "INDIA");
                    intent.Call<AndroidJavaObject>("putExtra", "city", "BANGALORE");
                    intent.Call<AndroidJavaObject>("putExtra", "appVersion", Application.version);
                    intent.Call<AndroidJavaObject>("putExtra", "deviceId", SystemInfo.deviceUniqueIdentifier);
                    intent.Call<AndroidJavaObject>("putExtra", "gameId", "SMM");
                    intent.Call<AndroidJavaObject>("putExtra", "deviceToken", "sample - device - token");
                    intent.Call<AndroidJavaObject>("putExtra", "titleId", PlayFabSettings.staticSettings.TitleId);
                    intent.Call<AndroidJavaObject>("putExtra", "masterPlayerId", PlayFabAuthManager.masterPlayerId);
                    intent.Call<AndroidJavaObject>("putExtra", "titlePlayerId", PlayFabAuthManager.titlePlayerId);
                    intent.Call<AndroidJavaObject>("putExtra", "env",
                        EnhancedApiServiceContainer.Instance.CurrentEnvironment == API.Core.Models.Enums.ApiEnvironment.Production?"Prod":"UAT");

                    // Start the activity using the current Android activity
                    currentActivity.Call("startActivityForResult", intent, 1001); // 1001 is the request code
                }
            }
        }


#else
        public void OpenTrueCaller()
        {
            Debug.Log("TrueCallerManager.OpenTrueCaller called in Editor (no effect).");

            // 🔹 Fake success data
            var fakeResult = new TrueCallerResult
            {
                Status = "Failure",
                AccessToken = "FAKE_ACCESS_TOKEN_12345",
                RefreshToken = "FAKE_REFRESH_TOKEN_67890"
            };

            // Trigger the callback so listeners get the fake result
            OnTrueCallerResult?.Invoke(fakeResult);

            // 🔹 You can also simulate failure by uncommenting this:
            /*
            var fakeFail = new TrueCallerResult
            {
                Status = "Failure",
                AccessToken = "",
                RefreshToken = ""
            };
            OnTrueCallerResult?.Invoke(fakeFail);
            */
        }
#endif

        public void OnTrueCallerActivityResult(string combined)
        {
            // Split only the first 3 commas to preserve JSON data
            string[] parts = combined.Split(new[] { ',' }, 4);
            string status = parts.Length > 0 ? parts[0] : "";
            string accessToken = parts.Length > 1 ? parts[1] : "";
            string refreshToken = parts.Length > 2 ? parts[2] : "";
            string profileData = parts.Length > 3 ? parts[3] : "";

            // Remove trailing comma if present
            profileData = profileData.TrimEnd(',');

            Debug.Log("[Truecaller] result: " + (parts.Length > 4 ? parts[4] : "N/A"));
            Debug.Log("[Truecaller] combined: " + combined);
            Debug.Log("[Truecaller] profileData: " + profileData);

            TrueCallerUser profile = null;
            if (!string.IsNullOrEmpty(profileData))
            {
                try
                {
                    profile = JsonUtility.FromJson<TrueCallerUser>(profileData);
                    Debug.Log($"[Truecaller] Profile parsed successfully: {profile.firstName} {profile.lastName}");
                }
                catch (Exception e)
                {
                    Debug.LogError($"Failed to parse Truecaller profile JSON: {e.Message}");
                    Debug.LogError($"ProfileData was: {profileData}");
                }
            }

            var result = new TrueCallerResult
            {
                Status = status,
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                Profile = profile
            };

            OnTrueCallerResult?.Invoke(result);

            if (status == "Success")
            {
                Debug.Log($"Truecaller Verified!\nAccess: {accessToken}");
            }
            else
            {
                Debug.Log("Truecaller Verification Failed");
            }

            ResumeSound();
        }

        private void ResumeSound()
        {
            if (FeedbackManager.Instance.IsMusicOn())
            {
                var templeBoosterManager = ServiceLocator.GetService<TempleBoosterManager>();

                if (templeBoosterManager)
                {
                    var isAartiActive = templeBoosterManager.IsAartiActive();
                    if (isAartiActive)
                        FeedbackManager.Instance.AudioManager.ResumeAarthi();
                }

                FeedbackManager.Instance.AudioManager.ResumeMusic();
            }

            if (FeedbackManager.Instance.IsSFXOn())
            {
                FeedbackManager.Instance.AudioManager.ResumeSFX();
                FeedbackManager.Instance.AudioManager.ResumeUISound();
            }
        }
    }

    public class TrueCallerResult
    {
        public string Status;
        public string AccessToken;
        public string RefreshToken;
        public TrueCallerUser Profile; // new

        public bool IsSuccess => string.Equals(Status, "success", StringComparison.OrdinalIgnoreCase);
    }

    [Serializable]
    public class TrueCallerUser
    {
        public string nbid;
        public string emailId;
        public string firstName;
        public string gender;
        public string lastName;
        public string mobileNumber;
        public string source;
    }

}
