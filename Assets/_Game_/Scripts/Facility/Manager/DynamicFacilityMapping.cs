using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class DynamicFacilityMapping : MonoBehaviour
{
    [SerializeField] private List<FacilityUnlockButton> facilityUnlockButtons = new();
    [SerializeField] private FacilityPlacementManager facilityPlacementManager;
    [SerializeField] private DynamicFacilitySO dynamicFacilitySO;

    // Public property to expose facility buttons to FacilityPlacementManager
    public List<FacilityUnlockButton> GetFacilityUnlockButtons() => facilityUnlockButtons;

    private void Awake()
    {
        AssignValuesFromSO();
    }

    private void AssignValuesFromSO()
    {
        if (facilityUnlockButtons == null || facilityUnlockButtons.Count == 0)
            return;

        if (dynamicFacilitySO?.facilityUnlockDetails == null || dynamicFacilitySO.facilityUnlockDetails.Count == 0)
            return;

        // Ensure we don't exceed either list's bounds
        int maxCount = Mathf.Min(facilityUnlockButtons.Count, dynamicFacilitySO.facilityUnlockDetails.Count);

        for (int i = 0; i < maxCount; i++)
        {
            var selectedConfig = dynamicFacilitySO.facilityUnlockDetails[i];

            // Configure the unlock button with SO data
            facilityUnlockButtons[i].SetDataFromSO(selectedConfig);
        }
    }

    // Optional: Method to validate configuration
    [NaughtyAttributes.Button("Validate Configuration")]
    private void ValidateConfiguration()
    {
        if (facilityUnlockButtons.Count != dynamicFacilitySO.facilityUnlockDetails.Count)
        {
            Debug.LogWarning($"Mismatch: {facilityUnlockButtons.Count} buttons vs {dynamicFacilitySO.facilityUnlockDetails.Count} configs");
        }

        // Check for duplicate facility types
        var facilityTypes = dynamicFacilitySO.facilityUnlockDetails.Select(f => f.facilityType).ToList();
        var duplicates = facilityTypes.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key);

        if (duplicates.Any())
        {
            Debug.LogError($"Duplicate facility types found: {string.Join(", ", duplicates)}");
        }
    }
}