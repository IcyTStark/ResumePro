using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using NaughtyAttributes;
using System;
using Nukebox.Games.CustomYieldInstructions;

public class FacilityAnimator : MonoBehaviour
{
    private const string UNLOCKPARAMETER = "Unlock";
    private const string UPGRADEPARAMETER = "Upgrade";
    private const string STATEPARAMETER = "State";

    private const string MINORUPGRADE = "MinorUpgrade";
    private const string CLICK = "Upgrading";
    [SerializeField] private Animator animator;

    [SerializeField] private float stopDelay = 0.01f;

    public void SpawnFacility()
    {
        animator.SetTrigger(UNLOCKPARAMETER);
    }

    public void UpgradeFacility()
    {
        animator.SetTrigger(UPGRADEPARAMETER);  
    }

    public void UpgradeTemple(int stateValue)
    {
        animator.SetInteger(STATEPARAMETER, stateValue);
    }

    public void PlayMinorUpgrade()
    {
        animator.SetTrigger(MINORUPGRADE);
    }

    public void PlayButtonClickEffect(bool inState)
    {
        StartCoroutine(ToggleClickEffect(inState));
    }

    public IEnumerator ToggleClickEffect(bool inState)
    {
        yield return YieldInstructionPool.WaitForSecondsPooled(inState ? 0 : stopDelay);
        animator.SetBool(CLICK, inState);
    }
}