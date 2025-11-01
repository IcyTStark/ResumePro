using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Extension to the existing DebugMenu to add devotee info popup testing buttons
/// Add this to your existing DebugMenu or create a separate debug panel
/// </summary>
public class DebugMenuExtension : MonoBehaviour
{
    [Header("Debug UI References")]
    [SerializeField] private Button debugShowPunyaInfo;
    [SerializeField] private Button debugShowDevoteeInfo;
    [SerializeField] private Button debugHidePopup;

    [Header("Controller Reference")]
    [SerializeField] private DevoteeInfoPopupController popupController;

    private void Awake()
    {
        // Find popup controller if not assigned
        if (popupController == null)
        {
            popupController = FindFirstObjectByType<DevoteeInfoPopupController>();
        }

        SetupDebugButtons();
    }

    private void SetupDebugButtons()
    {
        if (debugShowPunyaInfo != null)
        {
            debugShowPunyaInfo.onClick.AddListener(DebugShowPunyaInfo);
        }

        if (debugShowDevoteeInfo != null)
        {
            debugShowDevoteeInfo.onClick.AddListener(DebugShowDevoteeInfo);
        }

        if (debugHidePopup != null)
        {
            debugHidePopup.onClick.AddListener(DebugHidePopup);
        }
    }

    /// <summary>
    /// Debug method to show punya info
    /// </summary>
    [ContextMenu("Debug - Show Punya Info")]
    public void DebugShowPunyaInfo()
    {
        if (popupController != null)
        {
            popupController.ShowPunyaInfo();
            Debug.Log("[DEBUG] Showing Punya Info popup");
        }
        else
        {
            Debug.LogError("[DEBUG] PopupController not found!");
        }
    }

    /// <summary>
    /// Debug method to show devotee info
    /// </summary>
    [ContextMenu("Debug - Show Devotee Info")]
    public void DebugShowDevoteeInfo()
    {
        if (popupController != null)
        {
            popupController.ShowDevoteeSpawnInfo();
            Debug.Log("[DEBUG] Showing Devotee Info popup");
        }
        else
        {
            Debug.LogError("[DEBUG] PopupController not found!");
        }
    }

    /// <summary>
    /// Debug method to hide popup
    /// </summary>
    [ContextMenu("Debug - Hide Popup")]
    public void DebugHidePopup()
    {
        if (popupController != null)
        {
            popupController.HidePopup();
            Debug.Log("[DEBUG] Hiding popup");
        }
        else
        {
            Debug.LogError("[DEBUG] PopupController not found!");
        }
    }

    private void OnDestroy()
    {
        if (debugShowPunyaInfo != null)
        {
            debugShowPunyaInfo.onClick.RemoveListener(DebugShowPunyaInfo);
        }

        if (debugShowDevoteeInfo != null)
        {
            debugShowDevoteeInfo.onClick.RemoveListener(DebugShowDevoteeInfo);
        }

        if (debugHidePopup != null)
        {
            debugHidePopup.onClick.RemoveListener(DebugHidePopup);
        }
    }
}