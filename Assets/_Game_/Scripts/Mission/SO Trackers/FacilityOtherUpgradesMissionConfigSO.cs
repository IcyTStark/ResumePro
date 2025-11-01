using UnityEngine;
using System.Collections.Generic;
using NaughtyAttributes;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;

#if UNITY_EDITOR
using UnityEditor;
#endif

[System.Serializable]
public class FacilityActionMissions
{
    public FacilityTypes facilityType;
    public MissionAction[] actions;
}

public enum UpgradeType
{
    ADD_VOLUNTEER,
    ADD_CAPACITY,
    ADD_SPECIALITEM
}

[System.Serializable]
public class MissionAction
{
    public UpgradeType upgradeActionTypeName;
    public string[] missionIds;
}

[CreateAssetMenu(fileName = "FacilityMissionConfig", menuName = "Game/Facility Mission Config")]
public class FacilityOtherUpgradesMissionConfigSO : FirebaseAsset
{
    [SerializeField] private FacilityActionMissions[] facilityMissions;

    // Dictionary for fast lookup, populated at runtime
    private Dictionary<(FacilityTypes, UpgradeType), string[]> missionLookup;

#if UNITY_EDITOR
    [Space(10)]
    [Header("Mission Parser")]
    [SerializeField] private FacilityTypes selectedFacilityType = FacilityTypes.TEMPLE; // Default selection
    [SerializeField] private UpgradeType selectedUpgradeType = UpgradeType.ADD_VOLUNTEER; // Default selection
#endif

    protected override void OnBegin()
    {
        BuildLookupDictionary();
    }

    private void BuildLookupDictionary()
    {
        missionLookup = new Dictionary<(FacilityTypes, UpgradeType), string[]>();
        if (facilityMissions != null)
        {
            foreach (var facilityMission in facilityMissions)
            {
                foreach (var action in facilityMission.actions)
                {
                    missionLookup[(facilityMission.facilityType, action.upgradeActionTypeName)] = action.missionIds;
                }
            }
        }
    }

    public string[] GetMissionsForFacilityAction(FacilityTypes facilityType, UpgradeType upgradeType)
    {
        // Ensure lookup dictionary is built
        if (missionLookup == null)
            BuildLookupDictionary();
        missionLookup.TryGetValue((facilityType, upgradeType), out string[] missions);
        return missions;
    }

#if UNITY_EDITOR
    [Button("Parse Missions from Clipboard for Selected Facility & Action")]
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

        // Find or create facility and action mapping
        MissionAction missionAction = GetOrCreateMissionAction(selectedFacilityType, selectedUpgradeType);

        // Assign the parsed mission IDs
        missionAction.missionIds = missionIds.ToArray();

        // Rebuild lookup dictionary
        BuildLookupDictionary();

        EditorUtility.SetDirty(this);

        Debug.Log($"Successfully parsed {missionIds.Count} missions for {selectedFacilityType} - {selectedUpgradeType}:");
        Debug.Log($"Mission IDs: {string.Join(", ", missionIds)}");
    }

    // Helper method to find or create facility and mission action mapping
    private MissionAction GetOrCreateMissionAction(FacilityTypes facilityType, UpgradeType upgradeType)
    {
        // Initialize array if null
        if (facilityMissions == null)
        {
            facilityMissions = new FacilityActionMissions[0];
        }

        // Find existing facility mapping
        FacilityActionMissions facilityMapping = null;
        foreach (var mapping in facilityMissions)
        {
            if (mapping.facilityType == facilityType)
            {
                facilityMapping = mapping;
                break;
            }
        }

        // Create new facility mapping if not found
        if (facilityMapping == null)
        {
            facilityMapping = new FacilityActionMissions
            {
                facilityType = facilityType,
                actions = new MissionAction[0]
            };

            // Expand array and add new facility mapping
            System.Array.Resize(ref facilityMissions, facilityMissions.Length + 1);
            facilityMissions[facilityMissions.Length - 1] = facilityMapping;
        }

        // Find existing action mapping within the facility
        MissionAction actionMapping = null;
        if (facilityMapping.actions != null)
        {
            foreach (var action in facilityMapping.actions)
            {
                if (action.upgradeActionTypeName == upgradeType)
                {
                    actionMapping = action;
                    break;
                }
            }
        }

        // Create new action mapping if not found
        if (actionMapping == null)
        {
            actionMapping = new MissionAction
            {
                upgradeActionTypeName = upgradeType,
                missionIds = new string[0]
            };

            // Expand actions array and add new action mapping
            if (facilityMapping.actions == null)
            {
                facilityMapping.actions = new MissionAction[0];
            }

            System.Array.Resize(ref facilityMapping.actions, facilityMapping.actions.Length + 1);
            facilityMapping.actions[facilityMapping.actions.Length - 1] = actionMapping;
        }

        return actionMapping;
    }

    [Space(10)]
    [Header("Editor Preview")]
    [SerializeField] private bool showPreview;

    void OnValidate()
    {
        if (showPreview && facilityMissions != null)
        {
            foreach (var facility in facilityMissions)
            {
                Debug.Log($"=== {facility.facilityType} ===");
                foreach (var action in facility.actions)
                {
                    Debug.Log($"  {action.upgradeActionTypeName}: [{string.Join(", ", action.missionIds)}]");
                }
            }
        }
    }
#endif
}