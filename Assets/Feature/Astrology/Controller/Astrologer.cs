using System;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Core;
using Nukebox.Games.Feature.Astrology.Controller;
using Nukebox.Games.Feature.WallPaper.WebView;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Localization.Core;
using Nukebox.Games.Localization.Mono;
using PrimaryMeta;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Feature.Astrology.View
{
    public class Astrologer : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject notificationIcon;
        private ISignalManager signalManager;

        OnAstrologerClickedSignal astrologerClickedSignal;

        private void Awake()
        {
            astrologerClickedSignal ??= new();
        }

        private void OnEnable()
        {
            Init();
            signalManager.AddListener<OnDivinityLevelIncreased>(OnDivinityLevelUpdated);
        }

        private void OnDisable()
        {
            signalManager.RemoveListener<OnDivinityLevelIncreased>(OnDivinityLevelUpdated);
        }

        private void OnDivinityLevelUpdated(OnDivinityLevelIncreased increased)
        {
            UpdateNotificationIcon();
        }

        public void PlayVoiceOvers()
        {
            var currentLang = LocalizationManager.Instance.LanguageProvider.CurrentLanguage;
            string clipToPlay = currentLang == Language.English ?
                "Astrologer-Invoking-English" : "Astrologer-Invoking-Hindi";

            FeedbackManager.Instance.PlayAudioClipOneShot(clipToPlay);
        }

        private void Init()
        {
            signalManager = ServiceLocator.GetService<ISignalManager>();
            UpdateNotificationIcon();
        }

        private void UpdateNotificationIcon()
        {
            if (notificationIcon == null)
            {
                Debug.LogError($"Notification icon is not assigned on {gameObject.name}", this);
                return;
            }

            if (SaveSystemHelper.GameData.Data == null)
            {
                Debug.LogWarning("SaveManager or game data is not available", this);
                notificationIcon.SetActive(false);
                return;
            }

            // Notification icon is always on when feature is available
            notificationIcon.SetActive(true);
        }

        private Vector3 _mouseDownPosition;
        private float _clickThreshold = 10f; // pixels

        private void OnMouseDown()
        {
            _mouseDownPosition = UnityEngine.Input.mousePosition;
        }

        private void OnMouseUpAsButton()
        {
            // Check if pointer is over UI element
            if (UnityEngine.EventSystems.EventSystem.current != null && EventSystemExtension.IsPointerOverUIObject(UnityEngine.EventSystems.EventSystem.current))
                return;

            // Check if this was a drag rather than a click
            float distance = Vector3.Distance(_mouseDownPosition, UnityEngine.Input.mousePosition);
            if (distance > _clickThreshold)
                return; // Considered a drag, not a click

            OnSpriteClick();
        }

        public void OnSpriteClick()
        {
            PlayVoiceOvers();
            signalManager?.SendSignal(astrologerClickedSignal);
        }
    }
}