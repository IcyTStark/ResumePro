using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NaughtyAttributes;
using TMPro;
using UnityEngine.UI;
using System;
using Firebase;
using PlayFab;

public class DebugPlayerDetails : MonoBehaviour
{
    [BoxGroup("Firebase Environment")][SerializeField] private TextMeshProUGUI firebaseEnvironmentText;
    [BoxGroup("Playfab Environment")][SerializeField] private TextMeshProUGUI playfabEnvironmentText;

    [BoxGroup("FCM ID")][SerializeField] private Button copyFCMButton;
    [BoxGroup("FCM ID")][SerializeField] private TextMeshProUGUI fcmTokenText;

    [BoxGroup("Player ID")][SerializeField] private Button copyPlayerIDButton;
    [BoxGroup("Player ID")][SerializeField] private TextMeshProUGUI playerIDText;

    // Firebase Configuration Classes (for runtime use)
    [System.Serializable]
    public class FirebaseConfig
    {
        public ProjectInfo project_info;

        [System.Serializable]
        public class ProjectInfo
        {
            public string project_number;
            public string project_id;
            public string storage_bucket;
        }
    }

    // Firebase config paths - these should match your actual project structure
    private const string TARGET_CONFIG_PATH = "google-services"; // StreamingAssets path without extension
    private const string SANDBOX_PROJECT_ID = "mahadevtemplesandbox";
    private const string PRODUCTION_PROJECT_ID = "temple-tycoon";

    public static string fcmToken;

    private void OnEnable()
    {
        UpdateFirebaseEnvironmentDisplay();
        UpdatePlayFabEnvironmentDebug();
        UpdatePlayerIDDisplay();

        if (copyFCMButton != null)
        {
            copyFCMButton.onClick.AddListener(CopyPlayerID);
        }
    }

    private void OnDisable()
    {
        if (copyFCMButton != null)
        {
            copyFCMButton.onClick.RemoveListener(CopyPlayerID);
        }
    }

    #region Firebase Environment
    private void UpdateFirebaseEnvironmentDisplay()
    {
        if (firebaseEnvironmentText != null)
        {
            string environment = GetCurrentFirebaseEnvironment();

            // Set color based on environment
            switch (environment)
            {
                case "Sandbox":
                    firebaseEnvironmentText.color = Color.cyan;
                    firebaseEnvironmentText.text = $"Firebase Environment: {environment}";
                    break;
                case "Production":
                    firebaseEnvironmentText.color = Color.red;
                    firebaseEnvironmentText.text = $"Firebase Environment: {environment}";
                    break;
                case "Unknown":
                    firebaseEnvironmentText.color = Color.yellow;
                    firebaseEnvironmentText.text = $"Firebase Environment: {environment}";
                    break;
                case "No Config":
                case "Error":
                    firebaseEnvironmentText.color = Color.gray;
                    firebaseEnvironmentText.text = $"Firebase Environment: {environment}";
                    break;
                default:
                    firebaseEnvironmentText.color = Color.white;
                    firebaseEnvironmentText.text = $"Firebase Environment: {environment}";
                    break;
            }
        }
    }

    private string GetCurrentFirebaseEnvironment()
    {
        try
        {
            // Check if Firebase is initialized using standard Firebase API
            if (Firebase.FirebaseApp.DefaultInstance != null)
            {
                // Get project ID directly from Firebase
                string projectId = Firebase.FirebaseApp.DefaultInstance.Options.ProjectId;

                if (string.IsNullOrEmpty(projectId))
                {
                    Debug.LogWarning("Firebase is initialized but project ID is null or empty");
                    return "Error";
                }

                Debug.Log($"Firebase project ID detected: {projectId}");

                // Check against known project IDs
                if (projectId == SANDBOX_PROJECT_ID)
                {
                    return "Sandbox";
                }
                else if (projectId == PRODUCTION_PROJECT_ID)
                {
                    return "Production";
                }
                else
                {
                    Debug.LogWarning($"Unknown Firebase project ID: {projectId}");
                    return "Unknown";
                }
            }
            else
            {
                Debug.Log("Firebase is not yet initialized");
                return "Not Initialized";
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error getting Firebase environment: {ex.Message}");
            return "Error";
        }
    }
    #endregion

    #region PlayFab Environment
    private void UpdatePlayFabEnvironmentDebug()
    {
        if (playfabEnvironmentText != null)
        {
            string environment = PlayFabSettings.TitleId;
            playfabEnvironmentText.color = Color.magenta;
            playfabEnvironmentText.text = $"PlayFab Environment: {environment}";
        }
    }
    #endregion

    #region Player Details
    private void UpdatePlayerIDDisplay()
    {
        if (fcmToken != null)
        {
            if (!string.IsNullOrEmpty(fcmToken))
            {
                // Show only last 8 characters of token for privacy
                string displayToken = fcmToken.Length > 8 ?
                    $"...{fcmToken.Substring(fcmToken.Length - 8)}" :
                    fcmToken;
                fcmTokenText.text = $"FCM Token: {displayToken}";
            }
            else
            {
                fcmTokenText.text = "FCM Token: Not Available";
            }
        }
    }

    public void CopyPlayerID()
    {
        if (!string.IsNullOrEmpty(fcmToken))
        {
            GUIUtility.systemCopyBuffer = fcmToken;
            Debug.Log("FCM Token copied to clipboard");
        }
        else
        {
            Debug.LogWarning("No FCM Token available to copy");
        }
    }
    #endregion

    [Button("Refresh Environment Info")]
    private void RefreshEnvironmentInfo()
    {
        UpdateFirebaseEnvironmentDisplay();
        UpdatePlayFabEnvironmentDebug();
        UpdatePlayerIDDisplay();
    }
}