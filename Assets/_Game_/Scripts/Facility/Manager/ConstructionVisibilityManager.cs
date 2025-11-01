using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

[System.Serializable]
public class FacilityConstructionData
{
    [Header("Facility Info")]
    public FacilityTypes facilityType;

    [Header("Construction Objects")]
    [Tooltip("All construction GameObjects that should show/hide for this facility")]
    public List<GameObject> constructionObjects = new();

    [Header("Optional: Construction Stages")]
    [Tooltip("Different construction objects for different stages (optional)")]
    public List<GameObject> stage1Objects = new();
    public List<GameObject> stage2Objects = new();

    public void SetConstructionVisibility(bool visible)
    {
        SetObjectsActive(constructionObjects, visible);

        // Optional: Handle stages if needed
        if (stage1Objects.Count > 0)
            SetObjectsActive(stage1Objects, visible);
        if (stage2Objects.Count > 0)
            SetObjectsActive(stage2Objects, visible);
    }

    private void SetObjectsActive(List<GameObject> objects, bool active)
    {
        foreach (var obj in objects)
        {
            if (obj != null)
                obj.SetActive(active);
        }
    }
}

public class ConstructionVisibilityManager : MonoBehaviour
{
    [Header("Required References")]
    [SerializeField] private FacilityPlacementManager facilityPlacementManager;
    [SerializeField] private DynamicFacilityMapping dynamicFacilityMapping;

    [Header("Construction Mappings")]
    [Tooltip("Map each facility type to its construction objects")]
    [SerializeField] private List<FacilityConstructionData> constructionMappings = new();

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = false;

    private ISignalManager signalManager;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();

        // Auto-find references if not assigned
        if (facilityPlacementManager == null)
            facilityPlacementManager = FindFirstObjectByType<FacilityPlacementManager>();

        if (dynamicFacilityMapping == null)
            dynamicFacilityMapping = FindFirstObjectByType<DynamicFacilityMapping>();
    }

    private void Start()
    {
        // Initial update after everything is loaded
        Invoke(nameof(UpdateAllConstructionVisibility), 0.1f);
    }

    private void OnEnable()
    {
        signalManager?.AddListener<UpdatePlacementIconSignal>(OnPlacementUpdated);
        signalManager?.AddListener<OnPlacementMapSaveDataFetchedSignal>(OnSaveDataLoaded);
    }

    private void OnDisable()
    {
        signalManager?.RemoveListener<UpdatePlacementIconSignal>(OnPlacementUpdated);
        signalManager?.RemoveListener<OnPlacementMapSaveDataFetchedSignal>(OnSaveDataLoaded);
    }

    private void OnPlacementUpdated(UpdatePlacementIconSignal signal = null)
    {
        UpdateAllConstructionVisibility();
    }

    private void OnSaveDataLoaded(OnPlacementMapSaveDataFetchedSignal signal = null)
    {
        // Small delay to ensure everything is properly loaded
        Invoke(nameof(UpdateAllConstructionVisibility), 0.1f);
    }

    public void UpdateAllConstructionVisibility()
    {
        if (facilityPlacementManager == null || dynamicFacilityMapping == null)
        {
            if (showDebugLogs)
                Debug.LogWarning("[ConstructionManager] Missing required references!");
            return;
        }

        var facilityButtons = dynamicFacilityMapping.GetFacilityUnlockButtons();

        if (showDebugLogs)
            Debug.Log($"[ConstructionManager] Updating visibility for {facilityButtons.Count} facilities");

        foreach (var mapping in constructionMappings)
        {
            var button = facilityButtons.Find(b => b.FacilityType == mapping.facilityType);

            if (button != null)
            {
                // Construction should be visible when:
                // 1. Button is active (player meets level requirement)
                // 2. Facility is not yet built
                bool shouldShowConstruction = button.gameObject.activeInHierarchy &&
                                            !button.IsUnlockedBuildingSpawned;

                mapping.SetConstructionVisibility(shouldShowConstruction);

                if (showDebugLogs)
                {
                    Debug.Log($"[ConstructionManager] {mapping.facilityType}: " +
                             $"Button Active: {button.gameObject.activeInHierarchy}, " +
                             $"Building Spawned: {button.IsUnlockedBuildingSpawned}, " +
                             $"Construction Visible: {shouldShowConstruction}");
                }
            }
            else if (showDebugLogs)
            {
                Debug.LogWarning($"[ConstructionManager] No button found for {mapping.facilityType}");
            }
        }
    }

    // Public method to force update a specific facility
    public void UpdateFacilityConstruction(FacilityTypes facilityType)
    {
        var mapping = constructionMappings.Find(m => m.facilityType == facilityType);
        var facilityButtons = dynamicFacilityMapping.GetFacilityUnlockButtons();
        var button = facilityButtons.Find(b => b.FacilityType == facilityType);

        if (mapping != null && button != null)
        {
            bool shouldShow = button.gameObject.activeInHierarchy && !button.IsUnlockedBuildingSpawned;
            mapping.SetConstructionVisibility(shouldShow);

            if (showDebugLogs)
                Debug.Log($"[ConstructionManager] Updated {facilityType}: {shouldShow}");
        }
    }

    // Debug method to show/hide all construction
    [NaughtyAttributes.Button("Show All Construction")]
    private void ShowAllConstruction()
    {
        foreach (var mapping in constructionMappings)
        {
            mapping.SetConstructionVisibility(true);
        }
    }

    [NaughtyAttributes.Button("Hide All Construction")]
    private void HideAllConstruction()
    {
        foreach (var mapping in constructionMappings)
        {
            mapping.SetConstructionVisibility(false);
        }
    }

    [NaughtyAttributes.Button("Update All Visibility")]
    private void ForceUpdateAll()
    {
        UpdateAllConstructionVisibility();
    }

    // Validation method to check setup
    private void OnValidate()
    {
        // Check for duplicate facility types
        var duplicates = constructionMappings
            .GroupBy(x => x.facilityType)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key);

        if (duplicates.Any())
        {
            Debug.LogWarning($"[ConstructionManager] Duplicate facility types found: {string.Join(", ", duplicates)}");
        }

        // Check for missing construction objects
        foreach (var mapping in constructionMappings)
        {
            if (mapping.constructionObjects.Count == 0 &&
                mapping.stage1Objects.Count == 0 &&
                mapping.stage2Objects.Count == 0)
            {
                Debug.LogWarning($"[ConstructionManager] {mapping.facilityType} has no construction objects assigned!");
            }
        }
    }
}