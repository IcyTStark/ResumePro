using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Utils.ServiceLocator;
using Utils.Signals;

using NaughtyAttributes;

public class FacilitySpawnSystem : MonoBehaviour
{
    private ISignalManager signalManager;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    public void SpawnFacility(Facility unlockedFacilityToSpawn, Vector3 facilityPosition, FacilityDirections facilityDirections, int facilityInstanceCount)
    {
        unlockedFacilityToSpawn.SpawnUnlockedFacility(facilityPosition, facilityDirections, facilityInstanceCount);

        //UpdateNavmesh();
    }

    [Button()]
    /// <summary>
    /// Updates Navmesh on a new building spawn
    /// </summary>
    private void UpdateNavmesh()
    {
        BakeNavMeshSignal signal = new(); 

        signalManager.SendSignal(signal);
    }
}