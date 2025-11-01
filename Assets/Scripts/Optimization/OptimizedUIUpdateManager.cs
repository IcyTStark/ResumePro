using System.Collections;
using System.Collections.Generic;

using NaughtyAttributes;

using UnityEngine;

namespace Nukebox.Games.Optimization {
	public class OptimizedUIUpdateManager : MonoBehaviour {
		#region Variables
		private static OptimizedUIUpdateManager s_instance;
		public static OptimizedUIUpdateManager Instance {
			get {
				if (s_instance == null) {
					var go = new GameObject("OptimizedUIUpdateManager");
					s_instance = go.AddComponent<OptimizedUIUpdateManager>();
					DontDestroyOnLoad(go);
				}
				return s_instance;
			}
		}

		[Header("Performance Settings")]
		[SerializeField] private float uiUpdateInterval = 0.1f; // Update UI every 100ms
		[SerializeField] private int maxUIUpdatesPerFrame = 20; // Batch UI updates
		[ShowNonSerializedField] private bool isRunning; // avoid duplicate execution

		private readonly Queue<System.Action> m_pendingUIUpdates = new();
		private Coroutine m_updateCoroutine;
		#endregion

		#region Methods
		private void Awake() {
			if (s_instance != null && s_instance != this) {
				Destroy(gameObject);
				return;
			}

			s_instance = this;
			StartUIUpdateCoroutine();
		}

		public static void RequestUIUpdate(System.Action updateAction) {
			if (updateAction != null) {
				Instance.m_pendingUIUpdates.Enqueue(updateAction);
			}
		}

		private void StartUIUpdateCoroutine() {
			// if (m_updateCoroutine != null)
			//     StopCoroutine(m_updateCoroutine);
			//
			// m_updateCoroutine = StartCoroutine(ProcessUIUpdatesCoroutine());

			CancelInvoke(nameof(ProcessUIUpdates));
			InvokeRepeating(nameof(ProcessUIUpdates), 0, uiUpdateInterval);
		}

		private void ProcessUIUpdates() {
			if (isRunning) return;

			OptimizedUiUpdate();
		}

		// private IEnumerator ProcessUIUpdatesCoroutine() {
		// 	var waitInterval = new WaitForSeconds(uiUpdateInterval);
		//
		// 	while (true) {
		// 		OptimizedUiUpdate();
		//
		// 		yield return waitInterval;
		// 	}
		// }

		private void OptimizedUiUpdate() {
			int updatesProcessed = 0;
			this.isRunning = true;

			// Process updates in batches to prevent frame drops
			while (m_pendingUIUpdates.Count > 0 && updatesProcessed < maxUIUpdatesPerFrame) {
				try {
					m_pendingUIUpdates.Dequeue()?.Invoke();
					updatesProcessed++;
				} catch (System.Exception ex) {
					Debug.LogError($"UI Update Error: {ex.Message}");
				}
			}

			this.isRunning = false;
		}
		#endregion
	}
}
