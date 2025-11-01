using System;
using UnityEngine;

public class CollectableAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;

    private static string CollectedAnimatorString = "Collected";
    private static string IdleAnimatorString = "Idle";

    public void PlayIdleAnimation()
    {
        animator.SetTrigger(IdleAnimatorString);
    }

    public void PlayCollectionAnimation()
    {
        animator.SetTrigger(CollectedAnimatorString);
    }
}
