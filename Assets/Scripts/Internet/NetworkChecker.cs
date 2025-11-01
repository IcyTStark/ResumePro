using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using TMPro;
using Nukebox.Games.CustomYieldInstructions;

/// <summary>
/// NetworkChecker component that checks for network availability and displays a popup when offline.
/// </summary>
public class NetworkChecker : Singleton<NetworkChecker>
{
    [Header("References")]
    [SerializeField] private GameObject networkPopup;
    [SerializeField] private Button retryButton;
    [SerializeField] private TextMeshProUGUI statusText;

    [Header("Settings")]
    [SerializeField] private float checkInterval = 5f; // How often to check network in seconds
    [SerializeField] private string reachabilityTestUrl = "https://www.google.com"; // URL to ping

    private bool isNetworkAvailable = true;
    private Coroutine networkCheckRoutine;

    protected override void Awake()
    {
        base.Awake();
        // Ensure the popup is hidden at start
        if (networkPopup != null)
            networkPopup.SetActive(false);

        // Add listeners to buttons
        if (retryButton != null)
            retryButton.onClick.AddListener(RetryConnection);
    }

    private void Start()
    {
        // Start the network checking routine
        StartNetworkChecking();
    }

    private void OnDestroy()
    {
        // Clean up
        if (retryButton != null)
            retryButton.onClick.RemoveListener(RetryConnection);

        StopNetworkChecking();
    }

    /// <summary>
    /// Starts the continuous network checking routine
    /// </summary>
    public void StartNetworkChecking()
    {
        if (networkCheckRoutine != null)
            StopCoroutine(networkCheckRoutine);

        networkCheckRoutine = StartCoroutine(CheckNetworkRoutine());
    }

    /// <summary>
    /// Stops the network checking routine
    /// </summary>
    public void StopNetworkChecking()
    {
        if (networkCheckRoutine != null)
        {
            StopCoroutine(networkCheckRoutine);
            networkCheckRoutine = null;
        }
    }

    /// <summary>
    /// Checks if network is available and returns the result
    /// </summary>
    /// <returns>True if network is available, false otherwise</returns>
    public bool IsNetworkAvailable()
    {
        // Check using Unity's built-in network reachability
        NetworkReachability reachability = Application.internetReachability;
        bool isReachable = reachability != NetworkReachability.NotReachable;

        // Update the network status
        if (!isReachable && isNetworkAvailable)
        {
            // Network became unavailable
            isNetworkAvailable = false;
            ShowNetworkPopup();
        }
        else if (isReachable && !isNetworkAvailable)
        {
            // Network became available
            isNetworkAvailable = true;
            HideNetworkPopup();
        }

        return isNetworkAvailable;
    }

    /// <summary>
    /// More thorough check that actually tries to reach a server
    /// </summary>
    public IEnumerator CheckNetworkReachability(System.Action<bool> callback = null)
    {
        // First use Unity's built-in check
        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            isNetworkAvailable = false;
            if (callback != null) callback(false);
            ShowNetworkPopup();
            yield break;
        }

        // Then try to actually connect to a server
        using (UnityWebRequest request = UnityWebRequest.Get(reachabilityTestUrl))
        {
            // Set a timeout
            request.timeout = 5;

            // Send the request
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                isNetworkAvailable = true;
                HideNetworkPopup();
                if (callback != null) callback(true);
            }
            else
            {
                isNetworkAvailable = false;
                ShowNetworkPopup();
                if (callback != null) callback(false);
                Debug.Log("Network connection failed: " + request.error);
            }
        }
    }

    /// <summary>
    /// Continuous routine to check network status
    /// </summary>
    private IEnumerator CheckNetworkRoutine()
    {
        while (true)
        {
            yield return StartCoroutine(CheckNetworkReachability());
            yield return YieldInstructionPool.WaitForSecondsPooled(checkInterval);
        }
    }

    /// <summary>
    /// Shows the network unavailable popup
    /// </summary>
    private void ShowNetworkPopup()
    {
        if (networkPopup != null)
        {
            networkPopup.SetActive(true);
            if (statusText != null)
                statusText.text = "Network connection unavailable. Please check your internet connection.";
        }
    }

    /// <summary>
    /// Hides the network unavailable popup
    /// </summary>
    private void HideNetworkPopup()
    {
        if (networkPopup != null)
            networkPopup.SetActive(false);
    }

    /// <summary>
    /// Retries the network connection
    /// </summary>
    public void RetryConnection()
    {
        if (statusText != null)
            statusText.text = "Checking connection...";

        StartCoroutine(CheckNetworkReachability((isAvailable) => {
            if (statusText != null)
            {
                if (isAvailable)
                    statusText.text = "Connection restored!";
                else
                    statusText.text = "Still no connection. Please check your internet settings.";
            }
        }));
    }

    /// <summary>
    /// Opens the device's network settings
    /// </summary>
    public void OpenNetworkSettings()
    {
#if UNITY_ANDROID
        using (AndroidJavaObject activity = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity"))
        {
            AndroidJavaObject intent = new AndroidJavaObject("android.content.Intent", "android.settings.WIRELESS_SETTINGS");
            activity.Call("startActivity", intent);
        }
#elif UNITY_IOS
        Application.OpenURL("App-Prefs:root=WIFI");
#else
        Debug.Log("Opening network settings not supported on this platform");
#endif
    }
}
