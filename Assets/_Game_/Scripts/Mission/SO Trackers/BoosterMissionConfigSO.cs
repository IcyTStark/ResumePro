using System.Collections.Generic;
using NaughtyAttributes;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEditor;
using UnityEngine;

[System.Serializable]
public class BoosterMissionMapping
{
    public BoosterType boosterType;
    public VisitMissionMappin[] levelMissions;
}

[System.Serializable]
public class VisitMissionMappin
{
    public int divinityLevel;
    public string missionId;
}

public enum BoosterType
{
    Aarti,
    Darshan,
    Bhajan
}

[CreateAssetMenu(fileName = "BoosterMissionConfig", menuName = "Game/Booster Mission Config")]
public class BoosterMissionConfigSO : FirebaseAsset
{
    [SerializeField] private BoosterMissionMapping[] boosterMissions;

    // Dictionary for fast lookup, populated at runtime
    private Dictionary<(BoosterType, int), string> missionLookup;

    protected override void OnBegin()
    {
        base.OnBegin();
        BuildLookupDictionary();
    }

    private void BuildLookupDictionary()
    {
        missionLookup = new Dictionary<(BoosterType, int), string>();

        if (boosterMissions != null)
        {
            foreach (var boosterMapping in boosterMissions)
            {
                foreach (var levelMission in boosterMapping.levelMissions)
                {
                    missionLookup[(boosterMapping.boosterType, levelMission.divinityLevel)] = levelMission.missionId;
                }
            }
        }
    }

    public string GetMissionIdForBoosterAtLevel(BoosterType boosterType, int divinityLevel)
    {
        // Ensure lookup dictionary is built
        if (missionLookup == null)
            BuildLookupDictionary();

        missionLookup.TryGetValue((boosterType, divinityLevel), out string missionId);
        return missionId;
    }

    // Helper method to get booster type from IBooster interface
    public BoosterType GetBoosterType(IBooster booster)
    {
        return booster switch
        {
            AartiBooster => BoosterType.Aarti,
            VIPDarshanBooster => BoosterType.Darshan,
            BhajanBooster => BoosterType.Bhajan,
            _ => throw new System.NotImplementedException($"Unknown booster type: {booster.GetType()}")
        };
    }

#if UNITY_EDITOR
    [Button("Parse Aarti Missions from Clipboard")]
    private void ParseAartiMissionsFromClipboard()
    {
        ParseMissionsForBooster(BoosterType.Aarti, "Aarti");
    }

    [Button("Parse Bhajan Missions from Clipboard")]
    private void ParseBhajanMissionsFromClipboard()
    {
        ParseMissionsForBooster(BoosterType.Bhajan, "Bhajan");
    }

    [Button("Parse VIP Darshan Missions from Clipboard")]
    private void ParseVIPDarshanMissionsFromClipboard()
    {
        ParseMissionsForBooster(BoosterType.Darshan, "VIP Darshan");
    }

    private void ParseMissionsForBooster(BoosterType boosterType, string boosterName)
    {
        string clipboardData = EditorGUIUtility.systemCopyBuffer;
        string[] lines = clipboardData.Split('\n');

        List<VisitMissionMappin> missions = new List<VisitMissionMappin>();

        foreach (string line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            string[] parts = line.Split('\t');
            if (parts.Length >= 2)
            {
                int level = int.Parse(parts[0].Trim());
                string missionId = parts[1].Trim();

                missions.Add(new VisitMissionMappin
                {
                    divinityLevel = level,
                    missionId = missionId
                });
            }
        }

        // Find or create booster mapping
        var boosterMapping = System.Array.Find(boosterMissions, x => x.boosterType == boosterType);
        if (boosterMapping == null)
        {
            System.Array.Resize(ref boosterMissions, boosterMissions.Length + 1);
            boosterMapping = new BoosterMissionMapping { boosterType = boosterType };
            boosterMissions[boosterMissions.Length - 1] = boosterMapping;
        }

        boosterMapping.levelMissions = missions.ToArray();
        BuildLookupDictionary();
        EditorUtility.SetDirty(this);

        Debug.Log($"Parsed {missions.Count} {boosterName} missions");
    }

    [Space(10)]
    [Header("Editor Preview")]
    [SerializeField] private bool showPreview;

    void OnValidate()
    {
        if (showPreview && boosterMissions != null)
        {
            foreach (var booster in boosterMissions)
            {
                Debug.Log($"=== {booster.boosterType} ===");
                foreach (var mission in booster.levelMissions)
                {
                    Debug.Log($"  Level {mission.divinityLevel}: {mission.missionId}");
                }
            }
        }
    }
#endif
}