using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Facilities.Facilities;

public class SpecialMandirSpawnRenovateUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject renovateTimerObject;
    [SerializeField] private FacilityTypes facilityType = FacilityTypes.KARTHIKEYA;

    private ISignalManager signalManager;
    private SpecialMandirSpawnManager spawnManager;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
        spawnManager = ServiceLocator.GetService<SpecialMandirSpawnManager>();

        if (renovateTimerObject != null)
        {
            renovateTimerObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        signalManager?.AddListener<OnSpecialMandirSpawnTimerStarted>(HandleTimerStarted);
        signalManager?.AddListener<OnSpecialMandirTimerCompleted>(HandleTimerCompleted);

        // FIX: Check initial state when UI becomes active
        CheckAndUpdateInitialState();
    }

    private void OnDisable()
    {
        signalManager?.RemoveListener<OnSpecialMandirSpawnTimerStarted>(HandleTimerStarted);
        signalManager?.RemoveListener<OnSpecialMandirTimerCompleted>(HandleTimerCompleted);
    }

    private void CheckAndUpdateInitialState()
    {
        if (spawnManager == null || renovateTimerObject == null) return;

        // Check if this facility has an active timer
        bool isProcessing = spawnManager.IsProcessing(facilityType);
        renovateTimerObject.SetActive(isProcessing);

        if (isProcessing)
        {
            Debug.Log($"[SpecialMandirUI] Found active timer for {facilityType} on startup");
        }
    }

    private void HandleTimerStarted(OnSpecialMandirSpawnTimerStarted signal)
    {
        if (signal.facility == facilityType && renovateTimerObject != null)
        {
            renovateTimerObject.SetActive(true);
        }
    }

    private void HandleTimerCompleted(OnSpecialMandirTimerCompleted signal)
    {
        if (signal.facility == facilityType && renovateTimerObject != null)
        {
            renovateTimerObject.SetActive(false);
        }
    }
}