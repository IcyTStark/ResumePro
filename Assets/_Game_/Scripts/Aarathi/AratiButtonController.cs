using System;
using System.Collections;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Core;
using Nukebox.Games.CurrencyManager.Utilities;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;
using Random = UnityEngine.Random;

namespace Nukebox.Games.Aarathi
{
    public class AratiButtonController : MonoBehaviour
    {
        #region Static Properties
        public static bool DoingAarti { get; private set; } = false;
        #endregion

        #region Serialized Fields
        [Header("Audio")]
        [SerializeField] private AudioClip aaratiMusic;
        [SerializeField] private AudioClip ganeshAartiMusic;
        [SerializeField] private AudioClip mainGameMusic;
        [SerializeField] private AudioClip rathyatraMusic;

        [Header("UI Buttons")]
        [SerializeField] private Button shankhButton;
        [SerializeField] private Button damaruButton;
        [SerializeField] private Button bellButton;
        [SerializeField] private Button flowerButton;
        [SerializeField] private Button colorsButton;
        [SerializeField] private Button leaveButton;

        [Header("Background")]
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Sprite shivBackground;
        [SerializeField] private Sprite ganeshBackground;
        [SerializeField] private Sprite rathyatraBackground;

        [Header("Temple Objects - Shiva")]
        [SerializeField] private GameObject shivaObject;
        [SerializeField] private GameObject shivaFX;
        [SerializeField] private GameObject lingaParent;
        [SerializeField] private Sprite shivaLing;

        [Header("Temple Objects - Ganesh")]
        [SerializeField] private GameObject ganeshObject;

        [Header("Temple Objects - Rathyatra")]
        [SerializeField] private GameObject rathyatraObject;

        [Header("Particle Systems")]
        [SerializeField] private ParticleSystem flowerParticleSystem;
        [SerializeField] private ParticleSystem colorParticleSystem;
        [SerializeField] private ParticleSystem colorTwoParticleSystem;

        [Header("Screen Management")]
        [SerializeField] private GameObject popUpParent;
        [SerializeField] private GameObject fxObject;
        [SerializeField] private GameObject buttonsUnderSafeArea;

        [Header("Economy")]
        [SerializeField] private AartiScreenConfig aartiScreenConfig;
        [SerializeField] private RectTransform spawnerTransform;
        [SerializeField] private EconomyConfig economyConfig;
        [SerializeField] private PunyaFlyBy punyaPrefab;
        #endregion

        #region Private Fields
        private FeedbackManager feedbackManager;
        private ISignalManager signalManager;
        private FTUEManager ftueManager;
        private TempleBoosterManager templeBoosterManager;
        private Coroutine earnPunyaCoroutine;
        private TempleType currentTempleType;

        // Punya earning state
        private float elapsedTime = 0f;
        private bool hasStartedEarning = false;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            InitializeServices();
            SetupButtonListeners();
            SetupSignalListeners();
        }

        private void OnDestroy()
        {
            CleanupSignalListeners();
        }
        #endregion

        #region Initialization
        private void InitializeServices()
        {
            feedbackManager = ServiceLocator.GetService<FeedbackManager>();
            signalManager = ServiceLocator.GetService<ISignalManager>();
        }

        private void SetupButtonListeners()
        {
            shankhButton?.onClick.AddListener(() => PlayInstrumentSFX("Shanhk"));
            damaruButton?.onClick.AddListener(() => PlayInstrumentSFX("Damru"));
            bellButton?.onClick.AddListener(() => PlayInstrumentSFX("Ghanti"));
            flowerButton?.onClick.AddListener(OnFlowerButtonClick);
            colorsButton?.onClick.AddListener(OnColorButtonClick);
            leaveButton?.onClick.AddListener(OnLeaveButtonClick);
        }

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

        #region Button Event Handlers
        private void PlayInstrumentSFX(string clipName)
        {
            feedbackManager?.PlayAudioClipOneShot(clipName);
        }

        private void OnFlowerButtonClick()
        {
            PlayInstrumentSFX("Flower Bestow");
            PlayParticleEffect(flowerParticleSystem);
        }

        private void OnColorButtonClick()
        {
            PlayInstrumentSFX("Flower Bestow");
            PlayParticleEffect(colorParticleSystem);
            PlayParticleEffect(colorTwoParticleSystem);
        }

        private void OnLeaveButtonClick()
        {
            HideAartiPopup();
        }

        private void PlayParticleEffect(ParticleSystem particleSystem)
        {
            if (particleSystem == null) return;

            if (!particleSystem.isPlaying)
                particleSystem.Play();
            else
                particleSystem.Emit(1);
        }
        #endregion

        #region FTUE Handling
        private void OnFirstFTUECompleted(string signalId)
        {
            if (signalId != "welcome_end") return;

            FTUEManager.SignalBus -= OnFirstFTUECompleted;

            var openAartiSignal = new OpenAaratiMenu { templeType = TempleType.Shiv_Temple };
            OnShowAartiPopup(openAartiSignal);
        }
        #endregion

        #region Aarti Popup Management
        private void OnShowAartiPopup(OpenAaratiMenu menu)
        {
            templeBoosterManager ??= ServiceLocator.GetService<TempleBoosterManager>();

            ShowAartiPopup(menu.templeType);
        }

        private void ShowAartiPopup(TempleType templeType)
        {
            currentTempleType = templeType;
            DoingAarti = true;

            SetupScreenForTemple(templeType);
            ActivateAartiUI();
            StartPunyaEarning();
            TrackTempleVisit();

            signalManager?.SendSignal(new TempleTransition(true));
        }

        private void SetupScreenForTemple(TempleType templeType)
        {
            switch (templeType)
            {
                case TempleType.Shiv_Temple:
                    SetupShivaScreen();
                    break;
                case TempleType.Ganesh_Temple:
                    SetupGaneshScreen();
                    break;
                case TempleType.Rath_Yatra:
                    SetupRathyatraScreen();
                    break;
            }
        }

        private void ActivateAartiUI()
        {
            AdsManager.Instance?.HideBanner();
            popUpParent.SetActive(true);
            buttonsUnderSafeArea.SetActive(true);
            fxObject.SetActive(true);
        }

        private void HideAartiPopup()
        {
            DoingAarti = false;

            DeactivateAartiUI();
            LogAartiAnalytics();
            ResetAartiState();

            signalManager?.SendSignal(new TempleTransition(false));
            signalManager?.SendSignal(new ComeBackAarthiEvent());
        }

        private void DeactivateAartiUI()
        {
#if IronSourceProvider
            AdsManager.Instance?.ShowAd("banner");
#endif
            templeBoosterManager ??= ServiceLocator.GetService<TempleBoosterManager>();
            var isAartiActive = templeBoosterManager.IsAartiActive();

            if (!isAartiActive)
            {
                feedbackManager?.StopAarthi();
                feedbackManager?.PlayMusic(mainGameMusic);
            }

            popUpParent.SetActive(false);
            fxObject.SetActive(false);
            buttonsUnderSafeArea.SetActive(false);

            DeactivateAllTempleObjects();
        }

        private void DeactivateAllTempleObjects()
        {
            ganeshObject.SetActive(false);
            shivaObject.SetActive(false);
            shivaFX.SetActive(false);
            rathyatraObject.SetActive(false);
        }
#endregion

        #region Temple Screen Setup
        private void SetupShivaScreen()
        {
            ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            feedbackManager?.PlayAarthi(aaratiMusic);

            if (ftueManager == null) return;

            bool isFTUEActive = !ftueManager.IsSequenceCompleted("sequence4");

            shivaObject.SetActive(isFTUEActive);
            shivaFX.SetActive(isFTUEActive);
            lingaParent.SetActive(!isFTUEActive);

            backgroundImage.sprite = isFTUEActive ? shivBackground : shivaLing;
        }

        private void SetupGaneshScreen()
        {
            backgroundImage.sprite = ganeshBackground;
            feedbackManager?.PlayMusic(ganeshAartiMusic);
            ganeshObject.SetActive(true);
            damaruButton.gameObject.SetActive(false);

            lingaParent.SetActive(false);
        }

        private void SetupRathyatraScreen()
        {
            backgroundImage.sprite = rathyatraBackground;
            feedbackManager?.PlayMusic(rathyatraMusic);
            rathyatraObject?.SetActive(true);

            bellButton?.gameObject.SetActive(false);
            colorsButton?.gameObject.SetActive(true);

            lingaParent.SetActive(false);
        }
        #endregion

        #region Punya Earning System
        private void StartPunyaEarning()
        {
            ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();

            if (ftueManager != null && ftueManager.IsSequenceCompleted("sequence4"))
            {
                earnPunyaCoroutine = StartCoroutine(EarnPunyaRoutine());
            }
        }

        private IEnumerator EarnPunyaRoutine()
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

        private IEnumerator ProcessPunyaReward()
        {
            int punyaPerSecond = economyConfig.ReturnAartiReward();

            if (!templeBoosterManager.IsAartiActive())
                EconomyManager.Instance?.AddCurrency(Nukebox.Games.CurrencySystem.Enum.CurrencyType.punya, punyaPerSecond);

            SpawnPunyaVisual(punyaPerSecond);

            yield return YieldInstructionPool.WaitForSecondsPooled(1f);
        }

        private void SpawnPunyaVisual(float punyaAmount)
        {
            if (punyaPrefab == null || spawnerTransform == null) return;

            Vector2 spawnPosition = GetRandomPositionInRect(spawnerTransform);
            PunyaFlyBy punyaVisual = Instantiate(punyaPrefab, spawnPosition, Quaternion.identity, spawnerTransform);

            var cost = new MantissaExponent(punyaAmount, 0);
            string formattedAmount = NumberFormatter.Format(cost, NumberFormatMode.Indian);
            punyaVisual.Initialize(formattedAmount);
        }

        private Vector2 GetRandomPositionInRect(RectTransform rectTransform)
        {
            Rect rect = rectTransform.rect;

            float randomX = Random.Range(rect.x, rect.x + rect.width);
            float randomY = Random.Range(rect.y, rect.y + rect.height);
            Vector2 localPosition = new Vector2(randomX, randomY);

            return rectTransform.TransformPoint(localPosition);
        }
        #endregion

        #region Analytics and Data Management
        private void TrackTempleVisit()
        {
            try
            {
                SaveSystemHelper.Analytics.ModifyData(d=>d.totalTempleVisits++);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        private void LogAartiAnalytics()
        {
            ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();

            if (ftueManager != null && !ftueManager.IsSequenceCompleted("sequence4"))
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

        private string GetTempleNameForAnalytics(TempleType templeType)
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
        private void ResetAartiState()
        {
            elapsedTime = 0f;
            hasStartedEarning = false;

            if (earnPunyaCoroutine != null)
            {
                StopCoroutine(earnPunyaCoroutine);
                earnPunyaCoroutine = null;
            }

            bellButton?.gameObject.SetActive(true);

            damaruButton.gameObject.SetActive(true);

            colorsButton?.gameObject.SetActive(false);

            lingaParent.SetActive(true);
        }
        #endregion
    }  
}

// Signal class for opening Aarti menu
public class OpenAaratiMenu
{
    public TempleType templeType;
}

// Enum for different temple types
public enum TempleType
{
    Shiv_Temple,
    Ganesh_Temple,
    Rath_Yatra,
    Karthikyea_Temple
}