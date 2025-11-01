using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[System.Serializable]
public class UpgradeMissionMapping
{
    public int divinityLevel;
    public string missionId;
}

[CreateAssetMenu(fileName = "KarthikeyaUpgradeConfig", menuName = "Game/Karthikeya Upgrade Config")]
public class KarthikeyaUpgradeMissionConfig : FirebaseAsset
{
    [Header("Karthikeya Upgrade Missions")]
    [SerializeField] private UpgradeMissionMapping[] karthikeyaUpgradeMissions;
    public UpgradeMissionMapping[] KarthikeyaUpgradeMissions => karthikeyaUpgradeMissions;

    // Dictionary for fast lookup
    private Dictionary<int, string> karthikeyaUpgradeLookup;

    protected override void OnBegin()
    {
        base.OnBegin();
        BuildLookupDictionary();
    }

    private void BuildLookupDictionary()
    {
        // Build Karthikeya upgrade dictionary
        karthikeyaUpgradeLookup = new Dictionary<int, string>();
        if (karthikeyaUpgradeMissions != null)
        {
            foreach (var mission in karthikeyaUpgradeMissions)
            {
                karthikeyaUpgradeLookup[mission.divinityLevel] = mission.missionId;
            }
        }
    }

    public string GetKarthikeyaUpgradeMissionForLevel(int divinityLevel)
    {
        // Ensure lookup dictionary is built
        if (karthikeyaUpgradeLookup == null)
            BuildLookupDictionary();

        karthikeyaUpgradeLookup.TryGetValue(divinityLevel, out string missionId);
        return missionId;
    }

#if UNITY_EDITOR
    [Space(10)]
    [Header("Editor Preview")]
    [SerializeField] private bool showPreview;

    void OnValidate()
    {
        if (showPreview)
        {
            if (karthikeyaUpgradeMissions != null)
            {
                Debug.Log("=== Karthikeya Upgrade Missions ===");
                foreach (var mission in karthikeyaUpgradeMissions)
                {
                    Debug.Log($"  Divinity Level {mission.divinityLevel}: {mission.missionId}");
                }
            }
        }
    }

    [NaughtyAttributes.Button("Parse Karthikeya Upgrade Missions from Clipboard")]
    private void ParseKarthikeyaUpgradeMissionsFromClipboard()
    {
        string clipboardData = UnityEditor.EditorGUIUtility.systemCopyBuffer;
        string[] lines = clipboardData.Split('\n');
        List<UpgradeMissionMapping> missions = new List<UpgradeMissionMapping>();

        foreach (string line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            string[] parts = line.Split('\t');
            if (parts.Length >= 2)
            {
                int level = int.Parse(parts[0].Trim());
                string missionId = parts[1].Trim();

                missions.Add(new UpgradeMissionMapping
                {
                    divinityLevel = level,
                    missionId = missionId
                });
            }
        }

        karthikeyaUpgradeMissions = missions.ToArray();
        BuildLookupDictionary();
        UnityEditor.EditorUtility.SetDirty(this);
        Debug.Log($"Parsed {missions.Count} Karthikeya Upgrade missions");
    }
#endif
}