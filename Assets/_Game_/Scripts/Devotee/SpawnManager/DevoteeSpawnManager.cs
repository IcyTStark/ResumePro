using System.Collections;
using System.Collections.Generic;
using Nukebox.Games.Core;
using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.offlinespawn;
using Nukebox.Games.StaticCoroutineScheduler;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

public class DevoteeSpawnManager : MonoBehaviour {
	[Header("Object to Spawn: ")]
	[SerializeField] private Devotee devoteePrefab;

	[HideInInspector]
	[Header("Pool Options: ")]
	private DevoteePool<Devotee> devoteePool;

	[Header("Devotee Configs: ")]
	[SerializeField] private DevoteeConfigs devoteeConfigs;

	[Header("Devotee Spawn Configs: ")]
	[SerializeField] private DevoteeSpawnTime devoteeSpawnTime;
	[SerializeField] private Transform devoteeSpawnParent;
	public Transform DevoteeSpawnParent => devoteeSpawnParent;

	[Header("Offline Population: ")]
	[SerializeField] private OfflinePopulationManager offlinePopulationManager;

	public DevoteeSpawnTime DevoteeSpawnTime => devoteeSpawnTime;
	private ISignalManager signalManager;

	private IDevoteeSpawner devoteeSpawner;

	private Coroutine devoteeSpawnRoutine;

	private bool resetSpawn = false;
	private bool hasPopulatedOfflineDevotees = false;

	private void Awake() {
		signalManager = ServiceLocator.GetService<ISignalManager>();

		ServiceLocator.RegisterService(this);

		devoteePool = new DevoteePool<Devotee>(devoteePrefab, devoteeConfigs, devoteeSpawnParent);

		devoteeSpawner = ServiceLocator.GetService<IDevoteeSpawner>();

		// Setup offline population manager reference
		if (offlinePopulationManager == null) {
			offlinePopulationManager = FindFirstObjectByType<OfflinePopulationManager>();
			if (offlinePopulationManager != null)
				Debug.Log("[OfflinePopulationManager] Found OfflinePopulationManager via FindFirstObjectByType in DevoteeSpawnManager");
			else
				Debug.LogWarning("[OfflinePopulationManager] OfflinePopulationManager not found in scene during Awake in DevoteeSpawnManager");
		}

		ReduceSpawnTime();
	}

	private void OnEnable() {
		signalManager.AddListener<OnFacilitiesRegisteredSignal>(Spawn);
		signalManager.AddListener<OnDivinityLevelIncreased>(ReduceSpawnTime);

		FTUEManager.SignalBus += ResetDevoteeSpawn;
	}

	private void ResetDevoteeSpawn(string id) {
		if (id == "ResetDevoteeSpawn") {
			FTUEManager.SignalBus -= ResetDevoteeSpawn;
			resetSpawn = true;
		}
	}

	private void OnDisable() {
		signalManager.RemoveListener<OnFacilitiesRegisteredSignal>(Spawn);
		signalManager.RemoveListener<OnDivinityLevelIncreased>(ReduceSpawnTime);

		//// Save current time when game closes
		//if (offlinePopulationManager != null)
		//{
		//    Debug.Log("[OfflinePopulationManager] Saving current time from DevoteeSpawnManager.OnDisable");
		//    offlinePopulationManager.SaveCurrentTime();
		//}
	}

	private void ReduceSpawnTime(OnDivinityLevelIncreased signal = null) {
		var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
		var newSpawnRate = Mathf.Max(devoteeSpawnTime.MinSpawnRate, devoteeSpawnTime.BaseSpawnRate - devoteeSpawnTime.SpawnRateReduction * divinityLevel);

		devoteeSpawnTime.SetMinSpawnTime(newSpawnRate);
		devoteeSpawnTime.SetMaxSpawnTime(newSpawnRate);
	}

	private void Spawn(OnFacilitiesRegisteredSignal signal) {
		var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
		if (ftueManager.IsSequenceCompleted("sequence1")) {
			// Handle offline population before starting normal spawning
			HandleOfflinePopulation();
			StartSpawnCoroutine();
		} else {
			FTUEManager.SignalBus += SpawnDevoteesAfterFtue;
		}
	}

	private void HandleOfflinePopulation() {
		if (!hasPopulatedOfflineDevotees && offlinePopulationManager != null) {
			hasPopulatedOfflineDevotees = true;
			Debug.Log("[OfflinePopulationManager] Scheduling PopulateOfflineDevotees from DevoteeSpawnManager.HandleOfflinePopulation");
			StaticCoroutineScheduler.Schedule(() => offlinePopulationManager.PopulateOfflineDevotees(), 1f);
		} else if (offlinePopulationManager == null) {
			Debug.LogWarning("[OfflinePopulationManager] Cannot populate offline devotees because OfflinePopulationManager is null in DevoteeSpawnManager.HandleOfflinePopulation");
		}
	}

	private void StartSpawnCoroutine() {
		if (devoteeSpawnRoutine == null)
			devoteeSpawnRoutine = StartCoroutine(SpawnDevotees());
	}

	private void SpawnDevoteesAfterFtue(string id) {
		if (id == "SpawnDevotees") {
			FTUEManager.SignalBus -= SpawnDevoteesAfterFtue;
			StartSpawnCoroutine();
		}
	}

	private IEnumerator SpawnDevotees() {
		var ftueManager = FindFirstObjectByType<FTUEManager>();
		bool isShoeLockerSequencePlaying;

		float waitTimeForNextSpawn;
		float waitTimeWithMultiplier;
		float waitTime;
		float waitTimeForSequenceSixFTUE = devoteeSpawnTime.FtueSpawnRate;

		while (true) {
			GetDevotee();

			isShoeLockerSequencePlaying = !resetSpawn && !ftueManager.IsSequenceCompleted("sequence3");

			waitTimeForNextSpawn = Random.Range(devoteeSpawnTime.MinSpawnTime, devoteeSpawnTime.MaxSpawnTime);
			waitTimeWithMultiplier = waitTimeForNextSpawn * devoteeSpawner.GetSpawnRateMultiplier();
			waitTime = isShoeLockerSequencePlaying ? waitTimeForSequenceSixFTUE : waitTimeWithMultiplier;

			yield return YieldInstructionPool.WaitForSecondsPooled(waitTime);
		}
	}

	private void GetDevotee() {
		devoteePool.Get();
	}

	// Public method to access the pool for offline population
	public DevoteePool<Devotee> GetDevoteePool() {
		// Debug.Log("[OfflinePopulationManager] DevoteeSpawnManager.GetDevoteePool called for OfflinePopulationManager");
		return devoteePool;
	}

	private void OnApplicationPause(bool pauseStatus) {
		if (pauseStatus) {
			// App is going to background
			if (offlinePopulationManager != null) {
				Debug.Log("[OfflinePopulationManager] Saving current time from DevoteeSpawnManager.OnApplicationPause -> Pause");
				offlinePopulationManager.SaveCurrentTime();
			}
		} else {
			// App is coming back to foreground
			if (offlinePopulationManager != null) {
				Debug.Log("[OfflinePopulationManager] Resetting offline state from DevoteeSpawnManager.OnApplicationPause -> Resume");
				offlinePopulationManager.ResetCurrentTime();
			}
		}
	}

}

public class OnFacilitiesRegisteredSignal {
}
