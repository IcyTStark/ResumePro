using System.Collections;
using System.Collections.Generic;
using System.Linq;

using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.ScriptableClasses.Config;

using UnityEngine;

using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.offlinespawn {
	public class OfflinePopulationManager : MonoBehaviour {
		#region Variables
		[Header("Configuration")]
		[SerializeField] private OfflinePopulationConfig offlineConfig;

		[Header("References")]
		[SerializeField] private DevoteeSpawnManager devoteeSpawnManager;

		private FacilityManager facilityManager;
		private ISignalManager signalManager;

		private readonly FacilityTypes[] visitOrder = {
			FacilityTypes.SHOELOCKER,
			FacilityTypes.FLOWERSHOP,
			FacilityTypes.WASHAREA,
			FacilityTypes.TEMPLE,
			FacilityTypes.SHIVASTATUE,
			FacilityTypes.PRASADCOUNTER,
			FacilityTypes.BHOJANALAYA,
			FacilityTypes.SHOELOCKER
		};
		#endregion

		#region Methods
		private void Awake() {
			Debug.Log("[OfflinePopulationManager] Awake - Initializing services");
			signalManager = ServiceLocator.GetService<ISignalManager>();
			facilityManager = ServiceLocator.GetService<FacilityManager>();
		}

		public void PopulateOfflineDevotees() {
			//Debug.Log("[OfflinePopulationManager] PopulateOfflineDevotees called");

			if (!offlineConfig.EnableOfflinePopulation) {
				Debug.Log("[OfflinePopulationManager] Offline population disabled in config");
				return;
			}

			float offlineTime = GetOfflineTime();
			// Debug.Log($"[OfflinePopulationManager] Calculated offline time: {offlineTime} seconds");

			if (offlineTime < offlineConfig.MinimumOfflineTimeForPopulation) {
				Debug.Log($"[OfflinePopulationManager] Offline time ({offlineTime}) less than minimum required ({offlineConfig.MinimumOfflineTimeForPopulation})");
				return;
			}

			int devoteesToPopulate = CalculateDevoteesToPopulate(offlineTime);
			Debug.Log($"[OfflinePopulationManager] Devotees to populate: {devoteesToPopulate}");

			if (devoteesToPopulate > 0) {
				_ = StartCoroutine(PopulateDevoteesCoroutine(devoteesToPopulate));
			}
		}

		private float GetOfflineTime() {
			// Debug.Log("[OfflinePopulationManager] Calculating offline time...");
			if (SaveSystemHelper.GameData.Data != null) {
				string lastPlayTimeString = PlayerPrefs.GetString("LastPlayTime", "");
				if (!string.IsNullOrEmpty(lastPlayTimeString) && long.TryParse(lastPlayTimeString, out long lastPlayTimeBinary)) {
					System.DateTime lastPlayTime = System.DateTime.FromBinary(lastPlayTimeBinary);
					float offlineSeconds = (float)(System.DateTime.Now - lastPlayTime).TotalSeconds;
					Debug.Log($"[OfflinePopulationManager] Last play time: {lastPlayTime}, Offline seconds: {offlineSeconds}");
					return Mathf.Min(offlineSeconds, offlineConfig.MaxOfflineTimeToConsider);
				}
			}
			return 0f;
		}

		private int CalculateDevoteesToPopulate(float offlineTime) {
			// Debug.Log("[OfflinePopulationManager] Calculating devotees to populate...");
			float spawnRate = devoteeSpawnManager.DevoteeSpawnTime.MinSpawnTime;
			float theoreticalDevotees = (offlineTime / spawnRate) * offlineConfig.PopulationMultiplier;
			// Debug.Log($"[OfflinePopulationManager] Theoretical devotees: {theoreticalDevotees}");
			return Mathf.Min(Mathf.RoundToInt(theoreticalDevotees), offlineConfig.MaxDevoteesToPopulate);
		}

		private IEnumerator PopulateDevoteesCoroutine(int devoteesToPopulate) {
			// Debug.Log($"[OfflinePopulationManager] Starting coroutine to populate {devoteesToPopulate} devotees");
			for (int i = 0; i < devoteesToPopulate; i++) {
				CreateOfflineDevotee();
				yield return new WaitForEndOfFrame();
			}
			// Debug.Log($"[OfflinePopulationManager] Finished populating {devoteesToPopulate} offline devotees");
		}

		private void CreateOfflineDevotee() {
			// Debug.Log("[OfflinePopulationManager] Creating offline devotee...");
			var devotee = GetDevoteeFromPool();
			if (devotee == null) {
				Debug.LogWarning("[OfflinePopulationManager] Failed to get devotee from pool");
				return;
			}

			var stateManager = devotee.GetComponent<DevoteeStateManager>();
			if (stateManager == null) {
				Debug.LogWarning("[OfflinePopulationManager] Devotee has no DevoteeStateManager");
				return;
			}

			_ = StartCoroutine(InitializeOfflineDevotee(devotee, stateManager));
		}

		private IEnumerator InitializeOfflineDevotee(Devotee devotee, DevoteeStateManager stateManager) {
			// Debug.Log("[OfflinePopulationManager] Initializing offline devotee...");
			yield return null;

			if (stateManager.FacilityVisitQueue == null || stateManager.FacilityVisitQueue.Count == 0) {
				// Debug.LogWarning("[OfflinePopulationManager] FacilityVisitQueue empty, waiting for initialization...");
				float waitTime = 0f;
				while ((stateManager.FacilityVisitQueue == null || stateManager.FacilityVisitQueue.Count == 0) && waitTime < 1f) {
					yield return YieldInstructionPool.WaitForSecondsPooled(0.01f);
					waitTime += 0.1f;
				}

				if (stateManager.FacilityVisitQueue == null || stateManager.FacilityVisitQueue.Count == 0) {
					Debug.LogError("[OfflinePopulationManager] DevoteeStateManager failed to initialize");
					devotee.ReleaseDevotee();
					yield break;
				}
			}

			var journeyStage = GetRandomJourneyStage();
			// Debug.Log($"[OfflinePopulationManager] Selected journey stage with {journeyStage.facilitiesCompleted} facilities completed");

			ManipulateFacilityQueue(stateManager, journeyStage.facilitiesCompleted);
			PositionDevotee(devotee, stateManager, journeyStage.facilitiesCompleted);
			yield return null;
			SetDevoteeState(stateManager, journeyStage.facilitiesCompleted);
		}

		private Devotee GetDevoteeFromPool() {
			// Debug.Log("[OfflinePopulationManager] Getting devotee from pool...");
			try {
				var pool = devoteeSpawnManager.GetDevoteePool();
				if (pool != null) {
					return pool.Get();
				}
			} catch (System.Exception e) {
				Debug.LogError($"[OfflinePopulationManager] Failed to get devotee from pool: {e.Message}");
			}
			return null;
		}

		private JourneyStageWeight GetRandomJourneyStage() {
			// Debug.Log("[OfflinePopulationManager] Selecting random journey stage...");
			var validStages = offlineConfig.JourneyStageWeights.Where(w => w.weight > 0).ToArray();
			if (validStages.Length == 0) {
				Debug.LogError("[OfflinePopulationManager] No valid journey stages found!");
				return offlineConfig.JourneyStageWeights[0];
			}

			float totalWeight = validStages.Sum(w => w.weight);
			float randomValue = Random.Range(0f, totalWeight);
			float currentWeight = 0f;

			foreach (var stage in offlineConfig.JourneyStageWeights) {
				currentWeight += stage.weight;
				if (randomValue <= currentWeight) {
					return stage;
				}
			}
			return offlineConfig.JourneyStageWeights[0];
		}

		private void ManipulateFacilityQueue(DevoteeStateManager stateManager, int facilitiesCompleted) {
			// Debug.Log($"[OfflinePopulationManager] Manipulating facility queue, skipping {facilitiesCompleted} facilities");
			if (stateManager.FacilityVisitQueue == null) {
				Debug.LogWarning("[OfflinePopulationManager] FacilityVisitQueue is null");
				return;
			}

			var queue = stateManager.FacilityVisitQueue;
			for (int i = 0; i < facilitiesCompleted && queue.Count > 0; i++) {
				_ = queue.TryDequeue(out _);
			}
		}

		private void PositionDevotee(Devotee devotee, DevoteeStateManager stateManager, int facilitiesCompleted) {
			// Debug.Log($"[OfflinePopulationManager] Positioning devotee with {facilitiesCompleted} facilities completed");
			Vector3 targetPosition;
			FacilityTypes? currentFacilityType = null;

			if (stateManager.FacilityVisitQueue != null && stateManager.FacilityVisitQueue.Count > 0) {
				if (stateManager.FacilityVisitQueue.TryPeek(out var nextFacility)) {
					currentFacilityType = nextFacility.FacilityType;
					targetPosition = GetFacilityPosition(currentFacilityType.Value);

					if (targetPosition == Vector3.zero) {
						targetPosition = nextFacility.FacilityEntryPoint.position + Random.insideUnitSphere * 2f;
					}
				} else {
					targetPosition = GetPositionBasedOnProgress(devotee, facilitiesCompleted);
				}
			} else if (facilitiesCompleted >= visitOrder.Length) {
				targetPosition = devotee.ExitPoint.position + Random.insideUnitSphere * 2f;
			} else {
				targetPosition = GetPositionBasedOnProgress(devotee, facilitiesCompleted);
			}

			targetPosition.y = 0f;
			if (UnityEngine.AI.NavMesh.SamplePosition(targetPosition, out UnityEngine.AI.NavMeshHit hit, 10f, UnityEngine.AI.NavMesh.AllAreas)) {
				targetPosition = hit.position;
			} else if (UnityEngine.AI.NavMesh.SamplePosition(targetPosition, out hit, 20f, UnityEngine.AI.NavMesh.AllAreas)) {
				targetPosition = hit.position;
			} else {
				targetPosition = devotee.SpawnPoint.position + Random.insideUnitSphere * 5f;
				targetPosition.y = 0f;
				Debug.LogWarning($"[OfflinePopulationManager] Could not find valid NavMesh position, using spawn point offset: {targetPosition}");
			}

			devotee.transform.position = targetPosition;

			if (currentFacilityType.HasValue && stateManager.FacilityVisitQueue.TryPeek(out var facility)) {
				var currentFacilityField = typeof(DevoteeStateManager).GetField("currentFacilityToVisit",
					System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
				currentFacilityField?.SetValue(stateManager, facility);
			}

			var navMeshAgent = stateManager.DevoteeMovementController.NavMeshAgent;
			if (!navMeshAgent.enabled) {
				navMeshAgent.enabled = true;
			}

			_ = StartCoroutine(WarpNavMeshAgent(navMeshAgent, targetPosition));
		}

		private Vector3 GetPositionBasedOnProgress(Devotee devotee, int facilitiesCompleted) {
			if (facilitiesCompleted >= visitOrder.Length) {
				return devotee.ExitPoint.position + Random.insideUnitSphere * 2f;
			} else if (facilitiesCompleted == 0) {
				return devotee.SpawnPoint.position + Random.insideUnitSphere * 3f;
			} else {
				var facilityType = visitOrder[facilitiesCompleted];
				var position = GetFacilityPosition(facilityType);
				if (position == Vector3.zero) {
					return Vector3.Lerp(devotee.SpawnPoint.position, devotee.ExitPoint.position,
						(float)facilitiesCompleted / visitOrder.Length) + Random.insideUnitSphere * 2f;
				}
				return position;
			}
		}

		private Vector3 GetFacilityPosition(FacilityTypes facilityType) {
			if (facilityManager?.AvailableFacilities == null) {
				Debug.LogWarning("[OfflinePopulationManager] FacilityManager or AvailableFacilities is null");
				return Vector3.zero;
			}

			var facilitiesOfType = facilityManager.AvailableFacilities
				.Where(facility => facility.FacilityType == facilityType)
				.ToList();

			if (facilitiesOfType.Count == 0) {
				Debug.LogWarning($"[OfflinePopulationManager] No facilities found of type: {facilityType}");
				return Vector3.zero;
			}

			var randomFacility = facilitiesOfType[Random.Range(0, facilitiesOfType.Count)];
			Vector3 facilityPosition = randomFacility.FacilityEntryPoint.position + Random.insideUnitSphere;
			facilityPosition.y = 0f;
			return facilityPosition;
		}

		private IEnumerator WarpNavMeshAgent(UnityEngine.AI.NavMeshAgent navMeshAgent, Vector3 targetPosition) {
			yield return null;
			if (navMeshAgent != null && navMeshAgent.enabled && navMeshAgent.isOnNavMesh) {
				_ = navMeshAgent.Warp(targetPosition);
			} else if (navMeshAgent != null && navMeshAgent.enabled) {
				try {
					_ = navMeshAgent.Warp(targetPosition);
				} catch (System.Exception e) {
					Debug.LogWarning($"[OfflinePopulationManager] Failed to warp NavMeshAgent: {e.Message}");
				}
			}
		}

		private void SetDevoteeState(DevoteeStateManager stateManager, int facilitiesCompleted) {
			float random = Random.Range(1f, 100f);
			float walkingThreshold = offlineConfig.StateDistribution.walkingPercentage;
			float processingThreshold = walkingThreshold + offlineConfig.StateDistribution.processingPercentage;
			// Debug.Log($"[OfflinePopulationManager] Setting devotee state, random={random}");

			if (random <= walkingThreshold) {
				var navMeshAgent = stateManager.DevoteeMovementController.NavMeshAgent;
				if (!navMeshAgent.enabled) {
					navMeshAgent.enabled = true;
				}
				stateManager.MovementStateMachine.TransitionTo(
					stateManager.MovementStateMachine.stateMapping[nameof(WalkState)]);
			} else if (random <= processingThreshold) {
				SimulateProcessingState(stateManager, facilitiesCompleted);
			} else {
				SimulateWaitingState(stateManager);
			}
		}

		private void SimulateProcessingState(DevoteeStateManager stateManager, int facilitiesCompleted) {
			var navMeshAgent = stateManager.DevoteeMovementController.NavMeshAgent;
			if (navMeshAgent.enabled) {
				navMeshAgent.enabled = false;
			}
			stateManager.MovementStateMachine.TransitionTo(
				stateManager.MovementStateMachine.stateMapping[nameof(ProcessingState)]);
			float processingTime = Random.Range(2f, 8f);
			Debug.Log($"[OfflinePopulationManager] Devotee in processing state for {processingTime} seconds");
			_ = StartCoroutine(ReleaseFromProcessing(stateManager, processingTime));
		}

		private void SimulateWaitingState(DevoteeStateManager stateManager) {
			var navMeshAgent = stateManager.DevoteeMovementController.NavMeshAgent;
			if (navMeshAgent.enabled) {
				navMeshAgent.enabled = false;
			}
			stateManager.MovementStateMachine.TransitionTo(
				stateManager.MovementStateMachine.stateMapping[nameof(WaitingState)]);
			float waitTime = Random.Range(1f, 5f);
			// Debug.Log($"[OfflinePopulationManager] Devotee in waiting state for {waitTime} seconds");
			_ = StartCoroutine(ReleaseFromWaiting(stateManager, waitTime));
		}

		private IEnumerator ReleaseFromProcessing(DevoteeStateManager stateManager, float delay) {
			yield return YieldInstructionPool.WaitForSecondsPooled(delay);
			// Debug.Log("[OfflinePopulationManager] Releasing devotee from processing");
			var signal = new OnDevoteeProcessingSignal {
				devotee = stateManager,
				isFromTemple = false,
				exitPointTransform = null
			};
			signalManager.SendSignal(signal);
		}

		private IEnumerator ReleaseFromWaiting(DevoteeStateManager stateManager, float delay) {
			yield return YieldInstructionPool.WaitForSecondsPooled(delay);
			// Debug.Log("[OfflinePopulationManager] Releasing devotee from waiting");
			var signal = new OnDevoteeWaitingSignal {
				devotee = stateManager
			};
			signalManager.SendSignal(signal);
		}

		public void SaveCurrentTime() {
			PlayerPrefs.SetString("LastPlayTime", System.DateTime.Now.ToBinary().ToString());
			PlayerPrefs.Save();
			// Debug.Log("[OfflinePopulationManager] Saved current time");
		}

		public void ResetCurrentTime() {
			if (PlayerPrefs.HasKey("LastPlayTime")) {
				PlayerPrefs.DeleteKey("LastPlayTime");
				PlayerPrefs.Save();
				// Debug.Log("[OfflinePopulationManager] Reset saved time");
			} else {
				// Debug.Log("[OfflinePopulationManager] No saved time to reset");
			}
		}

		#endregion
	}
}
