using System.Collections;
using UnityEngine;

using Utils.Signals;
using Utils.ServiceLocator;

using NaughtyAttributes;
using Nukebox.Games.Core;
using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.GameSaveSystem.Data;

public class SaadhuSpawnManager : MonoBehaviour
{
    [Header("Saadhu Object:")]
    [SerializeField] private GameObject saadhuPrefab;
    [SerializeField, ReadOnly] private GameObject saadhuInstance;

    [Header("Saadhu Configs:")]
    [SerializeField] private SaadhuSpawnConfig saadhuSpawnConfig;

    [Header("Entry and Exit Points:")]
    [SerializeField] private Transform entryPoint;
    [SerializeField] private Transform exitPoint;

    private ISignalManager signalManager;
    private Coroutine _spawnCoroutine;
    private Saadhu saadhu;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnDivinityLevelIncreased>(OnDivinityLevelIncreased);
        signalManager.AddListener<OnSaadhuTrailCompletedSignal>(SpawnSaadhuOnTrailCompletionSignal);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<OnDivinityLevelIncreased>(OnDivinityLevelIncreased);
        signalManager.RemoveListener<OnSaadhuTrailCompletedSignal>(SpawnSaadhuOnTrailCompletionSignal);
    }

    private void Start()
    {
        var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
        if (divinityLevel >= 1)
        {
            TryStartSpawnCoroutine();
        }
    }

    private void OnDivinityLevelIncreased(OnDivinityLevelIncreased signal)
    {
        if (signal != null && signal.divinityLevel == 1)
        {
            TryStartSpawnCoroutine();
            signalManager.RemoveListener<OnDivinityLevelIncreased>(OnDivinityLevelIncreased);
        }
    }

    private void SpawnSaadhuOnTrailCompletionSignal(OnSaadhuTrailCompletedSignal signal)
    {
        TryStartSpawnCoroutine();
    }

    private void TryStartSpawnCoroutine()
    {
        if (_spawnCoroutine == null)
        {
            _spawnCoroutine = StartCoroutine(SpawnSaadhuRoutine());
        }
    }

    private IEnumerator SpawnSaadhuRoutine()
    {
        float waitTime = saadhuInstance == null
            ? saadhuSpawnConfig.InitialSpawnTimeInSeconds
            : saadhuSpawnConfig.VisitIntervalAfterSpawnInSeconds;

        yield return YieldInstructionPool.WaitForSecondsPooled(waitTime);

        if (saadhuInstance == null)
        {
            saadhuInstance = Instantiate(saadhuPrefab, entryPoint.position, Quaternion.identity, transform);
            saadhu = saadhuInstance.GetComponent<Saadhu>();
            saadhu.SetTransformPoint(entryPoint, exitPoint);
        }
        else
        {
            saadhuInstance.transform.position = entryPoint.position;
            saadhuInstance.SetActive(true);
        }

        _spawnCoroutine = null; // Allow future spawns if needed
    }
}

public class OnFTUECompletedSignal { }
public class OnSaadhuTrailCompletedSignal { }