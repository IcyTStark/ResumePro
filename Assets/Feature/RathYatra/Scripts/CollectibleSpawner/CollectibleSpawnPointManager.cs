using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Utils.ServiceLocator;
using Utils.Signals;

using System.Linq;
using Nukebox.Games.Core;
using Nukebox.Games.Actions;

public class CollectibleSpawnPointManager : MonoBehaviour
{
    [Header("Collectible Spawn Points")]
    [SerializeField] private List<CollectibleSpawnPoint> collectibleSpawnPoints;
    public bool shouldIgnoreTap;
    private ISignalManager signalManager;

    private void Awake()
    {
        ServiceLocator.RegisterService(this);
    }

    public void OnEnable()
    {
        signalManager ??= ServiceLocator.GetService<ISignalManager>();
        signalManager.AddListener<OnSpawnOfferingAction>(OnSpawnOffering);
        signalManager.AddListener<OnCollectOfferingAction>(OnCollectOffering);
    }

    public void OnDisable()
    {
        signalManager.RemoveListener<OnSpawnOfferingAction>(OnSpawnOffering);
        signalManager.RemoveListener<OnCollectOfferingAction>(OnCollectOffering);
    }

    private void OnSpawnOffering(OnSpawnOfferingAction action)
    {
        shouldIgnoreTap = true;
    }

    private void OnCollectOffering(OnCollectOfferingAction action)
    {
        shouldIgnoreTap = false;
    }

    public CollectibleSpawnPoint ReturnEmptyPoint()
    {
        var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
        if (!ftueManager.IsSequenceCompleted("sequence21"))
        {
            return collectibleSpawnPoints.FirstOrDefault();
        }

        bool areAllPointsFull = ReturnIfAllPointsAreFull();

        if(areAllPointsFull)
        {
            var randomNumber = Random.Range(0, collectibleSpawnPoints.Count);
            return collectibleSpawnPoints[randomNumber];
        }
        else
        {
            var randomNumber = Random.Range(0, collectibleSpawnPoints.Count);
            var collectibleSpawnPointSelected = collectibleSpawnPoints[randomNumber];

            while(!collectibleSpawnPointSelected.IsPointFree)
            {
                randomNumber = Random.Range(0, collectibleSpawnPoints.Count);
                collectibleSpawnPointSelected = collectibleSpawnPoints[randomNumber];
            }
            return collectibleSpawnPointSelected;
        }
    }

    private bool ReturnIfAllPointsAreFull()
    {
        return collectibleSpawnPoints.All(c => !c.IsPointFree);
    }
}