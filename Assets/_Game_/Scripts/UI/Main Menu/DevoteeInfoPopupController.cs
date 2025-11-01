using PrimaryMeta;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

public class DevoteeInfoPopupController : MonoBehaviour
{
    [Header("Main UI References")]
    [SerializeField] private GameObject canvas_Devotees;
    [SerializeField] private GameObject parentPunya;
    [SerializeField] private GameObject parentDevotees;

    private ISignalManager signalManager;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
        SetupSignalListeners();

        // Hide popup initially
        canvas_Devotees.SetActive(false);
    }

    private void SetupSignalListeners()
    {
        if (signalManager != null)
        {
            signalManager.AddListener<ShowPunyaInfoSignal>(OnShowPunyaInfoSignal);
            signalManager.AddListener<ShowDevoteeSpawnInfoSignal>(OnShowDevoteeSpawnInfoSignal);
            signalManager.AddListener<HideDevoteeInfoPopupSignal>(OnHideDevoteeInfoPopupSignal);
        }
    }

    #region Public Methods

    /// <summary>
    /// Shows the punya information screen
    /// </summary>
    public void ShowPunyaInfo()
    {
        ShowPopup(PopupType.Punya);
    }

    /// <summary>
    /// Shows the devotee spawn information screen
    /// </summary>
    public void ShowDevoteeSpawnInfo()
    {
        ShowPopup(PopupType.Devotees);
    }

    /// <summary>
    /// Hides the popup
    /// </summary>
    public void HidePopup()
    {
        canvas_Devotees.SetActive(false);

        // Unlock camera if needed
        var camera = ServiceLocator.GetService<CameraMovement>();
        camera?.HandleCameraLockState(false);
    }

    #endregion

    #region Private Methods

    private enum PopupType
    {
        Punya,
        Devotees
    }

    private void ShowPopup(PopupType type)
    {
        // Lock camera
        var camera = ServiceLocator.GetService<CameraMovement>();
        camera?.HandleCameraLockState(true);

        // Show main canvas
        canvas_Devotees.SetActive(true);

        // Show appropriate section
        switch (type)
        {
            case PopupType.Punya:
                parentPunya.SetActive(true);
                parentDevotees.SetActive(false);
                break;
            case PopupType.Devotees:
                parentPunya.SetActive(false);
                parentDevotees.SetActive(true);
                break;
        }
    }

    #endregion

    #region Signal Handlers

    private void OnShowPunyaInfoSignal(ShowPunyaInfoSignal signal)
    {
        ShowPunyaInfo();
    }

    private void OnShowDevoteeSpawnInfoSignal(ShowDevoteeSpawnInfoSignal signal)
    {
        ShowDevoteeSpawnInfo();
    }

    private void OnHideDevoteeInfoPopupSignal(HideDevoteeInfoPopupSignal signal)
    {
        HidePopup();
    }

    #endregion

    #region Event Handlers

    private void OnDestroy()
    {
        // Clean up signal listeners
        if (signalManager != null)
        {
            signalManager.RemoveListener<ShowPunyaInfoSignal>(OnShowPunyaInfoSignal);
            signalManager.RemoveListener<ShowDevoteeSpawnInfoSignal>(OnShowDevoteeSpawnInfoSignal);
            signalManager.RemoveListener<HideDevoteeInfoPopupSignal>(OnHideDevoteeInfoPopupSignal);
        }
    }

    #endregion
}