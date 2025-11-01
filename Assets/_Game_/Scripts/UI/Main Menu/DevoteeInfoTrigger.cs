using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Simple trigger to show devotee info popups from UI buttons
/// </summary>
public class DevoteeInfoTrigger : MonoBehaviour
{
    [Header("Popup Controller")]
    [SerializeField] private DevoteeInfoPopupController popupController;

    private void Awake()
    {
        // Find popup controller if not assigned
        if (popupController == null)
        {
            popupController = FindFirstObjectByType<DevoteeInfoPopupController>();
        }
    }

    /// <summary>
    /// Show punya information popup - call this from UI buttons
    /// </summary>
    public void ShowPunyaInfo()
    {
        if (popupController != null)
        {
            popupController.ShowPunyaInfo();
        }
        else
        {
            Debug.LogWarning("[DevoteeInfoTrigger] PopupController not found!");
        }
    }

    /// <summary>
    /// Show devotee spawn information popup - call this from UI buttons
    /// </summary>
    public void ShowDevoteeInfo()
    {
        if (popupController != null)
        {
            popupController.ShowDevoteeSpawnInfo();
        }
        else
        {
            Debug.LogWarning("[DevoteeInfoTrigger] PopupController not found!");
        }
    }

    /// <summary>
    /// Hide popup - call this from UI buttons
    /// </summary>
    public void HidePopup()
    {
        if (popupController != null)
        {
            popupController.HidePopup();
        }
        else
        {
            Debug.LogWarning("[DevoteeInfoTrigger] PopupController not found!");
        }
    }
}