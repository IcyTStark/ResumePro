using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[CreateAssetMenu(fileName = "New Scriptable Object", menuName = "ScriptableObjects/Parameters/DevoteeSpawnTime")]
public class DevoteeSpawnTime : FirebaseAsset
{
    [Header("Devotee Spawn Time: ")]
    [Range(1, 100)] [SerializeField] private float minSpawnTime = 1;
    [Range(1, 100)] [SerializeField] private float maxSpawnTime = 10;

    [SerializeField] private float baseSpawnRate = 6.2f;    // Spawn rate at Divinity 0
    [SerializeField] private float spawnRateReduction = 0.8f; // Reduction per Divinity level
    [SerializeField] private float minSpawnRate = 0.6f;     // Minimum cap

    [SerializeField] private float ftueSpawnRate = 3f;

    public float BaseSpawnRate => baseSpawnRate;
    public float SpawnRateReduction => spawnRateReduction;
    public float MinSpawnRate => minSpawnRate;

    public float FtueSpawnRate => ftueSpawnRate;

    public float MinSpawnTime => minSpawnTime;
    public float MaxSpawnTime => maxSpawnTime;

    public void SetMinSpawnTime(float inMinSpawnTime)
    {
        minSpawnTime = inMinSpawnTime;
    }

    public void SetMaxSpawnTime(float inMaxSpawnTime)
    {
        maxSpawnTime = inMaxSpawnTime;
    }
}