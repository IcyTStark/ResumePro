using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[System.Serializable]
public class GaneshLevelMissionMapping
{
    public int facilityLevel;
    public string missionId;
}

[CreateAssetMenu(fileName = "GaneshRenovationMissionConfigSO", menuName = "ScriptableObjects/Parameters/GaneshRenovationMissionConfigSO")]
public class GaneshRenovationMissionConfigSO : FirebaseAsset
{
    [SerializeField] private GaneshLevelMissionMapping[] levelMissions;

    // Dictionary for fast lookup, populated at runtime
    private Dictionary<int, string> missionLookup;

    protected override void OnBegin()
    {
        base.OnBegin();
        BuildLookupDictionary();
    }

    private void BuildLookupDictionary()
    {
        missionLookup = new Dictionary<int, string>();

        if (levelMissions != null)
        {
            foreach (var levelMission in levelMissions)
            {
                missionLookup[levelMission.facilityLevel] = levelMission.missionId;
            }
        }
    }

    public string GetMissionIdForLevel(int facilityLevel)
    {
        // Ensure lookup dictionary is built
        if (missionLookup == null)
            BuildLookupDictionary();

        missionLookup.TryGetValue(facilityLevel, out string missionId);
        return missionId;
    }

#if UNITY_EDITOR
    [Space(10)]
    [Header("Editor Preview")]
    [SerializeField] private bool showPreview;

    void OnValidate()
    {
        if (showPreview && levelMissions != null)
        {
            Debug.Log("=== Facility Level Missions ===");
            foreach (var mission in levelMissions)
            {
                Debug.Log($"  Level {mission.facilityLevel}: {mission.missionId}");
            }
        }
    }
#endif
}