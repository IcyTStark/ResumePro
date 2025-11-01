using UnityEngine;
using System.Collections.Generic;
using NaughtyAttributes;
using UnityEditor;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;

[System.Serializable]
public class FacilityMissions
{
    public FacilityTypes facilityType;
    public string[] missionIds;
}

[CreateAssetMenu(fileName = "ServeTimeMissionConfig", menuName = "Game/Serve Time Mission Config")]
public class ServeTimeMissionConfigSO : FirebaseAsset
{
    [SerializeField] private FacilityMissions[] facilityMissions;

    // Dictionary for fast lookup, populated at runtime
    private Dictionary<FacilityTypes, string[]> missionLookup;

    protected override void OnBegin()
    {
        base.OnBegin();
        BuildLookupDictionary();
    }

    private void BuildLookupDictionary()
    {
        missionLookup = new Dictionary<FacilityTypes, string[]>();

        if (facilityMissions != null)
        {
            foreach (var facilityMission in facilityMissions)
            {
                missionLookup[facilityMission.facilityType] = facilityMission.missionIds;
            }
        }
    }

    public string[] GetMissionsForFacility(FacilityTypes facilityType)
    {
        // Ensure lookup dictionary is built
        if (missionLookup == null)
            BuildLookupDictionary();

        missionLookup.TryGetValue(facilityType, out string[] missions);
        return missions;
    }

#if UNITY_EDITOR
    [Space(10)]
    [Header("Editor Preview")]
    [SerializeField] private bool showPreview;

    [Header("Mission Parser")]
    [SerializeField] private FacilityTypes selectedFacilityType = FacilityTypes.TEMPLE;

    void OnValidate()
    {
        if (showPreview && facilityMissions != null)
        {
            foreach (var facility in facilityMissions)
            {
                Debug.Log($"{facility.facilityType}: [{string.Join(", ", facility.missionIds)}]");
            }
        }
    }

    [Button("Parse Missions from Clipboard for Selected Facility")]
    private void ParseMissionsFromClipboard()
    {
        string clipboardData = EditorGUIUtility.systemCopyBuffer;

        if (string.IsNullOrEmpty(clipboardData))
        {
            Debug.LogWarning("Clipboard is empty!");
            return;
        }

        // Split by newlines and filter out empty entries
        string[] lines = clipboardData.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);

        List<string> missionIds = new List<string>();

        foreach (string line in lines)
        {
            string trimmed = line.Trim();
            if (!string.IsNullOrEmpty(trimmed))
            {
                missionIds.Add(trimmed);
            }
        }

        if (missionIds.Count == 0)
        {
            Debug.LogWarning("No valid mission IDs found in clipboard!");
            return;
        }

        // Find or create facility mission mapping
        FacilityMissions facilityMapping = GetOrCreateFacilityMapping(selectedFacilityType);

        // Assign the parsed mission IDs
        facilityMapping.missionIds = missionIds.ToArray();

        // Rebuild lookup dictionary
        BuildLookupDictionary();

        EditorUtility.SetDirty(this);

        Debug.Log($"Successfully parsed {missionIds.Count} missions for {selectedFacilityType}:");
        Debug.Log($"Mission IDs: {string.Join(", ", missionIds)}");
    }

    private FacilityMissions GetOrCreateFacilityMapping(FacilityTypes facilityType)
    {
        // Initialize array if null
        if (facilityMissions == null)
        {
            facilityMissions = new FacilityMissions[0];
        }

        // Find existing mapping
        foreach (var mapping in facilityMissions)
        {
            if (mapping.facilityType == facilityType)
            {
                return mapping;
            }
        }

        // Create new mapping if not found
        var newMapping = new FacilityMissions
        {
            facilityType = facilityType,
            missionIds = new string[0]
        };

        // Expand array and add new mapping
        System.Array.Resize(ref facilityMissions, facilityMissions.Length + 1);
        facilityMissions[facilityMissions.Length - 1] = newMapping;

        return newMapping;
    }
#endif
}