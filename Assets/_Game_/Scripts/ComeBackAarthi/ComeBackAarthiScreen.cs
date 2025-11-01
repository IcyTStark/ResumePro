using System;
using System.Collections;
using System.Collections.Generic;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;
using DG.Tweening;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Ads.Core;
using Nukebox.Games.Dakshina;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Input;

namespace Nukebox.Games.ComeBackAarthi
{
    /// <summary>
    /// Main controller for the Come Back Aarthi ritual sequence system.
    /// Manages the progression of ritual sequences, user interaction modes, and visual decorations.
    /// </summary>
    public class ComeBackAarthiScreen : Singleton<ComeBackAarthiScreen>
    {
        #region Serialized Fields

        [SerializeField] private float DelayToDisableHandAnimation = 3.15f;
        [SerializeField] private GameObject handAnimation;

        [Header("Core Components")]
        [SerializeField] private ComeBackAarthiLingaManager lingaManager;
        [SerializeField] private ComeBackAarthiFirebaseData firebaseConfig;

        [Header("Sequences")]
        [SerializeField] private List<ComeBackAarthiSequence> fullSequences;
        [SerializeField] private List<ComeBackAarthiSequence> halfSequences;

        [Header("UI Elements")]
        [SerializeField] private Image bowlImage;
        [SerializeField] private TextMeshProUGUI displayName;
        [SerializeField] private TextMeshProUGUI progressTxt;
        [SerializeField] private Slider progressSlider;

        [Header("UI Objects")]
        [SerializeField] private GameObject mainScreen;
        [SerializeField] private GameObject closeButton;
        [SerializeField] private GameObject doorObj;
        [SerializeField] private GameObject displayNameBg;
        [SerializeField] private GameObject progressBar;
        [SerializeField] private GameObject handTapObj;
        [SerializeField] private Transform abishekPot;


        [Header("Toogle Mode")]
        [SerializeField] private ToggleBetweenObjects toggleMode;

        [Header("Toogle Mode")]
        [SerializeField] private GameObject skipButton;

        [Header("Animations")]
        [SerializeField] private CircularMovement aarthiThaliAnimation;

        [Header("Settings")]
        [SerializeField] private bool isAutoMode;

        [Header("Audio")]
        [SerializeField] private AudioClip audioClip;
        [SerializeField] private AudioClip mainAudioClip;

        [SerializeField] private DakshinaSettingsSO dakshinaSettings;
        private int PlayerDivinityLevel => SaveSystemHelper.GameData.Data.divinityLevel;

        private ISignalManager signalManager;

        public bool IsComeBackAarthiPlaying { get; set; }

        [SerializeField] private GameObject dakshinaPopup;
        private bool hasShownDakshina = false;

        #endregion

        #region Private Fields
        [ReadOnly] private int currentSequenceIndex;
        [ReadOnly] private int maxSequenceIndex;
        [ReadOnly] private List<ComeBackAarthiSequence> activeSequenceList;

        private ComeBackAarthiData currentAarthiData;
        private bool isSequencePlaying;
        private bool isThaliRotating;

        // Constants
        private const float DECORATION_REMOVAL_DELAY = 2f;
        private const float SEQUENCE_PREPARATION_DELAY = 2f;
        #endregion

        #region Unity Lifecycle

        protected override void Awake()
        {
            signalManager = ServiceLocator.GetService<ISignalManager>();
            ResetAarthiScreen();

        }
        private void OnEnable()
        {
            toggleMode.onToggleChanged += ToggleMode;
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            signalManager?.AddListener<ShowComebackAarthi>(OnShowComebackAarthi);
        }

        private void OnDisable()
        {
            toggleMode.onToggleChanged -= ToggleMode;
            signalManager?.RemoveListener<ShowComebackAarthi>(OnShowComebackAarthi);

        }

        private void OnShowComebackAarthi(ShowComebackAarthi aarthi)
        {
            TestFirstSequence();
        }

        #endregion

        #region Public Interface
        /// <summary>
        /// Initializes and starts the Aarthi sequence with the provided data.
        /// </summary>
        /// <param name="data">Configuration data for the Aarthi ritual</param>
        public void InitializeSequence(ComeBackAarthiData data, Action action)
        {
            if (data == null)
            {
                Debug.LogError("ComeBackAarthiData is null. Cannot initialize sequence.");
                return;
            }
            action?.Invoke();
            AdsManager.Instance?.HideBanner();
            IsComeBackAarthiPlaying = true;
            currentAarthiData = data;
            activeSequenceList = data.fullSequence ? fullSequences : halfSequences;
            maxSequenceIndex = activeSequenceList.Count;
            doorObj.SetActive(data.fullSequence);
            ShowMainScreen();
            PlayMusic();
            ScheduleDecorationRemoval();
            signalManager?.SendSignal(new TempleTransition(true));
            AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.PoojaStart, AnalyticsProviders.Firebase);
        }

        /// <summary>
        /// Manually triggers the next sequence in the ritual.
        /// </summary>
        public void PlayCurrentSequence()
        {
            if (isSequencePlaying)
            {
                return;
            }
            SetHandTapState(false);
            if (currentSequenceIndex >= activeSequenceList.Count)
            {
                return;
            }

            ExecuteSequence();
        }

        /// <summary>
        /// Starts the Thali rotation animation.
        /// </summary>
        private void StartThaliRotation()
        {
            if (isThaliRotating)
            {
                return;
            }

            BeginThaliRotation();
        }

        /// <summary>
        /// Resets the entire Aarthi screen to its initial state.
        /// </summary>
        public void ResetAarthiScreen()
        {
            HideAllUI();
            ResetSequenceState();
            DisableAllSequences();
        }
        #endregion

        #region Private Methods - Initialization & Reset
        private void ShowMainScreen()
        {
            mainScreen.SetActive(true);
        }

        private void PlayMusic()
        {
            if (audioClip != null)
                FeedbackManager.Instance.PlayMusic(audioClip);
        }

        private void StopMusic()
        {
            if (mainAudioClip != null)
                FeedbackManager.Instance.PlayMusic(mainAudioClip);
        }

        public void PlayThaliRotation()
        {
            if (!isAutoMode)
                StartThaliRotation();
        }

        public void PlayComebackAarthi()
        {
            if (!isAutoMode)
            {
                PlayCurrentSequence();
            }
        }


        public void CloseComebackAarthi()
        {

                // Second click: Now close aarthi and log
                CloseAarthiScreen();
                AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.PoojaEnd, AnalyticsProviders.Firebase);

                // Reset state in case player comes back next time
                hasShownDakshina = false;
            
        }


        private void CloseAarthiScreen()
        {
            StopMusic();
            ResetAarthiScreen();
            signalManager?.SendSignal(new TempleTransition(false));
#if IronSourceProvider
            AdsManager.Instance?.ShowAd("banner");
#endif
            IsComeBackAarthiPlaying = false;
        }

        public void SkipCombactAarthi()
        {
                CloseAarthiScreen();
                AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.PoojaSkip, AnalyticsProviders.Firebase);
                // Reset state in case player comes back next time
                hasShownDakshina = false;
            
        }

        private void HideAllUI()
        {
            DisableAutoModeBtn();
            SetHandTapState(false);
            closeButton.SetActive(false);
            aarthiThaliAnimation.gameObject.SetActive(false);
            isAutoMode = false;
            toggleMode.SetState(isAutoMode);
            SetThaliImage(null);
            SetDisplayText("");
            SetProgressBarState(false);
            skipButton.gameObject.SetActive(false);
        }

        private void DisableAutoModeBtn()
        {
            mainScreen.SetActive(false);
            toggleMode.gameObject.SetActive(false);
        }

        private void SetProgressBarState(bool val)
        {
            if (progressBar != null)
                progressBar.SetActive(val);
        }

        private void CalculateAndSetProgress()
        {
            if (progressTxt != null)
                progressTxt.text = $" {currentSequenceIndex + 1}/{maxSequenceIndex}";

            if (progressSlider != null)
                progressSlider.value = ((float)currentSequenceIndex + 1) / (float)maxSequenceIndex;
        }

        private void ResetSequenceState()
        {
            currentSequenceIndex = 0;
            isSequencePlaying = false;
            isThaliRotating = false;
        }

        private void DisableAllSequences()
        {
            foreach (var sequence in fullSequences)
            {
                sequence?.DisableSequence();
            }
        }
        #endregion

        #region Private Methods - Sequence Management
        private void ScheduleDecorationRemoval()
        {
            StaticCoroutineScheduler.StaticCoroutineScheduler.Schedule(
                RemoveDecoration,
                DECORATION_REMOVAL_DELAY
            );
        }

        private void RemoveDecoration()
        {
            lingaManager.DisableDivinityLinga();
            StaticCoroutineScheduler.StaticCoroutineScheduler.Schedule(
                PrepareNextSequence,
                SEQUENCE_PREPARATION_DELAY
            );
        }

        private void ToggleMode(bool val)
        {
            isAutoMode = val;
            if (isAutoMode)
            {
                PlayCurrentSequence();
            }
        }

        private void SetHandTapState(bool val)
        {
            if (handTapObj != null)
                handTapObj.gameObject.SetActive(val);
        }

        private void PrepareNextSequence()
        {
            isSequencePlaying = false;

            skipButton.gameObject.SetActive(true);
            toggleMode.gameObject.SetActive(true);
            if (HasMoreSequences())
            {
                if (currentSequenceIndex == 0)
                    SetHandTapState(true);
                SetupCurrentSequence();
                ScheduleAutoPlayIfEnabled();
                SetProgressBarState(true);
                CalculateAndSetProgress();
            }
            else
            {
                SetDisplayText("");
                SetProgressBarState(false);
                CompleteAllSequences();
            }
        }

        private void SetDisplayNameState(bool val)
        {
            if (displayNameBg != null)
                displayNameBg.gameObject.SetActive(val);
        }

        private void SetDisplayText(string txt)
        {
            var val = string.IsNullOrEmpty(txt);
            SetDisplayNameState(!val);

            if (val)
                return;

            if (displayName != null)
            {
                var convertedData = LocalizationManager.Instance.Service.Get(txt, displayName);
                displayName.text = convertedData;
            }
        }

        private void SetThaliImage(Sprite sprite)
        {
            SetThaliState(sprite != null);
            if (bowlImage != null)
                bowlImage.sprite = sprite;
        }

        private void SetThaliState(bool val)
        {
            if (bowlImage != null)
                bowlImage.gameObject.SetActive(val);
        }

        private bool HasMoreSequences()
        {
            return currentSequenceIndex < activeSequenceList.Count;
        }

        private void SetupCurrentSequence()
        {
            var currentSequence = activeSequenceList[currentSequenceIndex];
            if (currentSequence != null)
            {
                SetThaliImage(currentSequence.SequenceImg);
                SetDisplayText(currentSequence.DisplayName);
            }
        }

        private void ScheduleAutoPlayIfEnabled()
        {
            if (isAutoMode && firebaseConfig != null)
            {
                StaticCoroutineScheduler.StaticCoroutineScheduler.Schedule(
                    PlayCurrentSequence,
                    firebaseConfig.AutoSequenceWaitTimeInSec
                );
            }
        }

        private void CompleteAllSequences()
        {
            toggleMode.gameObject.SetActive(false);
            ShowFinalDecoration();
        }

        private void ExecuteSequence()
        {
            if (currentSequenceIndex >= activeSequenceList.Count)
                return;

            isSequencePlaying = true;
            var currentSequence = activeSequenceList[currentSequenceIndex];
            StartCoroutine(ExecuteSequenceCoroutine(currentSequence));
        }

        private IEnumerator ExecuteSequenceCoroutine(ComeBackAarthiSequence sequence)
        {
            if (sequence == null || firebaseConfig == null)
            {
                Debug.LogError("Sequence or Firebase config is null. Cannot execute sequence.");
                yield break;
            }

            Vector3 originalPosition = bowlImage.transform.position;
            Vector3 originalScale = bowlImage.transform.localScale;

            Vector3 targetScale = originalScale * 0.5f;

            float duration = firebaseConfig.PotTravelTimeInSec;
            var moveTween = bowlImage.transform.DOMove(abishekPot.position, duration);
            var scaleTween = bowlImage.transform.DOScale(targetScale, duration);

            yield return moveTween.WaitForCompletion();
            yield return scaleTween.WaitForCompletion();

            bowlImage.transform.position = originalPosition;
            bowlImage.transform.localScale = originalScale;

            SetThaliImage(null);
            sequence.EnableSequence();
            sequence.TriggerEntryAnimation();
            sequence.PlayAudio();

            yield return new WaitForSecondsRealtime(firebaseConfig.SequenceWaitTimeInSec);

            sequence.TriggerExitAnimation();
            yield return new WaitForSecondsRealtime(firebaseConfig.SequenceExitTimeInSec);

            if (!sequence.DontDisable)
            {
                sequence.DisableSequence();
            }

            // Move to next sequence
            currentSequenceIndex++;
            PrepareNextSequence();
        }
        #endregion

        #region Private Methods - Decoration & Animation
        private void ShowFinalDecoration()
        {
            lingaManager.ForceEnableDivinityLinga();
            aarthiThaliAnimation.gameObject.SetActive(true);

            if (isAutoMode)
            {
                StartThaliRotation();
            }
            else
            {
                SetHandTapState(true);
            }
        }

        private void BeginThaliRotation()
        {
            isThaliRotating = true;
            SetHandTapState(false);

            if (firebaseConfig != null)
            {
                aarthiThaliAnimation.MoveInCircle(
                    firebaseConfig.ThaliRotationCount,
                    OnThaliRotationComplete
                );
            }
        }

        private void OnThaliRotationComplete()
        {
            handAnimation.SetActive(true);
            GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(true);

            StaticCoroutineScheduler.StaticCoroutineScheduler.Schedule(() =>
            {
                handAnimation.SetActive(false);
                dakshinaPopup.SetActive(true);
                GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(false);
            }, DelayToDisableHandAnimation);

            closeButton.SetActive(true);
        }
        #endregion

        #region Debug Methods
        [Button]
        public void TestFirstSequence()
        {
            if (firebaseConfig?.ComeBackAarthiData != null && firebaseConfig.ComeBackAarthiData.Count > 0)
            {
                InitializeSequence(firebaseConfig.ComeBackAarthiData[0], null);
            }
            else
            {
                Debug.LogError("No Firebase data available for testing.");
            }
        }
        #endregion
    }
}