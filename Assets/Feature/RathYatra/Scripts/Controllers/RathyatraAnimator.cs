using System;
using System.Collections;
using System.Collections.Generic;
using Nukebox.Games.Analytics.Core;
using UnityEngine;
using Utils.ServiceLocator;

public class RathyatraAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;

    private const string MoveParameter = "Move";
    private const string StateParameter = "State";
    private const string UpgradeParameter = "Upgrade";

    public void PlayRathyatraMoveAnimation(Action onComplete = null)
    {
        if (animator.GetCurrentAnimatorStateInfo(1).IsName("Static_Rath"))
        {
            // Do something when in Static_Rath state
            animator.SetTrigger(MoveParameter);

            onComplete?.Invoke();
        }
    }

    public void HandleRathVisualBasedOnLevel(int stateValue)
    {
        animator.SetInteger(StateParameter, stateValue);
    }

    public void UpgradeRathyatra()
    {
        animator.SetTrigger(UpgradeParameter);
    }

    public void OnRathCircleCompleted()
    {
        var rathyatra = ServiceLocator.GetService<Rathyatra>();
        rathyatra.IncrementCount();
    }
}