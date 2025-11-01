using Nukebox.Games.Core;
using Nukebox.Games.FTUE.Model;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.MissionSystem;
using Nukebox.Games.Utils;
using Nukebox.Input;
using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.FTUE.Controller
{
    public class FTUEController : MonoBehaviour
    {
        #region Variables
        public static FTUEController Instance { get; private set; }

        [SerializeField] private FTUEDataSO ftueData;

        private FTUEModel ftueModel = new FTUEModel();
        private int currentStepIndex;

        private Action onFTUEComplete;
        private Action<FTUEStepInfo> onStepStart;
        private Action onStepEnd;
        private ISignalManager signalManager;
        private NarrationInitSignal narrationInitSignal;
        private bool clickedOnHighlight;
        private bool waitForActionToComplete;

#if UNITY_EDITOR
        [SerializeField] private bool shouldPlayFTUE = false;
#endif

        #endregion

        #region Unity Methods
        private void Start()
        {
#if UNITY_EDITOR
            if (!shouldPlayFTUE)
                return;
#endif
            StartAsync();
        }

        private async Task StartAsync()
        {
            var _ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            await _ftueManager.StartSequenceAsync("sequence1");
            await _ftueManager.StartSequenceAsync("sequence2");
            await _ftueManager.StartSequenceAsync("sequence3");
            await _ftueManager.StartSequenceAsync("sequence4");

            //await _ftueManager.StartSequenceAsync("sequence5");
            //await _ftueManager.StartSequenceAsync("sequence6");

            //var gameData = SaveSystemHelper.GameData.Data;
            //if (gameData != null && gameData.divinityLevel == 0)
            //{
            //    var missionM078 = GameMissionListener.Instance.MissionManagerLong.GetMission("M078");
            //    var missionM079 = GameMissionListener.Instance.MissionManagerLong.GetMission("M079");
            //    if (!missionM078.IsClaimed)
            //        await _ftueManager.StartSequenceAsync("sequence10");
            //    if (!missionM079.IsClaimed)
            //        await _ftueManager.StartSequenceAsync("sequence11");
            //}

        }
        #endregion

        /*
        #region Methods
        private void Start()
        {
            signalManager ??= ServiceLocator.GetService<ISignalManager>();

            StartFTUE(() =>
            {
                Debug.Log("[FTUE] onComplete");
                signalManager.SendSignal<HideNarration>();
            }, step =>
            {
                Debug.Log("[FTUE] stepStartCallback: " + step.ftueID);
            }, () =>
            {
                Debug.Log("[FTUE] stepEndCallback");
            });
        }

        public void StartFTUE(Action onComplete, Action<FTUEStepInfo> stepStartCallback, Action stepEndCallback)
        {
            onFTUEComplete = onComplete;
            onStepStart = stepStartCallback;
            onStepEnd = stepEndCallback;

            currentStepIndex = ftueModel.GetSavedProgress();
            StartCoroutine(PlayFTUE());
        }

        private IEnumerator PlayFTUE()
        {
            while (currentStepIndex < ftueData.fTUEStepInfos.Count)
            {
                FTUEStepInfo currentStep = ftueData.fTUEStepInfos[currentStepIndex];

                yield return ExecutePreStepActions(currentStep);

                onStepStart?.Invoke(currentStep);

                yield return HandleNarration(currentStep);

                if (currentStep.action)
                {
                    yield return ExecuteStepAction(currentStep);
                }

                GameObject highlightedObject = null;
                if (currentStep.highlightItem)
                {
                    highlightedObject = SetupHighlightedObject(currentStep);
                }

                if (currentStep.handTap)
                {
                    yield return HandleHandTap(currentStep, highlightedObject);
                }

                if (highlightedObject != null && highlightedObject.TryGetComponent<Canvas>(out var canvas))
                {
                    canvas.overrideSorting = false;
                }

                onStepEnd?.Invoke();

                ftueModel.SaveProgress(++currentStepIndex);
                yield return YieldInstructionPool.WaitForSecondsPooled(0.5f);
            }

            CompleteFTUE();
        }

        private IEnumerator ExecutePreStepActions(FTUEStepInfo step)
        {
            if (step.conditionToShow)
            {
                waitForActionToComplete = false;
                signalManager?.SendSignal(new FTUEActionBeforeSignal { ftueId = step.ftueID, callback = OnActionToShowFTUECompleted });
                signalManager?.AddListener<FTUEActionBeforeSignal>(OnCompletingActionBeforeShow);
                yield return new WaitUntil(() => waitForActionToComplete);
            }
        }

        private IEnumerator HandleNarration(FTUEStepInfo step)
        {
            if (step.narrationSteps != null)
            {
                bool narrationFinished = false;

                InitializeNarrationSignal(step, () => narrationFinished = true);

                signalManager.SendSignal(narrationInitSignal);
                yield return new WaitUntil(() => narrationFinished || step.handTap);
            }
            else
            {
                signalManager.SendSignal<HideNarration>();
            }
        }

        private void InitializeNarrationSignal(FTUEStepInfo step, Action callback)
        {
            if (narrationInitSignal == null)
            {
                narrationInitSignal = new NarrationInitSignal
                {
                    narrationDataSO = step.narrationSteps,
                    callback = callback
                };
            }
            else
            {
                narrationInitSignal.narrationDataSO = step.narrationSteps;
                narrationInitSignal.callback = callback;
            }
        }

        private IEnumerator ExecuteStepAction(FTUEStepInfo step)
        {
            if (step.actionType == ActionType.MoveCamera)
            {
                yield return MoveCameraToTarget(step);
            }
        }

        private IEnumerator MoveCameraToTarget(FTUEStepInfo step)
        {
            GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(true);

            bool cameraMoveFinished = false;
            Debug.Log("[FTUE] Triggering Camera Pan to Wash Outlet.");

            var cameraMovement = FindFirstObjectByType<PrimaryMeta.CameraMovement>();
            if (cameraMovement != null)
            {
                GameObject targetObject = GameObject.FindWithTag("WashArea") ?? FindDisabledObjectByTag(step.cameraPanItemTag);
                if (targetObject != null)
                {
                    cameraMovement.MoveCameraToTransform(targetObject.transform, () => cameraMoveFinished = true);
                }
                else
                {
                    cameraMoveFinished = true;
                }

                yield return new WaitUntil(() => cameraMoveFinished);
            }

            GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(false);
            Debug.Log("[FTUE] Camera Pan Complete. Moving to next dialogue.");
        }

        private GameObject SetupHighlightedObject(FTUEStepInfo step)
        {
            GameObject targetObject = GameObject.FindWithTag(step.highlightItemTag) ?? FindDisabledObjectByTag(step.highlightItemTag);
            if (targetObject == null) return null;

            Canvas canvas;

            if (!targetObject.TryGetComponent<Canvas>(out canvas))
            {
                canvas = targetObject.AddComponent<Canvas>();

                if (!targetObject.TryGetComponent<GraphicRaycaster>(out _))
                {
                    targetObject.AddComponent<GraphicRaycaster>();
                }
            }

            // Set up canvas sorting
            canvas.overrideSorting = true;
            canvas.sortingLayerName = step.sortingLayerName;
            canvas.sortingOrder = step.sortingOrder;

            return targetObject;
        }

        private IEnumerator HandleHandTap(FTUEStepInfo step, GameObject targetObject)
        {
            if (targetObject == null) yield break;

            clickedOnHighlight = false;
            Vector3 offset = new Vector3(step.handTapPositionOffset.x, step.handTapPositionOffset.y, 0);

            signalManager?.SendSignal(new FTUEHandInitSignal
            {
                canShow = true,
                handPosition = targetObject.transform.position + offset,
                canShowOverlay = step.narrationSteps == null
            });

            signalManager?.AddListener<FTUEActionListenerSignal>(OnFTUEClickActionCompleted);
            yield return new WaitUntil(() => clickedOnHighlight);

            signalManager?.SendSignal(new FTUEHandInitSignal
            {
                canShow = false,
                handPosition = step.handTapPositionOffset
            });
        }

        private void OnCompletingActionBeforeShow(FTUEActionBeforeSignal signal)
        {
            signalManager?.RemoveListener<FTUEActionBeforeSignal>(OnCompletingActionBeforeShow);
            waitForActionToComplete = true;
        }

        private void OnActionToShowFTUECompleted()
        {
            waitForActionToComplete = true;
        }

        private void OnFTUEClickActionCompleted(FTUEActionListenerSignal signal)
        {
            clickedOnHighlight = true;
            signalManager?.RemoveListener<FTUEActionListenerSignal>(OnFTUEClickActionCompleted);
        }

        public GameObject FindDisabledObjectByTag(string tag)
        {
            GameObject[] allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (GameObject obj in allObjects)
            {
                if (obj.CompareTag(tag))
                {
                    return obj; // Return the first found object
                }
            }
            return null; // Return null if not found
        }

        private void CompleteFTUE()
        {
            GameUIInteractionBlockManager.Instance.BlockUnblockInteraction(false);
            ftueModel.MarkComplete();
            onFTUEComplete?.Invoke();
        }

        public void ResetFTUE()
        {
            ftueModel.ResetProgress();
            Debug.Log("FTUE Progress Reset.");
        }
        #endregion
    }
        */
    }

    public class FTUEActionListenerSignal
    {

    }

    public class FTUEHandInitSignal
    {
        public bool canShow;
        public Vector2 handPosition;
        public bool canShowOverlay;
    }

    public class FTUEActionBeforeSignal
    {
        public string ftueId;
        public Action callback;
    }
}
