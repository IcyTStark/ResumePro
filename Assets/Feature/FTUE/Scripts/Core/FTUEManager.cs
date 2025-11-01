using Cysharp.Threading.Tasks;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Data;
using Nukebox.Games.IAP;
using Nukebox.Games.Utils;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Core
{
    public class FTUEManager : MonoBehaviour
    {
        #region Variables
        [SerializeField] private FTUEUtilities _utilities;
        private ISignalManager signalManager;
        public FTUEProgressTracker _progressTracker;
        private FTUEContext _currentContext;

        public FTUEContext CurrentContext => _currentContext;
        private CancellationTokenSource _cancellationTokenSource;
        private AnalyticsProviders provider;

        private bool _isRunning = false;
        public event Action OnFTUEFinished;

        public bool IsRunning
        {
            get => _isRunning;
            set
            {
                if (_isRunning != value)
                {
                    _isRunning = value;
                    if (!_isRunning)
                        OnFTUEFinished?.Invoke();
                }
            }
        }

        // Events
        public event Action<FTUESequenceDataSO> SequenceStarted;
        public event Action<FTUESequenceDataSO> SequenceCompleted;
        public event Action<FTUEStepDataSO> StepStarted;
        public event Action<FTUEStepDataSO> StepCompleted;
        public static Action<string> SignalBus;
        #endregion

        #region Methods
        private void Awake()
        {
            ServiceLocator.RegisterService(this);
            _progressTracker ??= new FTUEProgressTracker();
            _utilities = _utilities != null ? _utilities : GetComponent<FTUEUtilities>();

            signalManager = ServiceLocator.GetService<ISignalManager>();
            if (_utilities == null)
            {
                _utilities = gameObject.AddComponent<FTUEUtilities>();
            }

            SetAnalyticsProvider();
        }

        private void SetAnalyticsProvider()
        {
#if UNITY_EDITOR
            provider = AnalyticsProviders.DebugOnly;
            return;
#endif
            provider = AnalyticsProviders.Firebase;
        }

        public async UniTask StartSequence(FTUESequenceDataSO sequence, CancellationToken cancellationToken = default)
        {
            if (sequence.IsCompleted(this))
                return;

            if (_isRunning)
            {
                Debug.LogWarning("FTUE: Cannot start a new sequence while another is running.");
                return;
            }

            IsRunning = true;
            _cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _currentContext = new FTUEContext(this, sequence);

            signalManager.SendSignal<ClosePopupIfOpen>(null);

            try
            {


                // Get saved progress if any
                int startIndex = _progressTracker.GetSequenceProgress(sequence.SequenceId);

                Debug.Log($"FTUE: Starting sequence '{sequence.SequenceId}' from step {startIndex}");
                SequenceStarted?.Invoke(sequence);

                for (int i = startIndex; i < sequence.Steps.Count; i++)
                {
                    FTUEStepDataSO step = sequence.Steps[i];

                    try
                    {
                        await ExecuteStep(step, _cancellationTokenSource.Token);

                        // Save progress after each step
                        _progressTracker.SaveStepProgress(sequence.SequenceId, i);

                        if (_cancellationTokenSource.Token.IsCancellationRequested)
                        {
                            break;
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        Debug.Log("FTUE: Sequence was cancelled.");
                        break;
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"FTUE: Error executing step: {ex}");
                    }
                }

                // Mark sequence as completed
                if (!_cancellationTokenSource.Token.IsCancellationRequested)
                {
                    _progressTracker.MarkSequenceCompleted(sequence.SequenceId);
                    SequenceCompleted?.Invoke(sequence);
                    Debug.Log($"FTUE: Sequence '{sequence.SequenceId}' completed");
                }
            }
            finally
            {
                IsRunning = false;
                _cancellationTokenSource.Dispose();
                _cancellationTokenSource = null;
            }
        }

        public void CancelCurrentSequence()
        {
            _cancellationTokenSource?.Cancel();
        }

        private async UniTask ExecuteStep(FTUEStepDataSO step, CancellationToken cancellationToken)
        {
            _currentContext.SetCurrentStep(step);
            Debug.Log($"FTUE: Starting step '{step.StepId}'");
            StepStarted?.Invoke(step);

            await ExecuteActions(step.BeforeActions, _currentContext, cancellationToken);

            await ExecuteActions(step.DuringActions, _currentContext, cancellationToken);

            await ExecuteActions(step.AfterActions, _currentContext, cancellationToken);


            StepCompleted?.Invoke(step);
            Debug.Log($"FTUE: Completed step '{step.StepId}'");
        }

        private async UniTask ExecuteActions(IReadOnlyList<FTUEActionDataSO> actions, FTUEContext context, CancellationToken cancellationToken)
        {
            var sequenceId = context.CurrentSequence.SequenceId;

            for (int i = 0; i < actions.Count; i++)
            {
                FTUEActionDataSO action = actions[i];
                try
                {
                    // Apply configured delay
                    if (action.Delay > 0)
                    {
                        await UniTask.Delay(TimeSpan.FromSeconds(action.Delay), cancellationToken: cancellationToken);
                    }

                    // Execute the action
                    if (action.WaitForCompletion)
                    {
                        await action.Execute(context).AttachExternalCancellation(cancellationToken);
                    }
                    else
                    {
                        // Fire and forget
                        action.Execute(context).Forget();
                    }

                    _progressTracker.SaveActionProgress(sequenceId, context.CurrentStep.StepId, i);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"FTUE: Error executing action {action.name}: {ex}");
                }
                finally
                {
                    if (!string.IsNullOrEmpty(action.AnalyticEventName))
                    {
                        AnalyticsManager.Instance.LogEvent(action.AnalyticEventName, provider);
                    }
                }
            }
        }

        public FTUEUtilities Utilities => _utilities;

        public bool IsSequenceCompleted(string sequenceId)
        {
            _progressTracker ??= new FTUEProgressTracker();
            return _progressTracker.IsSequenceCompleted(sequenceId);
        }

        public bool IsActionCompleted(string sequenceId,string stepId,int actionIndex)
        {
            _progressTracker ??= new FTUEProgressTracker();
            return _progressTracker.IsActionCompleted(sequenceId,stepId,actionIndex);
        }

        public void ResetProgress(string sequenceId = null)
        {
            _progressTracker.ResetProgress(sequenceId);
        }
#endregion
    }
}
