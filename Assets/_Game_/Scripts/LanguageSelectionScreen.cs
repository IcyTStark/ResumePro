using System;
using UnityEngine;

using Utils.Signals;
using Utils.ServiceLocator;

using UnityEngine.UI;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Prelude;

public class LanguageSelectionScreen : MonoBehaviour
{
    private ISignalManager signalManager;

    private Action onButtonClickAction;

    [Header("Pop Up Reference: ")]
    [SerializeField] private GameObject popUpGameObject;

    [Header("Button References: ")]
    [SerializeField] private Button hindiButton;
    [SerializeField] private Button englishButton;
    [SerializeField] private GameObject preludePageViewer;

    [SerializeField] private Animator animator;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();

        AssignButtonReference();
    }

    private void AssignButtonReference()
    {
        hindiButton.onClick.AddListener(SetHindiAsLanguage);

        englishButton.onClick.AddListener(SetEnglishAsLanguage);
    }

    private void SetHindiAsLanguage()
    {
        var language = Nukebox.Games.Localization.Core.Language.Hindi;
        Debug.Log($"[LanguageSelection] Setting Hindi. isFirstTimeUser(before)={{SaveManager.Instance.SaveData.preferenceSaveData.isFirstTimeUser}}, savedLanguage(before)={{SaveManager.Instance.SaveData.preferenceSaveData.savedLanguage}}");
        LocalizationManager.Instance.LanguageProvider.SetLanguage(language);
        SaveSystemHelper.Preferences.ModifyData(d=>d.isFirstTimeUser=false);
        onButtonClickAction?.Invoke();
        SaveSystemHelper.SaveAllDataAsync();
        ClosePopUp();
        AnalyticsManager.Instance.LogEvent("ftue_0_language_selection_hindi", providerType:AnalyticsProviders.Firebase);

    }

    private void SetEnglishAsLanguage()
    {
        var language = Nukebox.Games.Localization.Core.Language.English;
        Debug.Log($"[LanguageSelection] Setting English. isFirstTimeUser(before)={{SaveManager.Instance.SaveData.preferenceSaveData.isFirstTimeUser}}, savedLanguage(before)={{SaveManager.Instance.SaveData.preferenceSaveData.savedLanguage}}");
        LocalizationManager.Instance.LanguageProvider.SetLanguage(language);
        SaveSystemHelper.Preferences.ModifyData(d => d.isFirstTimeUser = false);
        onButtonClickAction?.Invoke();
        SaveSystemHelper.SaveAllDataAsync();
        ClosePopUp();
        AnalyticsManager.Instance.LogEvent("ftue_0_language_selection_english", providerType: AnalyticsProviders.Firebase);

    }


    private void OnEnable()
    {
        signalManager.AddListener<OpenLanguagePopUpSignal>(InitializeAndOpen);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<OpenLanguagePopUpSignal>(InitializeAndOpen);
    }

    private void InitializeAndOpen(OpenLanguagePopUpSignal signal)
    {
        onButtonClickAction = signal.onButtonClickActionSignal;

        animator.SetTrigger("In");

        popUpGameObject.SetActive(true);
    }

    private void ClosePopUp()
    {
        popUpGameObject.SetActive(false);
        //preludePageViewer.gameObject.SetActive(true);
    }

    private void OnDestroy()
    {
        hindiButton.onClick.RemoveListener(SetHindiAsLanguage);

        englishButton.onClick.RemoveListener(SetEnglishAsLanguage);
    }
}

public class OpenLanguagePopUpSignal
{
    public Action onButtonClickActionSignal;
}
