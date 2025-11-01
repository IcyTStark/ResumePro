using UnityEngine;
using UnityEngine.UI;
using Utils.Signals;
using Utils.ServiceLocator;
using Nukebox.Games.Core;
using Nukebox.Games.StaticCoroutineScheduler;

public class ShivaTempleController : GenericAartiScreenController
{
    [Header("Shiva Temple Specific")]
    [SerializeField] private GameObject shivaObject;
    [SerializeField] private GameObject leaveButton;
    [Header("Background Images")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Sprite shivaBackground;
    private Canvas leaveButtonCanvas;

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

    private void OnEnable()
    {
    }
    #endregion

    #region Signal Management
    private void SetupSignalListeners()
    {
        signalManager?.AddListener<OpenAaratiMenu>(OnShowAartiPopup);
        FTUEManager.SignalBus += OnFirstFTUECompleted;
    }

    private void CleanupSignalListeners()
    {
        signalManager?.RemoveListener<OpenAaratiMenu>(OnShowAartiPopup);
        FTUEManager.SignalBus -= OnFirstFTUECompleted;
    }
    #endregion

    #region Event Handlers
    private void OnShowAartiPopup(OpenAaratiMenu menu)
    {
        if (menu.templeType == TempleType.Shiv_Temple)
        {
            ShowAartiPopup(menu.templeType);
        }
    }

    private void OnFirstFTUECompleted(string signalId)
    {
        if (signalId != "welcome_end") return;

        FTUEManager.SignalBus -= OnFirstFTUECompleted;

        var openAartiSignal = new OpenAaratiMenu { templeType = TempleType.Shiv_Temple };
        OnShowAartiPopup(openAartiSignal);
    }
    #endregion

    #region Temple Setup
    protected override void SetupScreenForTemple(TempleType templeType)
    {
        if (templeType != TempleType.Shiv_Temple) return;

        SetupShivaScreen();
    }

    private void SetupShivaScreen()
    {
            var clip = aartiMusicClip[Random.Range(0, aartiMusicClip.Length)];
        // Play Shiva-specific music
        feedbackManager?.PlayAarthi(clip);

        // Setup background
        if (backgroundImage != null && shivaBackground != null)
        {
            backgroundImage.sprite = shivaBackground;
        }

        ForceLeaveButtonCanvas();

        // Setup Shiva object
        shivaObject?.SetActive(true);
    }

    protected override bool ShouldStartPunyaEarning()
    {
        // For Shiva temple, don't start punya earning during FTUE
        return ftueManager != null && ftueManager.IsSequenceCompleted("sequence7");
    }
    #endregion

    #region Screen Management
    protected override void DeactivateAllTempleObjects()
    {
        shivaObject?.SetActive(false);
    }
    #endregion


    #region Leave Button Canvas Override
    private void ForceLeaveButtonCanvas()
    {
        if (leaveButton == null) return;

        if (leaveButton.TryGetComponent(out leaveButtonCanvas))
        {
            //   leaveButtonCanvas.overrideSorting = false;
            StaticCoroutineScheduler.Schedule(() =>
            leaveButtonCanvas.overrideSorting = false, 0.5f);
        }

        Debug.Log($"[ShivaTemple] Leave button canvas forced overrideSorting = true on {leaveButton.name}");
    }
    #endregion
}