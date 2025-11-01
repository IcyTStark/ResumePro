using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;
using Nukebox.Games.Core;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.CurrencyManager.Utilities;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Ads.Core;
using Random = UnityEngine.Random;
using Cysharp.Threading.Tasks;

public class GenericAartiScreenController : MonoBehaviour
{
    #region Static Properties
    public static bool DoingAarti { get; protected set; } = false;
    #endregion

    #region Serialized Fields
    [Header("Audio References")]
    [SerializeField] protected AudioClip[] aartiMusicClip;
    [SerializeField] protected AudioClip mainGameMusic;

    [Header("UI Buttons")]
    [SerializeField] protected Button shankhButton;
    [SerializeField] protected Button damaruButton;
    [SerializeField] protected Button bellButton;
    [SerializeField] protected Button flowerButton;
    [SerializeField] protected Button colorsButton;
    [SerializeField] protected Button closeButton;

    [SerializeField] protected Button bellOne;
    [SerializeField] protected Button bellTwo;

    [Header("Particle Systems")]
    [SerializeField] protected ParticleSystem flowerParticleSystem;
    [SerializeField] protected ParticleSystem colorParticleSystem;
    [SerializeField] protected ParticleSystem colorTwoParticleSystem;

    [Header("Screen Management")]
    [SerializeField] protected GameObject popUpParent;
    [SerializeField] protected GameObject fxObject;
    [SerializeField] protected GameObject buttonsUnderSafeArea;

    [Header("Economy")]
    [SerializeField] protected AartiScreenConfig aartiScreenConfig;
    [SerializeField] protected RectTransform spawnerTransform;
    [SerializeField] protected EconomyConfig economyConfig;
    [SerializeField] protected PunyaFlyBy punyaPrefab;
    #endregion

    #region Protected Fields
    protected FeedbackManager feedbackManager;
    protected ISignalManager signalManager;
    protected FTUEManager ftueManager;
    protected TempleBoosterManager templeBoosterManager;
    protected Coroutine earnPunyaCoroutine;
    protected TempleType currentTempleType;

    // Punya earning state
    protected float elapsedTime = 0f;
    protected bool hasStartedEarning = false;

    #endregion

    #region Unity Lifecycle
    protected virtual void Awake()
    {
        InitializeServices();
        SetupButtonListeners();
    }

    protected virtual void OnDestroy()
    {
        CleanupCoroutines();
    }
    #endregion

    #region Initialization
    protected virtual void InitializeServices()
    {
        feedbackManager = ServiceLocator.GetService<FeedbackManager>();
        signalManager = ServiceLocator.GetService<ISignalManager>();
        ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
    }

    protected virtual void SetupButtonListeners()
    {
        shankhButton?.onClick.AddListener(() => PlayInstrumentSFX("Shanhk"));
        damaruButton?.onClick.AddListener(() => PlayInstrumentSFX("Damru"));
        bellButton?.onClick.AddListener(() => PlayInstrumentSFX("Ghanti"));
        bellOne?.onClick.AddListener(() => PlayInstrumentSFX("Bell"));
        bellTwo?.onClick.AddListener(() => PlayInstrumentSFX("Bell"));
        flowerButton?.onClick.AddListener(OnFlowerButtonClick);
        colorsButton?.onClick.AddListener(OnColorButtonClick);
        closeButton?.onClick.AddListener(OnCloseButtonClick);
    }
    #endregion

    #region Button Event Handlers
    protected virtual void PlayInstrumentSFX(string clipName)
    {
        feedbackManager?.PlayAudioClipOneShot(clipName);
    }

    protected virtual void OnFlowerButtonClick()
    {
        PlayInstrumentSFX("Flower Bestow");
        PlayParticleEffect(flowerParticleSystem);
    }

    protected virtual void OnColorButtonClick()
    {
        PlayInstrumentSFX("Flower Bestow");
        PlayParticleEffect(colorParticleSystem);
        PlayParticleEffect(colorTwoParticleSystem);
    }

    protected virtual void OnCloseButtonClick()
    {
        HideAartiPopup();
    }

    protected virtual void PlayParticleEffect(ParticleSystem particleSystem)
    {
        if (particleSystem == null) return;

        if (!particleSystem.isPlaying)
            particleSystem.Play();
        else
            particleSystem.Emit(1);
    }
    #endregion

    #region Screen Management
    protected virtual void ShowAartiPopup(TempleType templeType)
    {
        templeBoosterManager ??= ServiceLocator.GetService<TempleBoosterManager>();

        currentTempleType = templeType;
        DoingAarti = true;

        SetupScreenForTemple(templeType);
        ActivateAartiUI();
        StartPunyaEarning();
        TrackTempleVisit();

        signalManager?.SendSignal(new TempleTransition(true));
    }

    protected virtual void SetupScreenForTemple(TempleType templeType)
    {
        // Override in derived classes for specific temple setup
    }

    protected virtual void ActivateAartiUI()
    {
        AdsManager.Instance?.HideBanner();
        popUpParent?.SetActive(true);
        buttonsUnderSafeArea?.SetActive(true);
        fxObject?.SetActive(true);
    }

    protected virtual void HideAartiPopup()
    {
        DoingAarti = false;

        DeactivateAartiUI();
        LogAartiAnalytics();
        ResetAartiState();

        signalManager?.SendSignal(new TempleTransition(false));
        signalManager?.SendSignal(new ComeBackAarthiEvent());
    }

    protected virtual void DeactivateAartiUI()
    {
#if IronSourceProvider
        AdsManager.Instance?.ShowAd("banner");
#endif
        templeBoosterManager ??= ServiceLocator.GetService<TempleBoosterManager>();
        var isAartiActive = templeBoosterManager?.IsAartiActive() ?? false;

        if (!isAartiActive)
        {
            feedbackManager?.StopAarthi();
            feedbackManager?.PlayMusic(mainGameMusic);
        }

        popUpParent?.SetActive(false);
        fxObject?.SetActive(false);
        buttonsUnderSafeArea?.SetActive(false);

        DeactivateAllTempleObjects();
    }

    protected virtual void DeactivateAllTempleObjects()
    {
        // Override in derived classes to deactivate specific temple objects
    }
#endregion

    #region Punya Earning System
    protected virtual void StartPunyaEarning()
    {
        if (ShouldStartPunyaEarning())
        {
            earnPunyaCoroutine = StartCoroutine(EarnPunyaRoutine());
        }
    }

    protected virtual bool ShouldStartPunyaEarning()
    {
        return ftueManager != null && ftueManager.IsSequenceCompleted("sequence7");
    }

    protected virtual IEnumerator EarnPunyaRoutine()
    {
        while (DoingAarti)
        {
            elapsedTime += Time.deltaTime;

            var timeToWait = templeBoosterManager.IsAartiActive() == true ? 0 : aartiScreenConfig.DelayedStartTime;

            if (!hasStartedEarning && elapsedTime >= timeToWait)
            {
                hasStartedEarning = true;
            }

            if (hasStartedEarning)
            {
                yield return StartCoroutine(ProcessPunyaReward());
            }
            else
            {
                yield return null;
            }
        }
    }

    protected virtual IEnumerator ProcessPunyaReward()
    {
        int punyaPerSecond = economyConfig?.ReturnAartiReward() ?? 0;

        if(!templeBoosterManager.IsAartiActive())
            EconomyManager.Instance?.AddCurrency(Nukebox.Games.CurrencySystem.Enum.CurrencyType.punya, punyaPerSecond);

        SpawnPunyaVisual(punyaPerSecond);

        yield return YieldInstructionPool.WaitForSecondsPooled(1f);
    }

    protected virtual void SpawnPunyaVisual(float punyaAmount)
    {
        if (punyaPrefab == null || spawnerTransform == null) return;

        Vector2 spawnPosition = GetRandomPositionInRect(spawnerTransform);
        GameObject obj = SimplePool.Spawn(punyaPrefab.gameObject, spawnPosition, Quaternion.identity, spawnerTransform);

        // Get the PunyaFlyBy component
        PunyaFlyBy punyaVisual = obj.GetComponent<PunyaFlyBy>();
        if (punyaVisual == null)
            return;

        var cost = new MantissaExponent(punyaAmount, 0);
        string formattedAmount = NumberFormatter.Format(cost, NumberFormatMode.Indian);
        punyaVisual.Initialize(formattedAmount,false);

        DespawnAfterDelayAsync(obj, 2.1f).Forget();
    }

    private async UniTaskVoid DespawnAfterDelayAsync(GameObject obj, float delay)
    {
        await UniTask.Delay(TimeSpan.FromSeconds(delay), ignoreTimeScale: false);
        if (obj != null && obj.activeInHierarchy)
            SimplePool.Despawn(obj);
    }

    protected virtual Vector2 GetRandomPositionInRect(RectTransform rectTransform)
    {
        Rect rect = rectTransform.rect;

        float randomX = Random.Range(rect.x, rect.x + rect.width);
        float randomY = Random.Range(rect.y, rect.y + rect.height);
        Vector2 localPosition = new Vector2(randomX, randomY);

        return rectTransform.TransformPoint(localPosition);
    }
    #endregion

    #region Analytics and Data Management
    protected virtual void TrackTempleVisit()
    {
        try
        {
            SaveSystemHelper.Analytics.ModifyData(d => d.totalTempleVisits++);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }
    }

    protected virtual void LogAartiAnalytics()
    {
        if (ftueManager != null && !ftueManager.IsSequenceCompleted("sequence8"))
        {
            string templeName = GetTempleNameForAnalytics(currentTempleType);
            float timeInMinutes = (float)TimeConverter.ConvertSecondsToMinutes(elapsedTime);

            AnalyticsManager.Instance?.LogEvent(
                AnalyticsEventNames.Aarti,
                AnalyticsProviders.Firebase,
                new AnalyticsParameter(AnalyticsParameterNames.Mandir, templeName),
                new AnalyticsParameter(AnalyticsParameterNames.TimeSpent, timeInMinutes)
            );
        }
    }

    protected virtual string GetTempleNameForAnalytics(TempleType templeType)
    {
        return templeType switch
        {
            TempleType.Shiv_Temple => "Shiva",
            TempleType.Ganesh_Temple => "Ganesha",
            TempleType.Rath_Yatra => "Rathyatra",
            _ => "Unknown"
        };
    }
    #endregion

    #region State Reset
    protected virtual void ResetAartiState()
    {
        elapsedTime = 0f;
        hasStartedEarning = false;

        CleanupCoroutines();
        ResetButtonVisibility();
    }

    protected virtual void ResetButtonVisibility()
    {
        // Reset to default button visibility - override in derived classes if needed
        bellButton?.gameObject.SetActive(true);
        damaruButton?.gameObject.SetActive(true);
        colorsButton?.gameObject.SetActive(false);
    }

    protected virtual void CleanupCoroutines()
    {
        if (earnPunyaCoroutine != null)
        {
            StopCoroutine(earnPunyaCoroutine);
            earnPunyaCoroutine = null;
        }
    }
    #endregion
}