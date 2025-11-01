using UnityEngine;
using Nukebox.Games.IAP;
using Nukebox.Games.GameSaveSystem.Data;

namespace Nukebox.Games.DebugIAP
{
    public class IAPDebugHelper : MonoBehaviour
    {
        [Header("Debug Controls")]
        [SerializeField] private bool showDebugUI = true;
        [SerializeField] private KeyCode toggleDebugKey = KeyCode.F1;

        private bool showUI = false;
        private Vector2 scrollPosition;

        private void Update()
        {
            if (UnityEngine.Input.GetKeyDown(toggleDebugKey))
            {
                showUI = !showUI;
            }
        }

        private void OnGUI()
        {
            if (!showDebugUI || !showUI) return;

            // Create a debug window
            GUILayout.BeginArea(new Rect(10, 10, 400, 500));
            GUILayout.BeginVertical("box");

            GUILayout.Label("IAP Debug Helper", new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold });
            GUILayout.Space(10);

            scrollPosition = GUILayout.BeginScrollView(scrollPosition);

            // Display current status
            GUILayout.Label("Current Status:", new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold });
            GUILayout.Label($"hasReceipt: {UnityIAPAdapter.hasReceipt}");

            var gameData = SaveSystemHelper.GameData.Data;
            if (gameData != null)
            {
                GUILayout.Label($"totalPurchaseDone: {gameData.totalPurchaseDone}");
                GUILayout.Label($"divinityLevel: {gameData.divinityLevel}");
            }
            else
            {
                GUILayout.Label("GameData: NULL");
            }

            var analyticsData = SaveSystemHelper.Analytics.Data;
            if (analyticsData != null)
            {
                GUILayout.Label($"playerLTV: {analyticsData.playerLTV:F2}");
            }
            else
            {
                GUILayout.Label("AnalyticsData: NULL");
            }

            // Check if user is considered a payer
            bool isPayer = UnityIAPAdapter.hasReceipt && gameData?.totalPurchaseDone >= 1;
            GUILayout.Label($"Is Payer: {isPayer}", new GUIStyle(GUI.skin.label)
            {
                normal = { textColor = isPayer ? Color.green : Color.red }
            });

            GUILayout.Space(10);

            // Action buttons
            GUILayout.Label("Debug Actions:", new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold });

            if (GUILayout.Button("Test Restore Purchases"))
            {
                if (UnityIAPAdapterMono.Instance != null)
                {
                    UnityIAPAdapterMono.Instance.IAPManager.RestorePurchases();
                    UnityEngine.Debug.Log("[IAPDebugHelper] Triggered restore purchases");
                }
                else
                {
                    UnityEngine.Debug.LogError("[IAPDebugHelper] UnityIAPAdapterMono.Instance is null");
                }
            }

            if (GUILayout.Button("Simulate Purchase"))
            {
                UnityIAPAdapter.hasReceipt = true;
                if (gameData != null)
                {
                    gameData.totalPurchaseDone = 1;
                }
                UnityEngine.Debug.Log("[IAPDebugHelper] Simulated purchase (hasReceipt = true, totalPurchaseDone = 1)");
            }

            if (GUILayout.Button("Reset Purchase Status"))
            {
                UnityIAPAdapter.hasReceipt = false;
                if (gameData != null)
                {
                    gameData.totalPurchaseDone = 0;
                }
                UnityEngine.Debug.Log("[IAPDebugHelper] Reset purchase status");
            }

            if (GUILayout.Button("Save Game Data"))
            {
                SaveSystemHelper.SaveAllData();
                UnityEngine.Debug.Log("[IAPDebugHelper] Saved game data");
            }

            GUILayout.Space(10);

            // Interstitial Ad Manager Status
            var interstitialManager = FindFirstObjectByType<Nukebox.Games.Ads.InterstitialAdManager>();
            if (interstitialManager != null)
            {
                GUILayout.Label("Interstitial Manager:", new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold });
                GUILayout.Label($"Has Shown First: {interstitialManager.hasShownFirstInterstitial}");

                if (GUILayout.Button("Stop Interstitial Ads"))
                {
                    interstitialManager.StopInterstitialAds();
                    UnityEngine.Debug.Log("[IAPDebugHelper] Stopped interstitial ads");
                }
            }

            GUILayout.Space(10);

            // Instructions
            GUILayout.Label("Instructions:", new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold });
            GUILayout.Label("• Press F1 to toggle this debug window");
            GUILayout.Label("• Use 'Test Restore Purchases' to test real restore");
            GUILayout.Label("• Use 'Simulate Purchase' for testing without real purchase");
            GUILayout.Label("• Check logs for detailed information");

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }
    }
}