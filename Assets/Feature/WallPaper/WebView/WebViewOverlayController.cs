using System;
using System.Collections;
using System.IO;
using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games.UI;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Feature.WallPaper.WebView {
	public class WebViewOverlayController : Singleton<WebViewOverlayController> {
		private UniWebView webView;
		private bool isVisible = false;
		private bool isTransitioning = false; // Prevent rapid transitions
		private bool isInitialized = false;

		[Header("UI Controls")]
		public Button closeButton;
		public GameObject webViewControls;
		private ISignalManager signalManager;

		void Start() {
			signalManager = ServiceLocator.GetService<ISignalManager>();
			SetupUIControls();

		}

		void SetupUIControls() {
			if (closeButton != null)
				closeButton.onClick.AddListener(HideWebView);

			if (webViewControls != null)
				webViewControls.SetActive(false);
		}

		void CreateWebView() {
			if (webView != null) {
				Debug.Log("[WEBVIEW] WebView already exists, destroying old one first");
				DestroyWebView();
			}

			try {
				// Create UniWebView GameObject
				GameObject webViewGO = new GameObject("UniWebView");
				webView = webViewGO.AddComponent<UniWebView>();

				// Set frame to full screen
				webView.Frame = new Rect(0, 0, Screen.width, Screen.height);

				// Configure settings
				ConfigureWebView();

				// Configure iOS-specific download behavior
				ConfigureiOSDownloads();

				// Set up events
				SetupEventHandlers();

				// Hide initially
				_ = webView.Hide();

				isInitialized = true;
				Debug.Log("[WEBVIEW] WebView created and configured successfully");
			} catch (Exception e) {
				Debug.LogError($"[WEBVIEW] Failed to create WebView: {e.Message}");
				isInitialized = false;
			}
		}

		public void ShareText(string message) {
			// Use Android native sharing
			using (AndroidJavaClass intentClass = new AndroidJavaClass("android.content.Intent"))
			using (AndroidJavaObject intentObject = new AndroidJavaObject("android.content.Intent"))
			using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
			using (AndroidJavaObject currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity")) {

				// Set the action to ACTION_SEND
				_ = intentObject.Call<AndroidJavaObject>("setAction", intentClass.GetStatic<string>("ACTION_SEND"));

				// Put the text into the intent
				_ = intentObject.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), message);

				// Set the type of content to send
				_ = intentObject.Call<AndroidJavaObject>("setType", "text/plain");

				// Start the activity with the intent
				currentActivity.Call("startActivity", intentObject);
			}
		}

		void ConfigureWebView() {
			if (webView == null) return;

			try {
				webView.SetUserAgent("Unity-UniWebView/1.0");
				webView.SetZoomEnabled(true);
				webView.BackgroundColor = Color.white;
				webView.SetAllowFileAccess(true);
				webView.SetAllowFileAccessFromFileURLs(true);
				webView.SetLoadWithOverviewMode(true);
				// Configure toolbar more safely
				if (webView.EmbeddedToolbar != null) {
					webView.EmbeddedToolbar.Show();
					webView.EmbeddedToolbar.HideNavigationButtons();
				}
			} catch (Exception e) {
				Debug.LogError($"[WEBVIEW] Error configuring WebView: {e.Message}");
			}
		}

		void ConfigureiOSDownloads() {
#if UNITY_IOS && !UNITY_EDITOR
            if (webView == null) return;

            try
            {
                // Configure common image formats to trigger downloads on iOS
                // This ensures consistent behavior between iOS and Android
                webView.AddDownloadMIMEType("image/jpeg");
                webView.AddDownloadMIMEType("image/jpg");
                webView.AddDownloadMIMEType("image/png");
                webView.AddDownloadMIMEType("image/gif");
                webView.AddDownloadMIMEType("image/webp");
                webView.AddDownloadMIMEType("image/bmp");
                webView.AddDownloadMIMEType("image/svg+xml");
                
                // Configure other file types that should be downloaded
                webView.AddDownloadMIMEType("application/pdf");
                webView.AddDownloadMIMEType("application/zip");
                webView.AddDownloadMIMEType("application/octet-stream");
                
                // Configure video/audio types if needed
                webView.AddDownloadMIMEType("video/mp4");
                webView.AddDownloadMIMEType("audio/mp3");
                webView.AddDownloadMIMEType("audio/mpeg");
                
                // Configure your S3 bucket URLs to trigger downloads
                // This will match all files from your nukeboxmandir S3 bucket
                webView.AddDownloadURL("^https://nukeboxmandir\\.s3\\.us-east-1\\.amazonaws\\.com/.*$", UniWebViewDownloadMatchingType.RegularExpression);
                
                // Alternative: More specific pattern for just image files from your S3 bucket
                // webView.AddDownloadURL("^https://nukeboxmandir\\.s3\\.us-east-1\\.amazonaws\\.com/.*\\.(jpg|jpeg|png|gif|webp|bmp|svg)$", UniWebViewDownloadMatchingType.RegularExpression);
                
                // If you want to be even more specific to just the wallpaper folders:
                // webView.AddDownloadURL("^https://nukeboxmandir\\.s3\\.us-east-1\\.amazonaws\\.com/MandirTemp/.*$", UniWebViewDownloadMatchingType.RegularExpression);
                
                // Allow user to choose what to do with downloaded files (default behavior)
                // Set to false if you want to handle post-download actions yourself
                webView.SetAllowUserChooseActionAfterDownloading(true);
                
                Debug.Log("[WEBVIEW] iOS download configuration applied");
            }
            catch (Exception e)
            {
                Debug.LogError($"[WEBVIEW] Error configuring iOS downloads: {e.Message}");
            }
#endif
		}

		// Method to add custom download URLs at runtime
		public void AddCustomDownloadURL(string url, bool useRegex = false) {
#if UNITY_IOS && !UNITY_EDITOR
            if (webView != null)
            {
                try
                {
                    if (useRegex)
                    {
                        webView.AddDownloadURL(url, UniWebViewDownloadMatchingType.RegularExpression);
                        Debug.Log($"[WEBVIEW] Added regex download URL: {url}");
                    }
                    else
                    {
                        webView.AddDownloadURL(url);
                        Debug.Log($"[WEBVIEW] Added exact download URL: {url}");
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"[WEBVIEW] Error adding download URL: {e.Message}");
                }
            }
#endif
		}

		// Method to add custom MIME types at runtime
		public void AddCustomDownloadMIMEType(string mimeType, bool useRegex = false) {
#if UNITY_IOS && !UNITY_EDITOR
            if (webView != null)
            {
                try
                {
                    if (useRegex)
                    {
                        webView.AddDownloadMIMEType(mimeType, UniWebViewDownloadMatchingType.RegularExpression);
                        Debug.Log($"[WEBVIEW] Added regex download MIME type: {mimeType}");
                    }
                    else
                    {
                        webView.AddDownloadMIMEType(mimeType);
                        Debug.Log($"[WEBVIEW] Added exact download MIME type: {mimeType}");
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"[WEBVIEW] Error adding download MIME type: {e.Message}");
                }
            }
#endif
		}

		private void WebView_OnMessageReceived(UniWebView webView, UniWebViewMessage message) {
			//Debug.Log("[WebView] message.Path "+ message.Path);

			//if (message.Path == "downloadImage")
			//{
			//    Debug.Log("[WebView] Received downloadImage message");

			//    if (message.Args.ContainsKey("url"))
			//    {
			//        string url = message.Args["url"];
			//        Debug.Log("[WebView] Image URL: " + url);

			//        StartCoroutine(DownloadAndSaveToDownloadsFolder(url));
			//    }
			//    else
			//    {
			//        Debug.LogWarning("[WebView] downloadImage message received without 'url' parameter");
			//    }
			//}
			//else
			//{
			//    Debug.Log("[WebView] Received message with unknown path: " + message.Path);
			//}

		}

		IEnumerator DownloadAndSaveToDownloadsFolder(string imageUrl) {
			UnityWebRequest request = UnityWebRequest.Get(imageUrl);
			yield return request.SendWebRequest();

			if (request.result != UnityWebRequest.Result.Success) {
				Debug.LogError("Image download failed: " + request.error);
				yield break;
			}

			byte[] imageData = request.downloadHandler.data;
			string fileName = "Image_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png";
			string fullPath = "";

#if UNITY_ANDROID && !UNITY_EDITOR
    // Get Downloads directory
    using (AndroidJavaClass env = new AndroidJavaClass("android.os.Environment"))
    {
        AndroidJavaObject downloadsDir = env.CallStatic<AndroidJavaObject>("getExternalStoragePublicDirectory", env.GetStatic<string>("DIRECTORY_DOWNLOADS"));
        fullPath = Path.Combine(downloadsDir.Call<string>("getAbsolutePath"), fileName);
    }

    // Save the image
    File.WriteAllBytes(fullPath, imageData);

    // Trigger media scanner
    using (AndroidJavaClass mediaScanner = new AndroidJavaClass("android.media.MediaScannerConnection"))
    using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
    {
        AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
        mediaScanner.CallStatic("scanFile", activity, new string[] { fullPath }, null, null);
    }

    Debug.Log("Image saved to Downloads: " + fullPath);
#else
			Debug.Log("Simulated download path: " + fullPath);
#endif
		}

		void SetupEventHandlers() {
			if (webView == null) return;

			webView.OnPageFinished += OnPageFinished;
			webView.OnPageStarted += OnPageStarted;
			webView.OnLoadingErrorReceived += OnLoadingError;
			webView.OnFileDownloadStarted += OnDownloadStarted;
			webView.OnFileDownloadFinished += OnDownloadFinished;
			webView.OnOrientationChanged += OnOrientationChanged;
			webView.OnShouldClose += OnShouldClose;
			webView.OnMessageReceived += WebView_OnMessageReceived;
		}

		private bool OnShouldClose(UniWebView webView) {
			Debug.Log($"[WEBVIEW] OnShouldClose triggered");
			StartCoroutine(DelayedHide()); // Use coroutine to avoid immediate destruction
			return true;
		}

		private void OnLoadingError(UniWebView webView, int errorCode, string errorMessage, UniWebViewNativeResultPayload payload) {
			Debug.LogError($"[WEBVIEW] OnLoadingError: {errorMessage} (Code: {errorCode})");
		}

		void OnPageFinished(UniWebView webView, int statusCode, string url) {
			Debug.Log($"[WEBVIEW] Page loaded: {url} (Status: {statusCode})");
		}

		void OnPageStarted(UniWebView webView, string url) {
			Debug.Log($"[WEBVIEW] Page loading: {url}");
		}

		void OnDownloadStarted(UniWebView webView, string remoteUrl, string fileName) {
			Debug.Log($"[WEBVIEW] Download started: {fileName} remoteUrl: {remoteUrl}");
#if UNITY_ANDROID && !UNITY_EDITOR
            // On Android, handle the download manually
            StartCoroutine(DownloadAndSaveToDownloadsFolder(remoteUrl));
#elif UNITY_IOS && !UNITY_EDITOR
            // On iOS, UniWebView handles the download automatically
            Debug.Log("[WEBVIEW] iOS will handle the download automatically");
#endif
		}

		void OnDownloadFinished(UniWebView webView, int errorCode, string remoteUrl, string diskPath) {
			if (errorCode == 0) {
				Debug.Log($"[WEBVIEW] Download completed successfully");
				Debug.Log($"[WEBVIEW] From: {remoteUrl}");
				Debug.Log($"[WEBVIEW] To: {diskPath}");

#if UNITY_IOS && !UNITY_EDITOR
                Debug.Log("[WEBVIEW] File downloaded on iOS - user will be prompted to choose where to save it");
#elif UNITY_ANDROID && !UNITY_EDITOR

                if (diskPath.StartsWith("content://"))
                {
                    Debug.Log("[WEBVIEW] File downloaded to Android Downloads folder (content URI)");
                }
                else
                {
                    Debug.Log($"[WEBVIEW] File name: {System.IO.Path.GetFileName(diskPath)}");
                }
#endif
			} else {
				Debug.LogError($"[WEBVIEW] Download error: {errorCode}");
#if UNITY_IOS && !UNITY_EDITOR
                // iOS error codes are usually NSURLError codes
                Debug.LogError($"[WEBVIEW] iOS NSURLError code: {errorCode}");
#elif UNITY_ANDROID && !UNITY_EDITOR
                // Android error codes start with ERROR_
                Debug.LogError($"[WEBVIEW] Android DownloadManager error: {errorCode}");
#endif
			}
		}

		void OnOrientationChanged(UniWebView webView, ScreenOrientation orientation) {
			if (webView != null) {
				// Use StartCoroutine to delay frame update
				_ = StartCoroutine(DelayedFrameUpdate());
			}
		}

		private IEnumerator DelayedFrameUpdate() {
			yield return new WaitForEndOfFrame();
			if (webView != null) {
				webView.Frame = new Rect(0, 0, Screen.width, Screen.height);
			}
		}

		public void ShowWebView(string url) {
			if (isTransitioning) {
				Debug.LogWarning("[WEBVIEW] Already transitioning, ignoring show request");
				return;
			}

			if (string.IsNullOrEmpty(url)) {
				Debug.LogError("[WEBVIEW] URL is null or empty");
				return;
			}

			_ = StartCoroutine(ShowWebViewCoroutine(url));
		}

		private IEnumerator ShowWebViewCoroutine(string url) {
			isTransitioning = true;

			// Wait a frame to ensure UI is stable
			yield return new WaitForEndOfFrame();

			// Create webview if it doesn't exist or isn't initialized
			if (webView == null || !isInitialized) {
				CreateWebView();
				yield return new WaitForEndOfFrame(); // Wait for creation to complete
			}

			bool success = false;
			try {
				if (webView != null && isInitialized) {
					signalManager?.SendSignal(new TempleTransition(true));

					// Load URL first
					webView.Load(url);
					success = true;
				} else {
					Debug.LogError("[WEBVIEW] Failed to create or initialize WebView");
				}

				webView.OnMessageReceived += (view, message) => {
					if (message.Path.Equals("ShareText")) {
						var messageData = message.Args["data"];
#if UNITY_IOS
            // iOS-specific code here
#elif UNITY_ANDROID
						ShareText(messageData);
#endif
					}
				};
			} catch (Exception e) {
				Debug.LogError($"[WEBVIEW] Error showing WebView: {e.Message}");
			}

			if (success) {
				// Wait a bit before showing to allow loading to start
				yield return YieldInstructionPool.WaitForSecondsPooled(0.1f);

				try {
					// Show without animation to avoid rendering conflicts
					webView.Show(false, UniWebViewTransitionEdge.None, 0f, OnShown);
					isVisible = true;

					if (webViewControls != null)
						webViewControls.SetActive(true);

					Debug.Log($"[WEBVIEW] Showing WebView: {url}");
				} catch (Exception e) {
					Debug.LogError($"[WEBVIEW] Error displaying WebView: {e.Message}");
				}
			}

			isTransitioning = false;
		}

		private void OnShown() {
			Debug.Log($"[WEBVIEW] OnShown completed");
		}

		public void HideWebView() {
			if (isTransitioning) {
				Debug.LogWarning("[WEBVIEW] Already transitioning, ignoring hide request");
				return;
			}

			StartCoroutine(DelayedHide());
		}

		private IEnumerator DelayedHide() {
			isTransitioning = true;

			signalManager?.SendSignal(new TempleTransition(false));

			if (webView != null) {
				// Hide controls immediately
				if (webViewControls != null)
					webViewControls.SetActive(false);

				try {
					// Unsubscribe events before hiding
					UnSubscribeWebView();

					// Hide without animation to avoid rendering conflicts
					webView.Hide(false, UniWebViewTransitionEdge.None, 0f, OnHidden);
					isVisible = false;

					Debug.Log("[WEBVIEW] WebView hide initiated");
				} catch (Exception e) {
					Debug.LogError($"[WEBVIEW] Error hiding WebView: {e.Message}");
				}
			}

			// Short wait before destroying
			yield return YieldInstructionPool.WaitForSecondsPooled(0.1f);

			DestroyWebView();
			isTransitioning = false;
		}

		private void OnHidden() {
			Debug.Log($"[WEBVIEW] OnHidden completed");
		}

		private void DestroyWebView() {
			if (webView != null) {
				try {
					UnSubscribeWebView();
					Destroy(webView.gameObject);
					webView = null;
					isInitialized = false;
					Debug.Log("[WEBVIEW] WebView destroyed");
				} catch (Exception e) {
					Debug.LogError($"[WEBVIEW] Error destroying WebView: {e.Message}");
				}
			}
		}

		public bool IsWebViewVisible() {
			return isVisible && !isTransitioning;
		}

		public void GoBack() {
			if (webView != null && webView.CanGoBack && !isTransitioning)
				webView.GoBack();
		}

		public void GoForward() {
			if (webView != null && webView.CanGoForward && !isTransitioning)
				webView.GoForward();
		}

		public void Reload() {
			if (webView != null && !isTransitioning)
				webView.Reload();
		}

		private void UnSubscribeWebView() {
			if (webView != null) {
				try {
					webView.OnPageFinished -= OnPageFinished;
					webView.OnPageStarted -= OnPageStarted;
					webView.OnLoadingErrorReceived -= OnLoadingError;
					webView.OnFileDownloadStarted -= OnDownloadStarted;
					webView.OnFileDownloadFinished -= OnDownloadFinished;
					webView.OnOrientationChanged -= OnOrientationChanged;
					webView.OnShouldClose -= OnShouldClose;
					webView.OnMessageReceived -= WebView_OnMessageReceived;
				} catch (Exception e) {
					Debug.LogError($"[WEBVIEW] Error unsubscribing events: {e.Message}");
				}
			}
		}

		void OnDestroy() {
			DestroyWebView();
		}

		void OnApplicationPause(bool pauseStatus) {
			if (pauseStatus && isVisible) {
				// Hide webview when app is paused to prevent rendering issues
				HideWebView();
			}
		}
	}
}