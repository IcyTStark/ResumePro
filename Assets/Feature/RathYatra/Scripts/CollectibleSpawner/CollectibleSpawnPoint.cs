using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CollectibleSpawnPoint : MonoBehaviour
{
    [Header("Point Properties: ")]
    [SerializeField] private bool isPointFree = true;
    [SerializeField] private RathyatraCollectible assignedCollectible;

    public bool IsPointFree
    {
        get => isPointFree;
        set => isPointFree = value;
    }

    public RathyatraCollectible AssignedCollectible
    {
        get => assignedCollectible;
        set => assignedCollectible = value;
    }
}