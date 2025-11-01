using Cysharp.Threading.Tasks;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Utils;
using System;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;
using static System.Net.Mime.MediaTypeNames;
using static UnityEngine.Rendering.DebugUI;
using Image = UnityEngine.UI.Image;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "NarrationAction", menuName = "FTUE/Actions/Narration")]
    public class NarrationActionSO : FTUEActionDataSO
    {
        #region Variables
        private const string subtitlePanelParentName = "SubtitlePanelParent";

        [SerializeField] private string _localizedText;
        [SerializeField] private AudioClip _narrationAudio;
        [SerializeField] private AudioClip _narrationHindiAudio;
        [SerializeField] private string _subtitlePanelId = "SubtitlePanel";
        [SerializeField] private string _characterImageID = "CharacterGameObject";
        [SerializeField] private bool isThereHandAction = false;
        [SerializeField] private bool isThereNextNarrationNode = true;
        [SerializeField] private bool needBlackTint = false;
        [SerializeField] private Sprite saadhuPose;
        [SerializeField][NaughtyAttributes.ReadOnly] private GameObject subtitlePanelParent;

        [SerializeField] private bool isNonBlockingDialogue = false;
        [SerializeField] private bool autoCloseWithVOTiming = false;
        [SerializeField] private float additionalCloseDelay = 2f; // for VO + 2 seconds
        [SerializeField] private bool showCelebration = false;
        [SerializeField] private float narrationDelay = 0.4f;

        private const string HandActionSignalId = "FTUE_HandClickDone";
        private const string NarrationClickContinueSignalId = "FTUE_NarrationClickContinue";
        #endregion

        #region Methods
        public override async UniTask Execute(FTUEContext context)
        {
            // Find or create subtitle panel
            GameObject subtitlePanel = context.GetCachedUIElement(_subtitlePanelId);
            if (subtitlePanel == null)
            {
                subtitlePanel = context.Manager.Utilities.FindElementById(_subtitlePanelId);

                if (subtitlePanel != null)
                {
                    context.CacheUIElement(_subtitlePanelId, subtitlePanel);
                }
            }

            if (needBlackTint)
            {
                subtitlePanelParent = context.GetCachedUIElement(subtitlePanelParentName);
                if (subtitlePanelParent == null)
                {
                    subtitlePanelParent = context.Manager.Utilities.FindElementById(subtitlePanelParentName);

                    if (subtitlePanelParent != null)
                    {
                        context.CacheUIElement(subtitlePanelParentName, subtitlePanel);
                    }
                }

                if (subtitlePanelParent != null)
                {
                    if (subtitlePanelParent.TryGetComponent<Image>(out Image parentBg))
                    {
                        Color color = parentBg.color;
                        color.a = 220f / 255; // Alpha value in range 0–1
                        parentBg.color = color;
                    }
                }
            }

            if (subtitlePanel != null)
            {
                if (showCelebration)
                {
                    subtitlePanel.transform.parent.GetChild(0).gameObject.SetActive(true);
                }

                string textToShow = LocalizationManager.Instance.Service.Get(_localizedText);
                ShowSubtitle(subtitlePanel, textToShow);

                UpdateSaadhuPose(context);

                if (_narrationAudio != null)
                {
                    var currentLang = LocalizationManager.Instance.LanguageProvider.CurrentLanguage;
                    AudioClip clipToPlay = currentLang == Localization.Core.Language.English ?
                        _narrationAudio : _narrationHindiAudio;

                   
                    if (subtitlePanel != null)
                    {
                        var sources = subtitlePanel.GetComponentsInChildren<AudioSource>(true);
                        if (sources != null && sources.Length > 0)
                        {
                            for (int i = 0; i < sources.Length; i++)
                            {
                                var s = sources[i];
                                if (s != null && s.isPlaying)
                                    s.Stop();
                            }
                        }
                    }

                    if (narrationDelay > 0f)
                    {
                        await UniTask.Delay(TimeSpan.FromSeconds(narrationDelay), cancellationToken: context.Manager.GetCancellationToken());
                    }

                    FeedbackManager.Instance.PlayVoiceover(clipToPlay, subtitlePanel);
                }

                if (autoCloseWithVOTiming && _narrationAudio != null)
                {
                    float totalWaitTime = _narrationAudio.length + additionalCloseDelay;
                    var delayTask = UniTask.Delay(TimeSpan.FromSeconds(totalWaitTime), cancellationToken: context.Manager.GetCancellationToken());
                    var clickTask = WaitForUserClick(context.Manager.GetCancellationToken());

                    await UniTask.WhenAny(delayTask, clickTask);
                    FTUEManager.SignalBus?.Invoke(NarrationClickContinueSignalId);

                    HideSubtitle(subtitlePanel);
                }
                else if (isThereHandAction)
                {
                    await WaitForSignal(context.Manager.GetCancellationToken());
                    FTUEManager.SignalBus?.Invoke(NarrationClickContinueSignalId);
                }
                else if (!isNonBlockingDialogue)
                {
                    await WaitForUserClick(context.Manager.GetCancellationToken());
                    FTUEManager.SignalBus?.Invoke(NarrationClickContinueSignalId);
                }

                if (!autoCloseWithVOTiming)
                {
                    HideSubtitle(subtitlePanel);
                }
                subtitlePanel.transform.parent.GetChild(0).gameObject.SetActive(false);
            }
            else
            {
                Debug.LogWarning("FTUE: Subtitle panel not found and couldn't be created!");
                await WaitForUserClick(context.Manager.GetCancellationToken());
            }
        }

        private void UpdateSaadhuPose(FTUEContext context)
        {
            GameObject saadhuObject = context.GetCachedUIElement(_characterImageID);
            if (saadhuObject == null)
            {
                saadhuObject = context.Manager.Utilities.FindElementById(_characterImageID);

                if (saadhuObject != null)
                {
                    context.CacheUIElement(_characterImageID, saadhuObject);
                }
            }

            Image imageComponent = saadhuObject.GetComponent<Image>(); //.GetComponentInChildren<Image>();
            if (imageComponent != null)
            {
                imageComponent.sprite = saadhuPose;
            }

            var signalManager = ServiceLocator.GetService<ISignalManager>();
            signalManager.SendSignal(new DissolveSignal());
        }

        private void ShowSubtitle(GameObject panel, string text)
        {
            panel.transform.parent.gameObject.SetActive(true);
            panel.SetActive(true);

            TextMeshProUGUI textComponent = panel.GetComponentInChildren<TextMeshProUGUI>();
            if (textComponent != null)
            {
                LocalizationManager.Instance.Service.SetFont(textComponent);
                textComponent.text = text;
            }
        }

        private void HideSubtitle(GameObject panel)
        {
            if (subtitlePanelParent != null)
            {
                if (subtitlePanelParent.TryGetComponent<Image>(out Image parentBg))
                {
                    Color color = parentBg.color;
                    color.a = 0;
                    parentBg.color = color;
                }
            }

            panel.transform.parent.gameObject.SetActive(isThereNextNarrationNode);
            panel.SetActive(isThereNextNarrationNode);
        }

        private async UniTask WaitForUserClick(CancellationToken token)
        {
            const float dragThreshold = 10f;

            while (true)
            {
                Vector2 startPos = Vector2.zero;
                bool isTouch = false;

                while (true)
                {
                    if (UnityEngine.Input.touchCount > 0)
                    {
                        var touch = UnityEngine.Input.GetTouch(0);
                        if (touch.phase == TouchPhase.Began)
                        {
                            startPos = touch.position;
                            isTouch = true;
                            break;
                        }
                    }
                    else if (UnityEngine.Input.GetMouseButtonDown(0))
                    {
                        startPos = UnityEngine.Input.mousePosition;
                        isTouch = false;
                        break;
                    }

                    await UniTask.Yield(PlayerLoopTiming.Update, token);
                }

                while (true)
                {
                    if (isTouch && UnityEngine.Input.touchCount > 0)
                    {
                        var touch = UnityEngine.Input.GetTouch(0);

                        if (touch.phase == TouchPhase.Ended)
                        {
                            if (Vector2.Distance(startPos, touch.position) < dragThreshold)
                                return;
                            else
                                break;
                        }
                        else if (touch.phase == TouchPhase.Canceled)
                        {
                            break;
                        }
                    }
                    else if (!isTouch && UnityEngine.Input.GetMouseButtonUp(0))
                    {
                        if (Vector2.Distance(startPos, (Vector2)UnityEngine.Input.mousePosition) < dragThreshold)
                            return;
                        else
                            break;
                    }

                    await UniTask.Yield(PlayerLoopTiming.Update, token);
                }
            }
        }

        private async UniTask WaitForSignal(CancellationToken token)
        {
            var tcs = new UniTaskCompletionSource();

            void OnSignalReceived(string signal)
            {
                if (signal == HandActionSignalId)
                {
                    FTUEManager.SignalBus -= OnSignalReceived;
                    tcs.TrySetResult();
                }
            }

            FTUEManager.SignalBus += OnSignalReceived;

            token.Register(() =>
            {
                FTUEManager.SignalBus -= OnSignalReceived;
                tcs.TrySetCanceled();
            });

            await tcs.Task;
        }

        public override UniTask Cleanup(FTUEContext context)
        {
            GameObject subtitlePanel = context.GetCachedUIElement(_subtitlePanelId);
            if (subtitlePanel != null)
            {
                HideSubtitle(subtitlePanel);
            }

            return UniTask.CompletedTask;
        }
        #endregion
    }
}
