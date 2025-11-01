using System;
using Nukebox.Games.Core;
using UnityEngine;
using Utils.ObjectPoolSystem;

public class DevoteePool<T> : ObjectPoolBase<T> where T : MonoBehaviour
{
    private DevoteeConfigs devoteeConfigs;
    private Transform parentTransform;

    private bool resetSpawn = false;

    #region Constructors
    public DevoteePool(T prefab) : base(prefab) { }

    public DevoteePool(T prefab, DevoteeConfigs devoteeConfigs, Transform parentTransform) : base(prefab)
    {
        this.devoteeConfigs = devoteeConfigs;
        this.parentTransform = parentTransform;
        InitializeProbabilitySystem();

        FTUEManager.SignalBus += ResetDevoteeSpawn;
    }

    private void ResetDevoteeSpawn(string id)
    {
        if (id == "ResetDevoteeSpawn")
        {
            FTUEManager.SignalBus -= ResetDevoteeSpawn;
            resetSpawn = true;
        }
    }

    public void InitializeProbabilitySystem()
    {
        ProbabilitySystem.Initialize("DevoteeType", devoteeConfigs.DevoteeTypeProbability);
    }
    #endregion

    public override T CreateObject()
    {
        var ftueManager = UnityEngine.Object.FindFirstObjectByType<FTUEManager>();
        
        var isShoeLockerSequencePlaying = !resetSpawn && !ftueManager.IsSequenceCompleted("sequence3");
        var instantiationPoint = isShoeLockerSequencePlaying ? devoteeConfigs.FtueSpawnPoint.position : devoteeConfigs.SpawnPoint.position;

        T instance = UnityEngine.Object.Instantiate(prefab, instantiationPoint, Quaternion.identity, parentTransform);

        return instance;
    }

    public override void GetObjectFromPool(T pooledObject)
    {
        base.GetObjectFromPool(pooledObject);

        var instance = pooledObject;

        var ftueManager = UnityEngine.Object.FindFirstObjectByType<FTUEManager>();
        var isShoeLockerSequencePlaying = !resetSpawn && !ftueManager.IsSequenceCompleted("sequence3");

        if (instance is Devotee devotee)
        {
            instance.transform.position = isShoeLockerSequencePlaying ? devoteeConfigs.FtueSpawnPoint.position : devoteeConfigs.SpawnPoint.position;

            devotee.ObjectPool = (UnityEngine.Pool.IObjectPool<Devotee>)ObjectPool;

            DevoteeType devoteeType = GetRandomDevoteeType();

            DevoteeData data = new DevoteeData
            {
                devoteeType = devoteeType,
                devoteeID = instance.GetInstanceID(),
                movementSpeed = isShoeLockerSequencePlaying ? devoteeConfigs.DevoteeWalkSpeedConfig.FTUEWalkSpeed : GetMovementSpeedBasedOnType(devoteeType),
                devoteeAppearance = GetDevoteeAppearanceBasedOnType(devoteeType),
                devoteeMovementState = DevoteeMovementState.SPAWN,
                devoteeActivityState = DevoteeActivityState.VISITING_SHOELOCKER,
                devoteeSpawnPoint = isShoeLockerSequencePlaying ? devoteeConfigs.FtueSpawnPoint : devoteeConfigs.SpawnPoint,
                devoteeExitPoint = devoteeConfigs.ExitPoint
            };

            devotee.Initialize(data);
        }
    }

    private DevoteeType GetRandomDevoteeType()
    {
        DevoteeType randomDevoteeType = ProbabilitySystem.GetRandomItem<DevoteeType>("DevoteeType");
        return randomDevoteeType;
    }

    private float GetMovementSpeedBasedOnType(DevoteeType devoteeType)
    {
        float randomSpeedByType = UnityEngine.Random.Range(devoteeConfigs.DevoteeWalkSpeedConfig.GetMinimumWalkSpeed(devoteeType), devoteeConfigs.DevoteeWalkSpeedConfig.GetMaximumWalkSpeed(devoteeType));
        return randomSpeedByType;
    }

    private GameObject GetDevoteeAppearanceBasedOnType(DevoteeType devoteeType)
    {
        GameObject randomAppearanceByType = devoteeConfigs.DevoteeAppearanceConfig.GetRandomSprite(devoteeType);
        return randomAppearanceByType;
    }
}