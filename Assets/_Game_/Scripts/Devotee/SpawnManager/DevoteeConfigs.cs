using UnityEngine;

[System.Serializable]
public class DevoteeConfigs
{
    [SerializeField] private DevoteeWalkSpeedConfig devoteeWalkSpeedConfig;
    [SerializeField] private DevoteeAppearanceConfig devoteeAppearanceConfig;
    [SerializeField] private DevoteeTypeProbability devoteeTypeProbability;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private Transform ftueSpawnPoint;
    [SerializeField] private Transform exitPoint;


    public DevoteeWalkSpeedConfig DevoteeWalkSpeedConfig => devoteeWalkSpeedConfig;
    public DevoteeAppearanceConfig DevoteeAppearanceConfig => devoteeAppearanceConfig;
    public DevoteeTypeProbability DevoteeTypeProbability => devoteeTypeProbability;
    public Transform SpawnPoint => spawnPoint;
    public Transform FtueSpawnPoint => ftueSpawnPoint;
    public Transform ExitPoint => exitPoint;
}
