using System;
using System.Reflection;
using Nukebox.Games.Core;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.CurrencySystem.Economy;
using Nukebox.Games.CurrencySystem.Enum;
using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore.Manager;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Mission.Interface;
using Nukebox.Games.Mission.ScriptableObjects;
using Nukebox.Games.MissionSystem;
using Nukebox.Games.MissionSystem.Interfaces;
using Nukebox.Games.RemoteConfig;
using Nukebox.Games.Utils;
using Nukebox.Input;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Mission.Manager
{
    public class MissionFingerTapController : Singleton<MissionFingerTapController>, IMissionFingerTapController
    {
        #region Variables
        [Header("Configuration")]
        [SerializeField] private MissionButtonMappingConfigSO buttonMappingConfig;
        [SerializeField] private Vector2 fingerOffset = Vector2.zero;
        [SerializeField] private float showDelay = 0.3f;
        [SerializeField] private bool debugMode = false;
        [SerializeField] private Vector2 unlockFacilityOffset;

        [Header("Canvas Settings")]
        [SerializeField] private int canvasSortingOrder = 1000;
        [SerializeField] private Vector2 canvasReferenceResolution = new Vector2(1920, 1080);
        [SerializeField] private float canvasMatchWidthOrHeight = 0.5f;
        [SerializeField] private bool persistCanvasBetweenTaps = false; // NEW: Option to keep canvas alive
        [SerializeField] private bool createCanvasOnAwake = false; // NEW: Option to create canvas early

        private bool waitingForGlobalInput = false;

        [Header("References")]
        [SerializeField] private FTUEUtilities ftueUtilities;

        private IMissionButtonMapper _buttonMapper;
        private GameObject _currentFingerTap;
        private MissionConfig missionConfig;
        private ISignalManager _signalManager;

        // NEW: Coroutine management
        private Coroutine _activeShowCoroutine;
        private bool _isProcessingRequest = false;

        public bool IsFingerTapActive => _currentFingerTap != null;
        #endregion

        #region Methods
        protected override void Awake()
        {
            base.Awake();
            missionConfig = FirebaseAssetManager.Instance.GetFirebaseAsset<MissionConfig>();

            _signalManager = ServiceLocator.GetService<ISignalManager>();

            if (ftueUtilities == null)
            {
                ftueUtilities = GetComponent<FTUEUtilities>();
                if (ftueUtilities == null)
                {
                    ftueUtilities = gameObject.AddComponent<FTUEUtilities>();
                }
            }

            if (buttonMappingConfig != null)
            {
                _buttonMapper = new MissionButtonMapper(buttonMappingConfig);
            }

            // Register as service
            ServiceLocator.RegisterService<IMissionFingerTapController>(this);
        }

        private void OnEnable()
        {
            _signalManager.AddListener<OpenFacilityUpgradeUISignal>(OnPopupOpened);
            _signalManager.AddListener<OpenMandirUpgradeUISignal>(OnPopupOpened);
            _signalManager.AddListener<OpenDonationBoxUISignal>(OnOpenDonationBoxUI);
            _signalManager.AddListener<HideHandTap>(SetFingerTap);
            FTUEManager.SignalBus += OnFTUESignal;
        }

        private void OnDisable()
        {
            _signalManager.RemoveListener<OpenFacilityUpgradeUISignal>(OnPopupOpened);
            _signalManager.RemoveListener<OpenMandirUpgradeUISignal>(OnPopupOpened);
            _signalManager.RemoveListener<HideHandTap>(SetFingerTap);
            _signalManager.RemoveListener<OpenDonationBoxUISignal>(OnOpenDonationBoxUI);
            FTUEManager.SignalBus -= OnFTUESignal;
            ForceHideFingerTap();
        }

        private void OnOpenDonationBoxUI(OpenDonationBoxUISignal signal)
        {
            HideFingerTap();
        }

        public static Action<bool> canShowFinger;

        public void ShowFingerTapForMission(IMission<long> mission)
        {
            this.mission = mission;

            // NEW: Prevent multiple simultaneous requests
            if (_isProcessingRequest)
            {
                if (debugMode) Debug.LogWarning("[MissionFingerTap] Already processing a request, ignoring new request");
                return;
            }

            var currentDivinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
            if (currentDivinityLevel == 0)
                return;
            if (currentDivinityLevel > missionConfig.divinityToShowHandTapFtue)
            {
                if (debugMode) Debug.LogWarning("[MissionFingerTap] currentDivinityLevel > missionConfig.divinityToShowHandTapFtue");
                return;
            }
            if (_buttonMapper == null)
            {
                if (debugMode) Debug.LogWarning("[MissionFingerTap] Button mapper not configured");
                return;
            }

            // NEW: Mark as processing and clean up any existing state
            _isProcessingRequest = true;
            ForceHideFingerTap();

            float delay = 0;
            if (mission.MissionButtonType == MissionButtonType.CapacityBuyButton
                || mission.MissionButtonType == MissionButtonType.ServeTimeUpgradeButton
                || mission.MissionButtonType == MissionButtonType.SpecialItemUpgradeButton
                || mission.MissionButtonType == MissionButtonType.BhaktsBuyButton)
            {
                delay = 0.5f;
            }

            // Get the button ID for this mission
            string buttonId = mission.MissionButtonType.ToString();

            if (string.IsNullOrEmpty(buttonId))
            {
                if (debugMode) Debug.LogWarning($"[MissionFingerTap] No button ID found for mission: {mission.Name}");
                return;
            }

            // Show finger tap with delay
            _activeShowCoroutine = StartCoroutine(ShowFingerTapWithDelay(buttonId, mission.Name));
        }

        private void ShowFinger(bool canshow)
        {
            if (canshow)
            {
                if (_isProcessingRequest)
                {
                    if (debugMode) Debug.LogWarning("[MissionFingerTap] Already processing a request, ignoring new request");
                    return;
                }

                var currentDivinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
                if (currentDivinityLevel == 0)
                    return;
                if (currentDivinityLevel > missionConfig.divinityToShowHandTapFtue)
                {
                    if (debugMode) Debug.LogWarning("[MissionFingerTap] currentDivinityLevel > missionConfig.divinityToShowHandTapFtue");
                    return;
                }
                if (_buttonMapper == null)
                {
                    if (debugMode) Debug.LogWarning("[MissionFingerTap] Button mapper not configured");
                    return;
                }

                // NEW: Mark as processing and clean up any existing state
                _isProcessingRequest = true;
                ForceHideFingerTap();

                // Get the button ID for this mission
                string buttonId = mission.MissionButtonType.ToString();

                if (string.IsNullOrEmpty(buttonId))
                {
                    if (debugMode) Debug.LogWarning($"[MissionFingerTap] No button ID found for mission: {mission.Name}");
                    return;
                }

                // Show finger tap with delay
                _activeShowCoroutine = StartCoroutine(ShowFingerTapWithDelay(buttonId, mission.Name));
            }
        }

        private System.Collections.IEnumerator ShowFingerTapWithDelay(string buttonId, string missionName)
        {
            try
            {
                GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(true);
                yield return YieldInstructionPool.WaitForSecondsPooled(buttonId != "UnlockFacility" ? showDelay : 0.3f);
                GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(false);

                // NEW: Check if we were cancelled during the delay
                if (_activeShowCoroutine == null)
                {
                    if (debugMode) Debug.Log("[MissionFingerTap] Coroutine was cancelled during delay");
                    yield break;
                }


                if (buttonId == "UnlockFacility")
                {
                    waitingForGlobalInput = true;
                }

                // Find the target button using FTUE utilities
                targetButton = ftueUtilities.FindElementById(buttonId);

                if (targetButton == null)
                {
                    if (debugMode)
                    {
                        Debug.LogWarning($"[MissionFingerTap] Could not find button with ID: {buttonId} for mission: {missionName}");
                        LogAvailableFTUEElements();
                    }
                    yield break;
                }

                // Check if button is active and visible
                if (!targetButton.activeInHierarchy)
                {
                    if (debugMode) Debug.LogWarning($"[MissionFingerTap] Target button is not active: {buttonId}");
                    yield break;
                }

                // NEW: Double-check we weren't cancelled before creating the finger tap
                if (_activeShowCoroutine == null)
                {
                    if (debugMode) Debug.Log("[MissionFingerTap] Coroutine was cancelled before creating finger tap");
                    yield break;
                }

                // Create finger tap using FTUE utilities
                _currentFingerTap = ftueUtilities.CreateHandTap(targetButton, buttonId == "UnlockFacility" ? unlockFacilityOffset : fingerOffset, setLocalPos: true, spawnUnderTargetElement: buttonId == "UnlockFacility" ? false : true);
                if (buttonId != "UnlockFacility")
                    SortElement();
                if (_currentFingerTap != null)
                {
                    var animator = _currentFingerTap.transform.GetChild(0).GetChild(0).gameObject.GetComponent<Animator>();
                    animator.SetTrigger("ClickOrTap");

                    if (debugMode && _currentFingerTap != null)
                    {
                        Debug.Log($"[MissionFingerTap] Showing finger tap on button: {buttonId} for mission: {missionName}");
                    }
                }
            }
            finally
            {
                GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(false);
                _isProcessingRequest = false;
                _activeShowCoroutine = null;
            }
        }

        private void Update()
        {
            if (!waitingForGlobalInput) return;

            // Detect tap anywhere
            if (UnityEngine.Input.GetMouseButtonDown(0) || UnityEngine.Input.touchCount > 0)
            {
                waitingForGlobalInput = false;
                HideFingerTap();
            }

            // Detect drag anywhere (optional)
            if (UnityEngine.Input.GetMouseButton(0) && Mathf.Abs(UnityEngine.Input.GetAxis("Mouse X")) > 0.1f)
            {
                waitingForGlobalInput = false;
                HideFingerTap();
            }
        }

        public void SetFingerTap(HideHandTap hideHandTap)
        {
            if ((hideHandTap?.missionButtonType ?? MissionButtonType.Unknown) == (mission?.MissionButtonType ?? MissionButtonType.Unknown))
            {
                HideFingerTap();
            }
        }

        public void HideFingerTap()
        {
            // NEW: Use the force method for consistency
            ForceHideFingerTap();
        }

        // NEW: Comprehensive cleanup method
        private void ForceHideFingerTap()
        {
            // Cancel any active coroutine
            if (_activeShowCoroutine != null)
            {
                StopCoroutine(_activeShowCoroutine);
                _activeShowCoroutine = null;
            }

            // Reset processing flag
            _isProcessingRequest = false;

            // Reset global input flag
            waitingForGlobalInput = false;

            DestroyHandTapCanvas();

            // Clean up finger tap
            if (_currentFingerTap != null)
            {
                if (debugMode) Debug.Log("[MissionFingerTap] Hiding finger tap");

                Destroy(_currentFingerTap);
                _currentFingerTap = null;
            }

            // Clean up target button event trigger
            if (targetButton != null)
            {
                var eventTrigger = targetButton.GetComponent<EventTrigger>();
                if (eventTrigger != null)
                {
                    Destroy(eventTrigger);
                }
                targetButton = null; // NEW: Clear the reference
            }

            // Ensure UI is unblocked
            if (GameUIInteractionBlockManager.Instance != null)
            {
                GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(false);
            }
        }

        private Canvas SortElement()
        {
            if (!_currentFingerTap.TryGetComponent(out _canvasGameObject))
            {
                _canvasGameObject = _currentFingerTap.AddComponent<Canvas>();

                if (!_currentFingerTap.TryGetComponent<GraphicRaycaster>(out _))
                {
                    _currentFingerTap.AddComponent<GraphicRaycaster>();
                }
            }

            _canvasGameObject.overrideSorting = true;
            Debug.Log("Override Sorting: " + _canvasGameObject.overrideSorting); // Should be true
            _canvasGameObject.sortingLayerName = "UIPopup";
            _canvasGameObject.sortingOrder = 2;
            return _canvasGameObject;
        }

        private void DestroyHandTapCanvas()
        {
            if (_canvasGameObject != null)
            {
                if (debugMode) Debug.Log("[MissionFingerTap] Destroying hand tap canvas");

                Destroy(_canvasGameObject);
            }
        }

        private void OnPopupOpened<T>(T signal)
        {
            // Small delay before showing finger when popup opens
            if (_currentFingerTap == null) return;

            HideFingerTap();
            // The mission system will call ShowFingerTapForMission again after popup opens
        }

        private void OnFTUESignal(string signalId)
        {
            // Hide finger on various FTUE actions
            if (signalId == "HandTapOtherActionDone" || signalId.Contains("ActionDone"))
            {
                HideFingerTap();
            }
        }

        private void LogAvailableFTUEElements()
        {
            var identifiers = FindObjectsByType<FTUEIdentifier>(FindObjectsSortMode.None);
            Debug.Log($"[MissionFingerTap] Available FTUE Elements ({identifiers.Length}):");

            foreach (var identifier in identifiers)
            {
                Debug.Log($"- ID: {identifier.ElementId}, GameObject: {identifier.gameObject.name}, Active: {identifier.gameObject.activeInHierarchy}");
            }
        }
        public int missionIndex = 0;
        private GameObject targetButton;
        private Canvas _canvasGameObject;
        private IMission<long> mission;

        // Public method for manual testing
        [ContextMenu("Test Show Finger Tap")]
        public void TestShowFingerTap()
        {
            var missionManager = GameMissionListener.Instance.MissionManagerLong;
            var activeMissions = missionManager.ActiveMissions;

            if (activeMissions.Count > 0)
            {
                ShowFingerTapForMission(activeMissions[missionIndex]);
            }
            else
            {
                Debug.LogWarning("[MissionFingerTap] No active missions to test");
            }
        }

        [ContextMenu("Test Hide Finger Tap")]
        public void TestHideFingerTap()
        {
            HideFingerTap();
        }
        #endregion
    }

    public class HideHandTap
    {
        public MissionButtonType missionButtonType;
    }
}
