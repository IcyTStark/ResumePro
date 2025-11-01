using UnityEngine;

namespace Nukebox.Games {
	using System.Collections;
	using UnityEngine;

	public class ProximityAudioDucker : MonoBehaviour {
		[Header("Target Settings")]
		public string targetTag = "HighPriorityAudio";

		[Header("Ducking Settings")]
		public float detectionRange = 5f;
		public float duckVolume = 0.2f;
		public float normalVolume = 1f;
		public float fadeSpeed = 2f;

		[Header("Performance")]
		public float updateInterval = 0.1f; // How often to refresh target AudioSources

		private float targetVolume;
		[Header("Runtime Info (Do Not Modify)")]
		[SerializeField] private AudioSource audioSource;
		[SerializeField] private GameObject targetObject;
		[SerializeField] private AudioSource[] targetAudioSources;
		private float lastUpdateTime;

		void Start() {
			targetVolume = normalVolume;

			// Get the AudioSource component attached to this GameObject
			audioSource = GetComponentInChildren<AudioSource>();

			if (audioSource == null) {
				Debug.LogError("No AudioSource found on " + gameObject.name);
				enabled = false;
				return;
			}

			FindTargetAndAudioSources();
		}

		void Update() {
			// Periodically refresh target object and its AudioSources
			if (Time.time - lastUpdateTime > updateInterval) {
				FindTargetAndAudioSources();
				lastUpdateTime = Time.time;
			}

			// Safety check
			if (targetObject == null || targetAudioSources == null) return;

			// Check distance between this GameObject and target GameObject
			float distance = Vector3.Distance(transform.position, targetObject.transform.position);

			// Check if any AudioSource in target or its children is playing
			bool anyAudioPlaying = false;

			foreach (AudioSource targetAudioSource in targetAudioSources) {
				if (targetAudioSource != null && targetAudioSource.isPlaying) {
					anyAudioPlaying = true;
					break;
				}
			}

			// Only duck if within range AND any audio is playing
			bool shouldDuck = anyAudioPlaying && distance <= detectionRange;

			// Set target volume
			targetVolume = shouldDuck ? duckVolume : normalVolume;

			// Smooth volume transition
			audioSource.volume = Mathf.Lerp(audioSource.volume,
										  targetVolume,
										  fadeSpeed * Time.deltaTime);
		}

		void FindTargetAndAudioSources() {
			// Find the target GameObject by tag
			targetObject = GameObject.FindGameObjectWithTag(targetTag);

            if (targetObject == null)
            {
               // Debug.LogWarning("No GameObject found with tag: " + targetTag);
                targetAudioSources = null;
                return;
            }

			// Get all AudioSource components from target and its children
			targetAudioSources = targetObject.GetComponentsInChildren<AudioSource>();

            if (targetAudioSources.Length == 0)
            {
              //  Debug.LogWarning("No AudioSource components found in " + targetObject.name + " or its children");
            }
            else
            {
               // Debug.Log("Found " + targetAudioSources.Length + " AudioSource(s) in " + targetObject.name + " and its children");
            }
        }

		// Optional: Method to manually refresh target AudioSources if needed
		public void RefreshTargetAudioSources() {
			FindTargetAndAudioSources();
		}
	}
}
