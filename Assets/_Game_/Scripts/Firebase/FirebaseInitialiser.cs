using Firebase;
using Firebase.Extensions;
using Firebase.Messaging;
using UnityEngine;

namespace Nukebox.Games.Firebase
{

    public class FirebaseInitialiser : MonoBehaviour
    {
        void Start()
        {
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                var dependencyStatus = task.Result;
                if (dependencyStatus == DependencyStatus.Available)
                {
                    Debug.Log("FCM Firebase is ready.");

                    // Optional: Subscribe to FCM token events
                    FirebaseMessaging.TokenReceived += OnTokenReceived;
                    FirebaseMessaging.MessageReceived += OnMessageReceived;

                    // Fetch the FCM token manually
                    FirebaseMessaging.GetTokenAsync().ContinueWithOnMainThread(tokenTask =>
                    {
                        if (tokenTask.IsCompleted && !tokenTask.IsFaulted && !tokenTask.IsCanceled)
                        {
                            string fcmToken = tokenTask.Result;
                            DebugMenu.fcmToken = fcmToken; // your static class
                            DebugPlayerDetails.fcmToken = fcmToken;
                            Debug.Log("FCM Token (manual fetch): " + fcmToken);
                        }
                        else
                        {
                            Debug.LogError("Failed to get FCM token: " + tokenTask.Exception);
                        }
                    });
                }
                else
                {
                    Debug.LogError("Could not resolve Firebase dependencies: " + dependencyStatus);
                }
            });
        }

        void OnTokenReceived(object sender, TokenReceivedEventArgs token)
        {
            Debug.Log("FCM Token (auto): " + token.Token);
        }

        void OnMessageReceived(object sender, MessageReceivedEventArgs e)
        {
            Debug.Log("FCM Message Received: " + e.Message.From);
        }
    }

}
