using System;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class KarthikeyaTempleController : GenericAartiScreenController
{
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
        signalManager?.AddListener<OnKarthikeyaVisitButtonClickedSignal>(ShowKarthikeyaTemple);
    }

    private void CleanupSignalListeners()
    {
        signalManager?.RemoveListener<OnKarthikeyaVisitButtonClickedSignal>(ShowKarthikeyaTemple);
    }
    #endregion

    #region Event Handlers
    private void ShowKarthikeyaTemple(OnKarthikeyaVisitButtonClickedSignal menu)
    {
        ShowAartiPopup(TempleType.Karthikyea_Temple);
    }
    #endregion

    #region Temple Setup
    protected override void SetupScreenForTemple(TempleType templeType)
    {
        if (templeType != TempleType.Karthikyea_Temple) return;

        SetupKArthikeyaTemple();
    }

    private void SetupKArthikeyaTemple()
    {
        // Play Ganesha-specific music
        if (feedbackManager != null)
        {
            var clip = aartiMusicClip[Random.Range(0, aartiMusicClip.Length)];
            feedbackManager.PlayMusic(clip);
        }

        SetupKarthikeyaButtons();
    }

    private void SetupKarthikeyaButtons()
    {
        // Hide damaru button for Ganesha
        damaruButton?.gameObject.SetActive(false);
    }

    #endregion

    #region Screen Management
    protected override void DeactivateAllTempleObjects()
    {

    }

    protected override void ResetButtonVisibility()
    {
        base.ResetButtonVisibility();

        // Reset Ganesha-specific button states
        damaruButton?.gameObject.SetActive(true);
    }
    #endregion
}

public class OnKarthikeyaVisitButtonClickedSignal { }

public class OnKarthikeyaRenovationCompletedSignal { }