using System.Collections;
using System.Collections.Generic;
//using MoreMountains.NiceVibrations;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

public class HudOutAnimatorController : MonoBehaviour
{
    [SerializeField] [NaughtyAttributes.ReadOnly] private Animator animator;

    private ISignalManager signalManager;

    private void Awake()
    {
        TryGetComponent(out animator);

        signalManager = ServiceLocator.GetService<ISignalManager>();
    }
     
    private void OnEnable()
    {
        signalManager.AddListener<BringInHUDSignal>(EnableOrDisableHUD);
        signalManager.AddListener<MoveOutSideHUDSignal>(MoveOutSideHUD);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<BringInHUDSignal>(EnableOrDisableHUD);
        signalManager.RemoveListener<MoveOutSideHUDSignal>(MoveOutSideHUD);
    }

    private void EnableOrDisableHUD(BringInHUDSignal signal)
    {
        if (animator != null)
        {
            animator.SetBool("moveOut", signal.moveOutHUD);
        }
    }

    private void MoveOutSideHUD(MoveOutSideHUDSignal signal)
    {
        if (animator != null)
        {
            animator.SetBool("SideHUDout", signal.moveOutHUD);
        }
    }
}

public class MoveOutSideHUDSignal
{
    public bool moveOutHUD;
}