using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class ChangeCharacterState : MonoBehaviour
{
    [SerializeField] private List<Animator> characterAnimators;

    private const string WALKINGPARAM = "isWalking";
    private int walkingHash;

    private void Awake()
    {
        walkingHash = Animator.StringToHash(WALKINGPARAM);
    }

    public void SetAllIdle()
    {
        foreach (var animator in characterAnimators)
        {
            animator.SetBool(walkingHash, false);
        }
    }
    public void SetAllWalking()
    {
        foreach (var animator in characterAnimators)
        {
            animator.SetBool(walkingHash, true);
        }
    }
}
