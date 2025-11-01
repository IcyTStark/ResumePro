using System;
using System.Collections;
using System.Collections.Generic;
using Nukebox.Games.Core;
using Nukebox.Games.CustomYieldInstructions;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Utils.ServiceLocator;

public class HoldButton : Button
{
    [SerializeField] private ButtonHoldAndClickConfig _config;
    private bool _isHoldingButton = false;
    private bool _hasTriggeredHold = false; // New flag to track if hold has been triggered
    private Coroutine _holdCoroutine;
    private Coroutine _clickDelayCoroutine;

    public float holdDelay = 0.5f;
    public event Action onButtonClick;
    public event Action onClickAction;
    public event Action onReleaseAction;

    // Track if we need to call release action
    private bool _shouldCallReleaseAction = false;

    protected override void Awake()
    {
        base.Awake();
        LoadConfigIfNeeded();
    }

    /// <summary>
    /// Attempts to load a config if one isn't already assigned
    /// </summary>
    private void LoadConfigIfNeeded()
    {
        if (_config != null)
            return;
        _config = Resources.Load<ButtonHoldAndClickConfig>("ButtonHoldAndClickConfig");
    }

    public void AssignButtonFunction(Action action)
    {
        onButtonClick = action;
    }

    public void AssignButtonActions(Action onClickAction, Action onReleaseAction)
    {
        this.onClickAction = onClickAction;
        this.onReleaseAction = onReleaseAction;
    }

    public override void OnPointerClick(PointerEventData eventData)
    {
        base.OnPointerClick(eventData);

        //var _ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
        //if (_ftueManager != null && _ftueManager.IsSequenceCompleted("sequence2") && !_ftueManager.IsSequenceCompleted("sequence3"))
        //    return;

        // Only trigger click if we haven't already triggered a hold action
        if (!_hasTriggeredHold)
        {
            if (onButtonClick != null)
                onButtonClick.Invoke();
            else
                onClick.Invoke();
        }
    }

    public override void OnPointerDown(PointerEventData eventData)
    {
        base.OnPointerDown(eventData);

        if (!_isHoldingButton && interactable)
        {
            //var _ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            //if (_ftueManager != null && _ftueManager.IsSequenceCompleted("sequence2") && !_ftueManager.IsSequenceCompleted("sequence3"))
            //    return;

            _isHoldingButton = true;
            _hasTriggeredHold = false;

            // Call the click action immediately for visual feedback
            onClickAction?.Invoke();
            _shouldCallReleaseAction = true;

            // Start the hold coroutine with initial delay
            _holdCoroutine = StartCoroutine(UpgradeCoroutine());
        }
    }

    public override void OnPointerUp(PointerEventData eventData)
    {
        base.OnPointerUp(eventData);

        CleanupHoldState();
    }

    public override void OnPointerExit(PointerEventData eventData)
    {
        base.OnPointerExit(eventData);

        // Also cleanup when pointer exits the button area
        CleanupHoldState();
    }

    private void CleanupHoldState()
    {
        _isHoldingButton = false;

        // Stop all coroutines
        if (_holdCoroutine != null)
        {
            StopCoroutine(_holdCoroutine);
            _holdCoroutine = null;
        }

        if (_clickDelayCoroutine != null)
        {
            StopCoroutine(_clickDelayCoroutine);
            _clickDelayCoroutine = null;
        }

        // Always call release action if we had called click action
        if (_shouldCallReleaseAction)
        {
            onReleaseAction?.Invoke();
            _shouldCallReleaseAction = false;
        }
    }

    private IEnumerator UpgradeCoroutine()
    {
        // Wait for the hold delay before starting repeated actions
        float delayTime = 0;
#if UNITY_EDITOR
        delayTime = holdDelay * 0.5f; // Shorter delay in editor for testing
#else
        delayTime = holdDelay;
#endif

        yield return YieldInstructionPool.WaitForSecondsPooled(delayTime);

        // If still holding after delay, mark as hold triggered and start repeating
        if (_isHoldingButton)
        {
            _hasTriggeredHold = true;

            // First hold action
            if (onButtonClick != null)
                onButtonClick.Invoke();
            else
                onClick.Invoke();

            // Continue with repeated actions
            while (_isHoldingButton)
            {
                float repeatInterval = 0;
#if UNITY_EDITOR
                repeatInterval = 0.1f;
#else
                repeatInterval = _config?.HoldRepeatInterval ?? 0.2f;
#endif

                yield return YieldInstructionPool.WaitForSecondsPooled(repeatInterval);

                if (_isHoldingButton)
                {
                    if (onButtonClick != null)
                        onButtonClick.Invoke();
                    else
                        onClick.Invoke();
                }
            }
        }
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        // Cleanup when disabled
        CleanupHoldState();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        // Cleanup when destroyed
        CleanupHoldState();
    }
}