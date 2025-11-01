using System.Collections;
using System.Collections.Generic;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

public class AutoUnlockManager : MonoBehaviour
{
    [SerializeField] private FacilityPlacementManager facilityPlacementManager;
    [SerializeField] private DynamicFacilityMapping dynamicFacilityMapping;

    private ISignalManager signalManager;
    private int lastDivinityLevel = -1;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();

        TryGetComponent(out facilityPlacementManager);
        TryGetComponent(out dynamicFacilityMapping);
        
    }

    private void Start()
    {
        lastDivinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
    }

    private void OnEnable()
    {
        // Listen for divinity level changes - replace with your actual signal
        signalManager?.AddListener<OnDivinityLevelIncreased>(OnDivinityChanged);
    }

    private void OnDisable()
    {
        signalManager?.RemoveListener<OnDivinityLevelIncreased>(OnDivinityChanged);
    }

    private void OnDivinityChanged(OnDivinityLevelIncreased signal = null)
    {
        int currentDivinity = SaveSystemHelper.GameData.Data.divinityLevel;

        // Only auto-unlock if divinity increased
        if (currentDivinity > lastDivinityLevel && currentDivinity != 0)
        {
            AutoUnlockBuildings(currentDivinity);
        }

        lastDivinityLevel = currentDivinity;
    }

    private void AutoUnlockBuildings(int divinityLevel)
    {
        var facilityButtons = dynamicFacilityMapping.GetFacilityUnlockButtons();

        foreach (var button in facilityButtons)
        {
            if (!button.IsUnlockedBuildingSpawned && button.UnlockLevel <= divinityLevel)
            {
                button.Unlock();
            }
        }
    }
}