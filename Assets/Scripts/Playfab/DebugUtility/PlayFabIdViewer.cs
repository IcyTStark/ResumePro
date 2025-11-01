using Nukebox.Games.Playfab.Controller;
using TMPro;
using UnityEngine;

namespace Nukebox.Games.Playfab.DebugUtility
{
    public class PlayFabIdViewer : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI _playFabIdTextTMP;

        private void OnEnable()
        {
            UpdatePlayFabIdDisplay();
        }

        public void CopyPlayFabIdToClipboard()
        {
            var authManager = PlayFabAuthManager.Instance;
            if (authManager == null)
            {
                Debug.LogWarning("PlayFabAuthManager not found");
                return;
            }

            string playFabId = authManager.CurrentPlayFabId;
            if (string.IsNullOrEmpty(playFabId))
            {
                Debug.LogWarning("No PlayFab ID available - user not authenticated");
                return;
            }

            GUIUtility.systemCopyBuffer = playFabId;
            Debug.Log($"PlayFab ID copied to clipboard: {playFabId}");
        }

        public string GetPlayFabId()
        {
            var authManager = PlayFabAuthManager.Instance;
            if (authManager == null)
            {
                return "Auth Manager not found";
            }

            string playFabId = authManager.CurrentPlayFabId;
            if (string.IsNullOrEmpty(playFabId))
            {
                return "Not authenticated";
            }

            return playFabId;
        }

        public void UpdatePlayFabIdDisplay()
        {
            string playFabId = GetPlayFabId();           

            if (_playFabIdTextTMP != null)
            {
                _playFabIdTextTMP.text = "User ID: " + playFabId;
            }
        }

        public void RefreshAndCopy()
        {
            UpdatePlayFabIdDisplay();
            CopyPlayFabIdToClipboard();
        }
    }
}
