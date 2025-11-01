using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[System.Serializable]
public class FacilitySpawnMissionMapping
{
    public FacilityTypes facilityTypes;
    public string missionID;
}

[CreateAssetMenu(fileName = "FacilitySpawnMissionConfigSO", menuName = "ScriptableObjects/Parameters/FacilitySpawnMissionConfigSO")]
public class FacilitySpawnMissionConfigSO : FirebaseAsset
{
    [SerializeField] private FacilitySpawnMissionMapping[] facilitySpawnMissionMappings;

    private Dictionary<FacilityTypes, string> missionLookup;

    protected override void OnBegin()
    {
        base.OnBegin();
        BuildLookupDictionary();
    }

    private void BuildLookupDictionary()
    {
        missionLookup = new Dictionary<FacilityTypes, string>();

        if (facilitySpawnMissionMappings != null)
        {
            foreach (var facility in facilitySpawnMissionMappings)
            {
                missionLookup[facility.facilityTypes] = facility.missionID;
            }
        }
    }

    public string GetSpawnMissionForFacility(FacilityTypes facilityType)
    {
        // Ensure lookup dictionary is built
        if (missionLookup == null)
            BuildLookupDictionary();

        missionLookup.TryGetValue(facilityType, out string missionId);
        return missionId;
    }

#if UNITY_EDITOR
    [Space(10)]
    [Header("Editor Preview")]
    [SerializeField] private bool showPreview;

    void OnValidate()
    {
        if (showPreview && facilitySpawnMissionMappings != null)
        {
            foreach (var facility in facilitySpawnMissionMappings)
            {
                Debug.Log($"{facility.facilityTypes}: {facility.missionID}");
            }
        }
    }
#endif
}