using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Utils.Signals;
using Utils.ServiceLocator;
using Nukebox.Games.GameSaveSystem.Data;

public class GaneshaTempleController : GenericAartiScreenController
{
    [Header("Ganesha Temple Specific")]
    [SerializeField] private GameObject ganeshaObject;

    [Header("Level-Based Visual Images")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image deityImage;
    [SerializeField] private Image decorationImage;

    [Header("Visual Configuration")]
    [SerializeField] private GaneshaVisualConfig visualConfig;

    #region Unity Lifecycle
    protected override void Awake()
    {
        base.Awake();
        SetupSignalListeners();
    }

    private void Start()
    {
        UpdateVisuals();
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
        signalManager?.AddListener<OnGaneshaVisitButtonClickedSignal>(ShowGaneshaScreen);
        signalManager?.AddListener<OnGaneshaRenovationCompletedSignal>(OnRenovationCompleted);
    }

    private void CleanupSignalListeners()
    {
        signalManager?.RemoveListener<OnGaneshaVisitButtonClickedSignal>(ShowGaneshaScreen);
        signalManager?.RemoveListener<OnGaneshaRenovationCompletedSignal>(OnRenovationCompleted);
    }
    #endregion

    #region Event Handlers
    private void ShowGaneshaScreen(OnGaneshaVisitButtonClickedSignal signal)
    {
        UpdateVisuals();
        ShowAartiPopup(TempleType.Ganesh_Temple);
    }

    private void OnRenovationCompleted(OnGaneshaRenovationCompletedSignal signal)
    {
        UpdateVisuals();
    }
    #endregion

    #region Temple Setup
    protected override void SetupScreenForTemple(TempleType templeType)
    {
        if (templeType != TempleType.Ganesh_Temple) return;

        SetupGaneshScreen();
    }

    private void SetupGaneshScreen()
    {
        // Play Ganesha-specific music
        if (feedbackManager != null)
        {
            var clip = aartiMusicClip[Random.Range(0, aartiMusicClip.Length)];
            feedbackManager.PlayMusic(clip);
        }
        // Setup objects
        if(ganeshaObject != null)
            ganeshaObject.SetActive(true);

        // Setup Ganesha-specific button visibility
        SetupGaneshaButtons();

        // Update visuals based on facility level
        UpdateVisuals();
    }

    private void SetupGaneshaButtons()
    {
        // Hide damaru button for Ganesha
        damaruButton?.gameObject.SetActive(false);
    }
    #endregion

    #region Visual Management
    private void UpdateVisuals()
    {
        if (visualConfig == null) return;

        int facilityLevel = GetFacilityLevel();
        var visuals = visualConfig.GetVisualsForLevel(facilityLevel);

        if (visuals == null) return;

        // Update the 3 images
        if (backgroundImage != null && visuals.backgroundImage != null)
            backgroundImage.sprite = visuals.backgroundImage;

        if (deityImage != null && visuals.deityImage != null)
            deityImage.sprite = visuals.deityImage;

        if (decorationImage != null && visuals.decorationImage != null)
            decorationImage.sprite = visuals.decorationImage;
    }

    private int GetFacilityLevel()
    {
        var ganeshaData = SaveSystemHelper.Facilities.Data.ganeshaSaveData;
        return 1 + ganeshaData.completedRenovations.Count;
    }
    #endregion

    #region Screen Management
    protected override void DeactivateAllTempleObjects()
    {
        if(ganeshaObject != null)
            ganeshaObject.SetActive(false);
    }

    protected override void ResetButtonVisibility()
    {
        base.ResetButtonVisibility();

        // Reset Ganesha-specific button states
        damaruButton?.gameObject.SetActive(true);
    }
    #endregion
}