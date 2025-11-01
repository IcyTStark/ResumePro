using UnityEngine;
using UnityEngine.UI;
using Utils.Signals;

public class RathyatraTempleController : GenericAartiScreenController
{
    [Header("Rathyatra Temple Specific")]
    [SerializeField] private GameObject rathyatraObject;
    
    [Header("Background Images")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Sprite rathyatraBackground;

    #region Unity Lifecycle
    protected override void Awake()
    {
        base.Awake();
        SetupSignalListeners();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        CleanupSignalListeners();
    }
    #endregion

    #region Signal Management
    private void SetupSignalListeners()
    {
        signalManager?.AddListener<OpenAaratiMenu>(OnShowAartiPopup);
    }

    private void CleanupSignalListeners()
    {
        signalManager?.RemoveListener<OpenAaratiMenu>(OnShowAartiPopup);
    }
    #endregion

    #region Event Handlers
    private void OnShowAartiPopup(OpenAaratiMenu menu)
    {
        if (menu.templeType == TempleType.Rath_Yatra)
        {
            ShowAartiPopup(menu.templeType);
        }
    }
    #endregion

    #region Temple Setup
    protected override void SetupScreenForTemple(TempleType templeType)
    {
        if (templeType != TempleType.Rath_Yatra) return;

        SetupRathyatraScreen();
    }

    private void SetupRathyatraScreen()
    {
        // Setup background
        if (backgroundImage != null && rathyatraBackground != null)
        {
            backgroundImage.sprite = rathyatraBackground;
        }

            var clip = aartiMusicClip[Random.Range(0, aartiMusicClip.Length)];
        // Play Rathyatra-specific music
        feedbackManager?.PlayMusic(clip);

        // Setup objects
        rathyatraObject?.SetActive(true);

        // Setup Rathyatra-specific button visibility
        SetupRathyatraButtons();
    }

    private void SetupRathyatraButtons()
    {
        // Hide bell button for Rathyatra
        bellButton?.gameObject.SetActive(false);
        
        // Show colors button for Rathyatra
        colorsButton?.gameObject.SetActive(true);
    }
    #endregion

    #region Screen Management
    protected override void DeactivateAllTempleObjects()
    {
        rathyatraObject?.SetActive(false);
    }

    protected override void ResetButtonVisibility()
    {
        // Reset button visibility to default state
        bellButton?.gameObject.SetActive(true);
        damaruButton?.gameObject.SetActive(true);
        colorsButton?.gameObject.SetActive(false);
    }
    #endregion
}