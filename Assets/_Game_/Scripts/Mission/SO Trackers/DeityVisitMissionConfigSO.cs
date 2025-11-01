using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[System.Serializable]
public class VisitMissionMapping
{
    public int divinityLevel;
    public string missionId;
}

[CreateAssetMenu(fileName = "DeityVisitMissionConfig", menuName = "Game/Deity Visit Mission Config")]
public class DeityVisitMissionConfigSO : FirebaseAsset
{
    [Header("Shiva Visit Missions")]
    [SerializeField] private VisitMissionMapping[] shivaVisitMissions;

    [Header("Ganesh Visit Missions")]
    [SerializeField] private VisitMissionMapping[] ganeshVisitMissions;

    [Header("Karthikeya Visit Missions")]
	[SerializeField] private VisitMissionMapping[] karthikeyaVisitMissions;

	// Two separate dictionaries for fast lookup
	private Dictionary<int, string> shivaVisitLookup;
    private Dictionary<int, string> ganeshVisitLookup;
    private Dictionary<int, string> karthikeyaVisitLookup;

    protected override void OnBegin()
    {
        base.OnBegin();
        BuildLookupDictionaries();
    }

    private void BuildLookupDictionaries()
    {
        // Build Shiva visit dictionary
        shivaVisitLookup = new Dictionary<int, string>();
        if (shivaVisitMissions != null)
        {
            foreach (var mission in shivaVisitMissions)
            {
                shivaVisitLookup[mission.divinityLevel] = mission.missionId;
            }
        }

        // Build Ganesh visit dictionary
        ganeshVisitLookup = new Dictionary<int, string>();
        if (ganeshVisitMissions != null)
        {
            foreach (var mission in ganeshVisitMissions)
            {
                ganeshVisitLookup[mission.divinityLevel] = mission.missionId;
            }
        }

		karthikeyaVisitLookup = new Dictionary<int, string>();
		if (ganeshVisitMissions != null) {
			foreach (var mission in karthikeyaVisitMissions) {
				karthikeyaVisitLookup[mission.divinityLevel] = mission.missionId;
			}
		}
	}

    public string GetShivaVisitMissionForLevel(int divinityLevel)
    {
        // Ensure lookup dictionaries are built
        if (shivaVisitLookup == null)
            BuildLookupDictionaries();

        shivaVisitLookup.TryGetValue(divinityLevel, out string missionId);
        return missionId;
    }

    public string GetGaneshVisitMissionForLevel(int divinityLevel)
    {
        // Ensure lookup dictionaries are built
        if (ganeshVisitLookup == null)
            BuildLookupDictionaries();

        ganeshVisitLookup.TryGetValue(divinityLevel, out string missionId);
        return missionId;
    }

	public string GetKarthikeyaVisitMissionForLevel(int divinityLevel) {
		// Ensure lookup dictionaries are built
		if (karthikeyaVisitLookup == null)
			BuildLookupDictionaries();

		karthikeyaVisitLookup.TryGetValue(divinityLevel, out string missionId);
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
            if (shivaVisitMissions != null)
            {
                Debug.Log("=== Shiva Visit Missions ===");
                foreach (var mission in shivaVisitMissions)
                {
                    Debug.Log($"  Divinity Level {mission.divinityLevel}: {mission.missionId}");
                }
            }

            if (ganeshVisitMissions != null)
            {
                Debug.Log("=== Ganesh Visit Missions ===");
                foreach (var mission in ganeshVisitMissions)
                {
                    Debug.Log($"  Divinity Level {mission.divinityLevel}: {mission.missionId}");
                }
            }
        }
    }
#endif
}