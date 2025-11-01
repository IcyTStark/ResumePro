using DG.Tweening;
using UnityEngine;
using Utils.ServiceLocator;

public class CollectiblePoolManager : MonoBehaviour
{
    [Header("Pool Configuration: ")]
    [SerializeField] private RathyatraCollectible rathyatraCollectible;
    [SerializeField] private int preloadQuantity = 10;
    [SerializeField] private Transform parentTransform;

    private CollectibleSpawnPointManager collectibleSpawnPointManager;

    [SerializeField] private CollectibleCurveDoTweenConfig collectibleCurveDoTweenConfig;

    private void Awake()
    {
        ServiceLocator.RegisterService(this);
        Initialize();
    }

    private void Initialize()
    {
        LoadCollectiblePool();
    }

    private void LoadCollectiblePool()
    {
        if (rathyatraCollectible != null)
        {
            SimplePool.Preload(rathyatraCollectible.gameObject, preloadQuantity);
        }
        else
        {
            Debug.LogWarning("RathyatraCollectible prefab is not assigned in CollectiblePoolManager");
        }
    }

    public GameObject SpawnCollectible(Vector3 spawnPosition)
    {
        if (rathyatraCollectible == null)
        {
            Debug.LogWarning("Cannot spawn collectible: prefab not assigned");
            return null;
        }

        var collectibleInstance = SimplePool.Spawn(rathyatraCollectible.gameObject, spawnPosition, Quaternion.identity);
        if (collectibleInstance == null)
        {
            Debug.LogWarning("Failed to spawn collectible from pool");
            return null;
        }

        collectibleInstance.transform.SetParent(this.transform); //Setting them under a parent

        var collectible = collectibleInstance.GetComponent<RathyatraCollectible>();
        if (collectible == null)
        {
            Debug.LogWarning("Spawned object doesn't have RathyatraCollectible component");
            SimplePool.Despawn(collectibleInstance);
            return collectibleInstance;
        }

        MoveToDestination(collectible);
        return collectibleInstance;
    }

    private void MoveToDestination(RathyatraCollectible collectible)
    {
        collectibleSpawnPointManager ??= ServiceLocator.GetService<CollectibleSpawnPointManager>();

        if (collectibleSpawnPointManager == null)
        {
            Debug.LogWarning("CollectibleSpawnPointManager not found");
            return;
        }

        var destination = collectibleSpawnPointManager.ReturnEmptyPoint();
        if (destination.AssignedCollectible != null)
        {
            destination.AssignedCollectible.IsInteractable = false;
            SimplePool.Despawn(destination.AssignedCollectible.gameObject);

            destination.AssignedCollectible = null;
            destination.IsPointFree = true;
        }

        destination.IsPointFree = false;
        destination.AssignedCollectible = collectible;

        collectible.AssignedSpawnPoint = destination;

        // Create arc path
        Vector3 startPos = collectible.transform.position;
        Vector3 endPos = destination.transform.position;

        // Calculate arc parameters
        Vector3 midPoint = (startPos + endPos) * 0.5f;
        float distance = Vector3.Distance(startPos, endPos);
        float arcHeight = distance * collectibleCurveDoTweenConfig.ArcMultiplier; // Adjust this multiplier to control arc height

        // Create the arc peak point
        Vector3 arcPeak = midPoint + Vector3.up * arcHeight;

        // Create path array
        Vector3[] path = { startPos, arcPeak, endPos };

        // Move along the curved path
        collectible.transform.DOPath(path, collectibleCurveDoTweenConfig.Duration, PathType.CatmullRom)
            .SetEase(collectibleCurveDoTweenConfig.EaseType) // Optional: adds a nice easing effect
            .OnComplete(() =>
            {
                collectible.IsInteractable = true;
            });
    }

    public void DespawnCollectible(RathyatraCollectible collectible)
    {
        if (collectible != null)
        {
            SimplePool.Despawn(collectible.gameObject);
        }
    }
}