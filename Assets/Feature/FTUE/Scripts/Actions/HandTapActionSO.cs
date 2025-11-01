using Cysharp.Threading.Tasks;
using NaughtyAttributes;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using Nukebox.Games.Utils;
using System;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "HandTapAction", menuName = "FTUE/Actions/HandTap")]
    public class HandTapActionSO : FTUEActionDataSO
    {
        #region Variables
        private int sortingOrder = 22000;

        [SerializeField] private bool canEnabledBlocker = false;
        [SerializeField] private string _targetElementId;
        [SerializeField] private bool _waitForUserTap = true;
        [SerializeField] private float _tapAnimationDuration = 1.5f;
        [SerializeField] private int _maxTapRepetitions = 3;
        [SerializeField] private Vector2 offsetPostion;
        [SerializeField] private bool spawnUnderTargetElement = true;
        [SerializeField] private bool localPosition = false;
        [SerializeField] private bool disableCanvasOverride = false;
        [SerializeField] private bool isUI = true;
        [SerializeField] private string colliderTag = "";
        [SerializeField] private bool canSkinIfCompleted = false;
        [ShowIf(nameof(canSkinIfCompleted))][SerializeField] private int stepIndex;

        [Header("Repetitive Action Settings")]
        [SerializeField] private bool trackUpgrades = false;
        [SerializeField] private int expectedUpgrades = 1;
        [SerializeField] private string upgradeSignalId = "FacilityUpgradeCompleted";
        [SerializeField] private string facilityType = "ShoeLocker"; // NEW: For persistent tracking
        [SerializeField] private bool useActualFacilityLevel = true; // NEW: Use facility's actual upgrade level
        [SerializeField] private bool changeHandScale = false;
        [ShowIf(nameof(changeHandScale))][SerializeField] private Vector3 handScale;

        // Private fields
        private int upgradeCount = 0;
        private int startingUpgradeLevel = 0; // NEW: Starting level when FTUE begins
        private string persistentKey = ""; // NEW: Key for saving progress
        private GameObject _handTapObject;
        private GameObject _targetElement;
        private CancellationTokenSource _animationCts;
        #endregion

        #region Methods
        public override async UniTask Execute(FTUEContext context)
        {
            Debug.Log("[FTUE] Execute started");

            if (canSkinIfCompleted)
            {
                bool isCompleted = context.Manager.IsActionCompleted(context.CurrentSequence.SequenceId, context.CurrentStep.StepId, stepIndex);
                Debug.Log($"[FTUE] canSkinIfCompleted is true. Action already completed: {isCompleted}");
                if (isCompleted)
                {
                    return;
                }
            }

            Debug.Log($"[FTUE] Looking for target UI element with ID: {_targetElementId}");
            _targetElement = context.GetCachedUIElement(_targetElementId);
            if (_targetElement == null)
            {
                _targetElement = context.Manager.Utilities.FindElementById(_targetElementId);
                if (_targetElement != null)
                {
                    context.CacheUIElement(_targetElementId, _targetElement);
                    Debug.Log("[FTUE] Target element found and cached.");
                }
            }

            if (_targetElement == null)
            {
                Debug.LogError($"[FTUE] Could not find element with ID '{_targetElementId}'");
                return;
            }

            // NEW: Initialize persistent upgrade tracking
            if (trackUpgrades)
            {
                InitializePersistentUpgradeTracking(context);
            }

            Canvas canvas = disableCanvasOverride ? null : SortElement();
            Debug.Log($"[FTUE] Canvas override {(disableCanvasOverride ? "disabled" : "enabled")}");

            _handTapObject = context.Manager.Utilities.CreateHandTap(_targetElement, offsetPostion, localPosition, spawnUnderTargetElement);
            Debug.Log("[FTUE] Hand tap object created.");
            if (changeHandScale)
            {
                _handTapObject.transform.GetChild(0).GetChild(0).gameObject.transform.localScale = handScale;
            }
            _animationCts = new CancellationTokenSource();
            var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(_animationCts.Token, context.Manager.GetCancellationToken());

            AnimateHandTap(context, _handTapObject.transform.GetChild(0).GetChild(0).gameObject, _maxTapRepetitions, linkedCts.Token).Forget();
            Debug.Log("[FTUE] Hand tap animation started.");

            if (_waitForUserTap)
            {
                try
                {
                    bool blockerCondition = (canvas ? canvas.overrideSorting : false) || canEnabledBlocker;
                    context.Manager.gameObject.transform.GetChild(0).gameObject.SetActive(blockerCondition);
                    Debug.Log($"[FTUE Blocker] Blocker enabled: {blockerCondition}");

                    if (trackUpgrades)
                    {
                        FTUEManager.SignalBus += OnUpgradeReceived;
                        Debug.Log($"[FTUE] Tracking upgrades started. Current: {upgradeCount}, Expected: {expectedUpgrades}");

                        //await context.Manager.Utilities.WaitForTapOnElement(_targetElement, linkedCts.Token, isUI, colliderTag);
                        Debug.Log("[FTUE] Tap on element detected (before upgrade tracking).");
                        FTUEManager.SignalBus?.Invoke("FTUE_HandClickDone");

                        await UniTask.WaitUntil(() => IsUpgradeTargetReached() || linkedCts.Token.IsCancellationRequested,
                                                 cancellationToken: linkedCts.Token);
                        Debug.Log($"[FTUE] Upgrade condition met. Current: {upgradeCount}, Expected: {expectedUpgrades}");

                        FTUEManager.SignalBus -= OnUpgradeReceived;
                        Debug.Log("[FTUE] Tracking upgrades ended.");

                        // Save completion state
                        SaveUpgradeCompletion(context);
                    }
                    else
                    {
                        await context.Manager.Utilities.WaitForTapOnElement(_targetElement, linkedCts.Token, isUI, colliderTag);
                        Debug.Log("[FTUE] Tap on element detected.");
                        FTUEManager.SignalBus?.Invoke("FTUE_HandClickDone");
                    }

                    if (canvas != null)
                    {
                        canvas.overrideSorting = false;
                        Debug.Log("[FTUE] Canvas override sorting reset.");
                        Debug.Log($"[FTUE] Force reset canvas override sorting on cleanup: {canvas.name}");
                        await UniTask.Yield(); // 👈 wait one frame
                        Debug.Log($"[FTUE] After yield, canvas overrideSorting is: {canvas.overrideSorting}");
                    }

                    FTUEManager.SignalBus?.Invoke("FTUE_HandClickDone");
                }
                finally
                {
                    Debug.Log("[FTUE] Cleaning up animation and tap objects.");

                    _animationCts.Cancel();
                    _animationCts.Dispose();
                    _animationCts = null;

                    if (_handTapObject != null)
                    {
                        Destroy(_handTapObject);
                        _handTapObject = null;
                        Debug.Log("[FTUE] Hand tap object destroyed.");
                    }

                    context.Manager.gameObject.transform.GetChild(0).gameObject.SetActive(false);
                    Debug.Log("[FTUE Blocker] Blocker disabled.");
                }
            }
            else
            {
                Debug.Log($"[FTUE] Waiting for {_tapAnimationDuration * 2} seconds (auto-tap delay)");
                await UniTask.Delay(TimeSpan.FromSeconds(_tapAnimationDuration * 2), cancellationToken: context.Manager.GetCancellationToken());

                if (canvas)
                {
                    canvas.overrideSorting = false;
                    Debug.Log("[FTUE] Canvas override sorting reset (no user tap).");
                }

                _animationCts.Cancel();
                _animationCts.Dispose();
                _animationCts = null;

                if (_handTapObject != null)
                {
                    Destroy(_handTapObject);
                    _handTapObject = null;
                    Debug.Log("[FTUE] Hand tap object destroyed (no user tap).");
                }
            }

            Debug.Log("[FTUE] Execute completed.");
        }

        #region NEW: Persistent Upgrade Tracking
        private void InitializePersistentUpgradeTracking(FTUEContext context)
        {
            // Create persistent key for this specific upgrade tracking
            persistentKey = $"FTUE_UpgradeCount_{facilityType}_{context.CurrentSequence.SequenceId}_{context.CurrentStep.StepId}";

            if (useActualFacilityLevel)
            {
                // Get actual facility upgrade level
                int currentFacilityLevel = GetCurrentFacilityUpgradeLevel();

                // Check if this is first time running this FTUE step
                if (!PlayerPrefs.HasKey(persistentKey + "_Started"))
                {
                    // First time - save starting level
                    startingUpgradeLevel = currentFacilityLevel;
                    PlayerPrefs.SetInt(persistentKey + "_StartLevel", startingUpgradeLevel);
                    PlayerPrefs.SetInt(persistentKey + "_Started", 1);
                    upgradeCount = 0;

                    Debug.Log($"[FTUE] First time tracking. Starting level: {startingUpgradeLevel}");
                }
                else
                {
                    // Continuing from previous session - calculate progress
                    startingUpgradeLevel = PlayerPrefs.GetInt(persistentKey + "_StartLevel", 0);
                    upgradeCount = currentFacilityLevel - startingUpgradeLevel;

                    Debug.Log($"[FTUE] Continuing tracking. Start: {startingUpgradeLevel}, Current: {currentFacilityLevel}, Progress: {upgradeCount}");
                }
            }
            else
            {
                // Use saved upgrade count
                upgradeCount = PlayerPrefs.GetInt(persistentKey, 0);
                Debug.Log($"[FTUE] Loaded upgrade count from save: {upgradeCount}");
            }

            PlayerPrefs.Save();
        }

        private int GetCurrentFacilityUpgradeLevel()
        {
            try
            {
                // Find the facility and get its current upgrade level
                var facilityManager = ServiceLocator.GetService<FacilityManager>();
                if (facilityManager != null)
                {
                    //var facility = facilityManager.GetFacilityByEnumType(GetFacilityTypeFromString(facilityType)); // Assuming instance 1 for FTUE
                    var facility = facilityManager.AvailableFacilities.Find(x => x.FacilityType == GetFacilityTypeFromString(facilityType) && x.FacilityInstanceCount == 1);
                    if (facility != null)
                    {
                        // For shoe locker, typically use ServeTimeLevel as the upgrade level
                        return facility.FacilityType == FacilityTypes.WASHAREA ? facility.CapacityLevel : facility.ServeTimeLevel;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FTUE] Could not get facility level: {ex.Message}");
            }

            return 0;
        }

        private FacilityTypes GetFacilityTypeFromString(string facilityTypeString)
        {
            return facilityTypeString.ToUpper() switch
            {
                "SHOELOCKER" => FacilityTypes.SHOELOCKER,
                "WATERCLEANSE" => FacilityTypes.WASHAREA,
                "PRASADCOUNTER" => FacilityTypes.PRASADCOUNTER,
                "FLOWERSHOP" => FacilityTypes.FLOWERSHOP,
                _ => FacilityTypes.SHOELOCKER
            };
        }

        private bool IsUpgradeTargetReached()
        {
            if (useActualFacilityLevel)
            {
                // Check actual facility level vs target
                int currentLevel = GetCurrentFacilityUpgradeLevel();
                int upgradesPerformed = currentLevel - startingUpgradeLevel;

                //Debug.Log("[Upgrade]: ");

                return upgradesPerformed >= expectedUpgrades;
            }
            else
            {
                // Check upgrade count
                return upgradeCount >= expectedUpgrades;
            }
        }

        private void OnUpgradeReceived(string signalId)
        {
            if (signalId == upgradeSignalId)
            {
                upgradeCount++;

                // Save progress immediately
                if (!string.IsNullOrEmpty(persistentKey))
                {
                    PlayerPrefs.SetInt(persistentKey, upgradeCount);
                    PlayerPrefs.Save();
                }

                Debug.Log($"[FTUE] Upgrade received. Count: {upgradeCount}/{expectedUpgrades} (Saved)");
            }
        }

        private void SaveUpgradeCompletion(FTUEContext context)
        {
            // Mark this upgrade FTUE as completed
            if (context.Manager != null && context.Manager._progressTracker != null)
            {
                string completionKey = $"FTUE_UpgradeComplete_{facilityType}_{context.CurrentSequence.SequenceId}";
                PlayerPrefs.SetInt(completionKey, 1);

                context.Manager._progressTracker.SaveActionProgress(
                    context.CurrentSequence.SequenceId,
                    context.CurrentStep.StepId,
                    stepIndex);

                Debug.Log($"[FTUE] Upgrade completion saved for {facilityType}");
            }

            // Clean up temporary tracking data
            if (!string.IsNullOrEmpty(persistentKey))
            {
                PlayerPrefs.DeleteKey(persistentKey);
                PlayerPrefs.DeleteKey(persistentKey + "_Started");
                PlayerPrefs.DeleteKey(persistentKey + "_StartLevel");
                PlayerPrefs.Save();
            }
        }

        // Public method to check if upgrade FTUE is completed
        public static bool IsUpgradeFTUECompleted(string facilityType, string sequenceId)
        {
            string completionKey = $"FTUE_UpgradeComplete_{facilityType}_{sequenceId}";
            return PlayerPrefs.GetInt(completionKey, 0) == 1;
        }

        // Public method to reset upgrade FTUE for testing
        [Button("Reset Upgrade FTUE Progress")]
        public void ResetUpgradeProgress()
        {
            string keyPattern = $"FTUE_UpgradeCount_{facilityType}_";
            string completionPattern = $"FTUE_UpgradeComplete_{facilityType}_";

            // Note: PlayerPrefs doesn't have a way to iterate keys, so this is for current session only
            Debug.Log($"[FTUE] Reset upgrade progress for {facilityType} (restart game to fully reset)");
        }
        #endregion

        private Canvas SortElement()
        {
            Canvas canvas;

            if (!_targetElement.TryGetComponent<Canvas>(out canvas))
            {
                canvas = _targetElement.AddComponent<Canvas>();

                if (!_targetElement.TryGetComponent<GraphicRaycaster>(out _))
                {
                    _targetElement.AddComponent<GraphicRaycaster>();
                }
            }

            bool oldActive = _targetElement.activeSelf;
            if (!oldActive)
            {
                _targetElement.SetActive(true);
            }

            canvas.overrideSorting = true;
            Debug.Log("Override Sorting: " + canvas.overrideSorting);
            canvas.sortingLayerName = "UIPopup";
            canvas.sortingOrder = sortingOrder;
            return canvas;
        }

        private async UniTask AnimateHandTap(FTUEContext context, GameObject handObject, int repetitions, CancellationToken cancellationToken)
        {
            Animator animator = handObject.GetComponent<Animator>();

            if (animator == null)
            {
                for (int i = 0; i < repetitions || repetitions <= 0; i++)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    float elapsedTime = 0f;
                    while (elapsedTime < _tapAnimationDuration / 2)
                    {
                        if (cancellationToken.IsCancellationRequested)
                            break;

                        float scale = Mathf.Lerp(1f, 0.7f, elapsedTime / (_tapAnimationDuration / 2));
                        handObject.transform.localScale = new Vector3(scale, scale, scale);

                        await UniTask.Yield(cancellationToken);
                        elapsedTime += Time.deltaTime;
                    }

                    elapsedTime = 0f;
                    while (elapsedTime < _tapAnimationDuration / 2)
                    {
                        if (cancellationToken.IsCancellationRequested)
                            break;

                        float scale = Mathf.Lerp(0.7f, 1f, elapsedTime / (_tapAnimationDuration / 2));
                        handObject.transform.localScale = new Vector3(scale, scale, scale);

                        await UniTask.Yield(cancellationToken);
                        elapsedTime += Time.deltaTime;
                    }

                    await UniTask.Delay(TimeSpan.FromSeconds(0.5f), cancellationToken: cancellationToken);
                }
            }
            else
            {
                for (int i = 0; i < repetitions || repetitions <= 0; i++)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    animator.SetTrigger("ClickOrTap");
                    await UniTask.Delay(TimeSpan.FromSeconds(_tapAnimationDuration), cancellationToken: cancellationToken);
                }
            }
        }

        public override UniTask Cleanup(FTUEContext context)
        {
            _animationCts?.Cancel();
            _animationCts?.Dispose();
            _animationCts = null;

            if (_handTapObject != null)
            {
                Destroy(_handTapObject);
                _handTapObject = null;
            }

            return UniTask.CompletedTask;
        }

        private Vector3 _originalPosition;
        private bool _positionInitialized = false;

        [Button]
        public void SetupHandTapPosition()
        {
            if (_handTapObject != null)
            {
                var target = _handTapObject.transform.GetChild(0).GetChild(0);

                if (!_positionInitialized)
                {
                    _originalPosition = localPosition ? target.localPosition : target.position;
                    _positionInitialized = true;
                }

                if (!localPosition)
                {
                    target.position = _originalPosition + new Vector3(offsetPostion.x, offsetPostion.y, 0);
                }
                else
                {
                    target.localPosition = _originalPosition + new Vector3(offsetPostion.x, offsetPostion.y, 0);
                }
            }
        }

        [Button]
        public void ResetHandTapOriginalPosition()
        {
            _positionInitialized = false;
        }
        #endregion
    }
}