using UnityEngine;
using Utils.ServiceLocator;

public class RathyatraSpawner : MonoBehaviour
{
    [Header("Prefabs To Instantiate: ")]
    [SerializeField] private GameObject collectibleSpawnPointManagerObject;
    [SerializeField] private GameObject rathyatraCanvasPopUpObject;
    [SerializeField] private GameObject rathyatraCanvasHUDObject;
    [SerializeField] private GameObject rathyatra;
    [SerializeField] private GameObject aartiScreen;

    private RathyatraConfig rathyatraConfig;
    private bool hasSpawnedSystem = false;

    private void Awake()
    {
        rathyatraConfig ??= Resources.Load<RathyatraConfig>("RathyatraConfig");
        ServiceLocator.RegisterService(this);
    }

    public void SpawnRathyatraSystem()
    {
        if (!rathyatraConfig.IsEventActive || hasSpawnedSystem)
            return;

        InstantiateNecessaryPrefabs();
        hasSpawnedSystem = true;
    }

    private void InstantiateNecessaryPrefabs()
    {
        if (collectibleSpawnPointManagerObject != null)
            Instantiate(collectibleSpawnPointManagerObject);

        if (rathyatraCanvasPopUpObject != null)
            Instantiate(rathyatraCanvasPopUpObject);

        if (rathyatraCanvasHUDObject != null)
            Instantiate(rathyatraCanvasHUDObject);

        if (rathyatra != null)
            Instantiate(rathyatra);

        if (aartiScreen != null)
            Instantiate(aartiScreen);
    }
}