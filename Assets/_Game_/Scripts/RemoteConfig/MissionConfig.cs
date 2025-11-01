using System;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using Newtonsoft.Json;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Mission.ScriptableObjects;
using Nukebox.Games.MissionSystem.Data;
using Nukebox.Games.MissionSystem.Enum;
using UnityEditor;
using UnityEngine;

namespace Nukebox.Games.RemoteConfig
{
    [CreateAssetMenu(fileName = "MissionConfig", menuName = "Firebase/Mission/MissionConfig")]
    public class MissionConfig : FirebaseAsset
    {
        #region Variables
        public int divinityToShowHandTapFtue = 2;
        public List<MissionData> Missions;
        public List<DivinityMissionData> divinityMissionMapping;

        [JsonIgnore] private Dictionary<int, DivinityMissionData> divinityMissionDictionary;


        [JsonIgnore] public bool convertingJson = false;

        [ShowIf("convertingJson"), TextArea(10, 20)]
        [JsonIgnore] public string jsonInput;
        #endregion

        #region Methods
        [Button]
        public void SetupFacilityType()
        {
            foreach (var mission in Missions)
            {
                if (int.TryParse(mission.facilityType, out int enumValue) &&
                    Enum.IsDefined(typeof(FacilityTypes), enumValue))
                {
                    mission.facilityType = ((FacilityTypes)enumValue).ToString();
                }
                else
                {
                    Debug.LogWarning($"Invalid facilityType value: {mission.facilityType} in mission {mission.Name}");
                    mission.facilityType = "UNKNOWN";
                }
            }
        }

        [Button("Assign Mission Button Types")]
        public void AssignMissionButtonTypes()
        {
            if (Missions == null || Missions.Count == 0)
            {
                Debug.LogWarning("No missions found to assign button types.");
                return;
            }

            int assignedCount = 0;

            foreach (var mission in Missions)
            {
                mission.missionButtonType = DetermineMissionButtonType(mission);
                assignedCount++;
            }

            Debug.Log($"Assigned mission button types to {assignedCount} missions.");

#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        [Button("Copy Mission Button Types to Clipboard")]
        public void CopyMissionButtonTypesToClipboard()
        {
            if (Missions == null || Missions.Count == 0)
            {
                Debug.LogWarning("No missions available.");
                return;
            }

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Mission ID\tMission Name\tButton Type");

            foreach (var mission in Missions)
            {
                sb.AppendLine($"{mission.Id}\t{mission.Name}\t{mission.missionButtonType}");
            }

            GUIUtility.systemCopyBuffer = sb.ToString();
            Debug.Log("✅ Mission button types copied to clipboard in tab-separated format.");
        }

        private MissionButtonType DetermineMissionButtonType(MissionData mission)
        {
            string missionName = mission.Name.ToLower();
            string localizationKey = mission.titleLocalizationKey?.ToLower() ?? "";

            // Check for Booster missions first
            if (missionName.Contains("aarti") || localizationKey.Contains("aarti"))
            {
                return MissionButtonType.AartiBoosterButton;
            }

            if (missionName.Contains("vip darshan") || localizationKey.Contains("vip"))
            {
                return MissionButtonType.VipDarshanBoosterButton;
            }

            if (missionName.Contains("bhajan") || localizationKey.Contains("bhajan"))
            {
                return MissionButtonType.BhajanBoosterButton;
            }

            // Check for Facility Unlock missions
            if (missionName.Contains("setup") || missionName.Contains("build"))
            {
                return MissionButtonType.UnlockFacility;
            }

            if (missionName.Contains("upgrade") && missionName.Contains("capacity") && missionName.Contains("donation"))
            {
                return MissionButtonType.DonationCapacity;
            }

            // Check for Capacity Upgrade missions
            if (missionName.Contains("increase") && missionName.Contains("capacity"))
            {
                return MissionButtonType.CapacityBuyButton;
            }

            if (missionName.Contains("upgrade") && missionName.Contains("capacity"))
            {
                return MissionButtonType.CapacityBuyButton;
            }

            if (missionName.Contains("upgrade") && missionName.Contains("donation"))
            {
                return MissionButtonType.DonationLevelButton;
            }

          

            if (missionName.Contains("capacity to"))
            {
                return MissionButtonType.CapacityBuyButton;
            }

            // Check for Volunteer missions (Add Bhakts)
            if (missionName.Contains("add") && missionName.Contains("bhakt"))
            {
                return MissionButtonType.BhaktsBuyButton;
            }

            if (missionName.Contains("add") && missionName.Contains("sevaks"))
            {
                return MissionButtonType.BhaktsBuyButton;
            }

            if (missionName.Contains("upgrade") && missionName.Contains("to level") && mission.facilityType == "WASHAREA")
            {
                return MissionButtonType.CapacityBuyButton;
            }

            if (missionName.Contains("upgrade") && mission.facilityType == "WASHAREA")
            {
                return MissionButtonType.CapacityBuyButton;
            }

            // Check for Serve Time Upgrade missions (Level upgrades)
            if (missionName.Contains("upgrade") && missionName.Contains("to level"))
            {
                return MissionButtonType.ServeTimeUpgradeButton;
            }

            if (missionName.Contains("upgrade"))
            {
                return MissionButtonType.ServeTimeUpgradeButton;
            }

            // Check for Special Item missions (based on localization keys)
            if (IsSpecialItemMission(mission))
            {
                return MissionButtonType.SpecialItemUpgradeButton;
            }

            // Default to Unknown for missions like "Serve Devotees", "Earn Punya", etc.
            return MissionButtonType.Unknown;
        }

        private bool IsSpecialItemMission(MissionData mission)
        {
            string missionName = mission.Name.ToLower();
            string localizationKey = mission.titleLocalizationKey?.ToLower() ?? "";

            // Flower Shop missions
            if ((localizationKey.Contains("flower") || missionName.Contains("flowers")) &&
                (missionName.Contains("add") || missionName.Contains("upgrade")))
            {
                return true;
            }

            // Prasad Shop missions
            if ((localizationKey.Contains("prasad") || missionName.Contains("prasad")) &&
                (missionName.Contains("add") || missionName.Contains("upgrade")))
            {
                return true;
            }

            // Bhojnalaya / Food missions
            if ((localizationKey.Contains("food") || missionName.Contains("food")) &&
                (missionName.Contains("add") || missionName.Contains("upgrade")))
            {
                return true;
            }

            // Book Shop missions
            if ((localizationKey.Contains("book") || missionName.Contains("books")) &&
                (missionName.Contains("add") || missionName.Contains("upgrade")))
            {
                return true;
            }

            // Cloth Shop missions
            if ((localizationKey.Contains("cloth") || missionName.Contains("clothes")) &&
                (missionName.Contains("add") || missionName.Contains("upgrade")))
            {
                return true;
            }

            // Diya Shop missions
            if ((localizationKey.Contains("diya") || missionName.Contains("diya")) &&
                (missionName.Contains("add") || missionName.Contains("upgrade")))
            {
                return true;
            }

            return false;
        }

        [Button("Reset All Mission Button Types")]
        public void ResetAllMissionButtonTypes()
        {
            if (Missions == null || Missions.Count == 0)
            {
                Debug.LogWarning("No missions found to reset button types.");
                return;
            }

            foreach (var mission in Missions)
            {
                mission.missionButtonType = MissionButtonType.Unknown;
            }

            Debug.Log($"Reset mission button types for {Missions.Count} missions to Unknown.");

#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        [Button("Show Mission Button Type Distribution")]
        public void ShowMissionButtonTypeDistribution()
        {
            if (Missions == null || Missions.Count == 0)
            {
                Debug.LogWarning("No missions found.");
                return;
            }

            var distribution = new Dictionary<MissionButtonType, int>();

            foreach (var mission in Missions)
            {
                if (!distribution.ContainsKey(mission.missionButtonType))
                    distribution[mission.missionButtonType] = 0;

                distribution[mission.missionButtonType]++;
            }

            // Build the output string
            var output = new System.Text.StringBuilder();
            output.AppendLine("Mission Button Type Distribution:");

            foreach (var kvp in distribution.OrderBy(x => x.Key.ToString()))
            {
                output.AppendLine($"  {kvp.Key}: {kvp.Value} missions");
            }

            // Add total count
            output.AppendLine($"\nTotal Missions: {Missions.Count}");

            // Build clipboard format (tab-separated for easy pasting into spreadsheets)
            var clipboardContent = new System.Text.StringBuilder();
            clipboardContent.AppendLine("Button Type\tCount\tPercentage");

            foreach (var kvp in distribution.OrderBy(x => x.Key.ToString()))
            {
                float percentage = (float)kvp.Value / Missions.Count * 100f;
                clipboardContent.AppendLine($"{kvp.Key}\t{kvp.Value}\t{percentage:F1}%");
            }

            clipboardContent.AppendLine($"Total\t{Missions.Count}\t100.0%");

            // Log to console
            string consoleOutput = output.ToString();
            Debug.Log(consoleOutput);

            // Copy to clipboard
            string clipboardOutput = clipboardContent.ToString();
            GUIUtility.systemCopyBuffer = clipboardOutput;

            Debug.Log("Mission distribution copied to clipboard in tab-separated format!");
        }

        [Button("Validate Mission Button Types")]
        public void ValidateMissionButtonTypes()
        {
            if (Missions == null || Missions.Count == 0)
            {
                Debug.LogWarning("No missions found to validate.");
                return;
            }

            var unknownMissions = Missions.Where(m => m.missionButtonType == MissionButtonType.Unknown).ToList();

            if (unknownMissions.Count > 0)
            {
                Debug.LogWarning($"Found {unknownMissions.Count} missions with Unknown button type:");
                foreach (var mission in unknownMissions)
                {
                    Debug.LogWarning($"  {mission.Id}: {mission.Name}");
                }
            }
            else
            {
                Debug.Log("All missions have been assigned appropriate button types!");
            }
        }

        [Button]
        public void SetProgressGroup()
        {
            foreach (var mission in Missions)
            {
                var group = GetProgressGroup(mission.Name);
                mission.GroupName = group;
            }
        }

        [ContextMenu("Convert JSON to MissionData List")]
        public void ConvertJsonToMissions()
        {
            //            List<MissionJsonEntry> rawEntries = JsonConvert.DeserializeObject<List<MissionJsonEntry>>(jsonInput);

            //            Missions = new List<MissionData>();
            //            divinityMissionMapping = new List<DivinityMissionData>();

            //            Dictionary<int, List<string>> divinityMissionMap = new Dictionary<int, List<string>>();

            //            foreach (var entry in rawEntries)
            //            {
            //                string missionId = $"D{entry.Divinity}_M{entry.SlNo}";

            //                var mission = new MissionData
            //                {
            //                    id = missionId,
            //                    name = entry.Mission,
            //                    TargetValue = entry.Goal.ToString(),
            //                    Type = MissionDataType.Int, // You can enhance this logic for different types
            //                    isMissionSpecial = entry.SpecialMissions.Equals("TRUE", StringComparison.OrdinalIgnoreCase),
            //                    specialMissionTitle = entry.SpeacialMissionTitle,
            //                    Description = entry.SpeacialMissionDescription,
            //                    SuccessDescription = entry.SpeacialMissionSuccessDescription,
            //                    rewardAmount = int.TryParse(entry.PunyaReward, out var reward) ? reward : 1000,
            //                    progressGroup = GetProgressGroup(entry.Mission)
            //                };

            //                Missions.Add(mission);

            //                if (!divinityMissionMap.ContainsKey(entry.Divinity))
            //                    divinityMissionMap[entry.Divinity] = new List<string>();

            //                divinityMissionMap[entry.Divinity].Add(missionId);
            //            }

            //            foreach (var pair in divinityMissionMap)
            //            {
            //                divinityMissionMapping.Add(new DivinityMissionData
            //                {
            //                    divinityLevel = pair.Key,
            //                    missionIds = pair.Value
            //                });
            //            }

            //            Debug.Log($"✅ Converted {Missions.Count} missions across {divinityMissionMapping.Count} divinity levels.");

            //#if UNITY_EDITOR
            //            EditorUtility.SetDirty(this);
            //#endif
        }

        private string GetProgressGroup(string missionName)
        {
            missionName = missionName.ToLower();

            if (missionName.Contains("serve") && missionName.Contains("devotee")) return "ServeDevotees_Progress";
            if (missionName.Contains("earn") && missionName.Contains("punya")) return "EarnPunya_Progress";

            return "DefaultProgressGroup";
        }

        public DivinityMissionData GetDivinityMissionData()
        {
            var gameData = SaveSystemHelper.GameData.Data;
            divinityMissionDictionary ??= divinityMissionMapping.ToDictionary(d => d.divinityLevel);
            return divinityMissionDictionary[gameData.divinityLevel];
        }

        [Button]
        public void PopuplateDivinityMissionData()
        {
            divinityMissionMapping = new List<DivinityMissionData>();
            List<int> missionCounts = new List<int> { 3, 6, 8, 10, 12, 10 };
            int startIndex = 0;

            for (int i = 0; i < missionCounts.Count; i++)
            {
                int missionCount = missionCounts[i];
                divinityMissionMapping.Add(new DivinityMissionData
                {
                    divinityLevel = i,
                    missionIds = AddMissionIds(ref startIndex, missionCount)
                });
            }
        }

        private List<string> AddMissionIds(ref int startIndex, int count)
        {
            List<string> missionIds = new List<string>();

            for (int i = 0; i < count && startIndex < Missions.Count; i++)
            {
                missionIds.Add(Missions[startIndex].Id);
                startIndex++;
            }

            return missionIds;
        }

        [Header("Search")]
        [JsonIgnore] public string missionName;

        [Button]
        public void FindMissionByName()
        {
            var mission = Missions.FirstOrDefault(m => m.Name.Equals(missionName, System.StringComparison.OrdinalIgnoreCase));

            if (mission != null)
            {
                Debug.Log($"Mission found: {mission.Name} - {mission.Description}");
            }
            else
            {
                Debug.Log($"Mission with Name '{missionName}' not found.");
            }
        }
        #endregion
    }

    [Serializable]
    public class MissionJsonEntry
    {
        public int Divinity;
        public int SlNo;
        public string Mission;
        public string Goal;
        public string SpecialMissions;
        public string SpeacialMissionTitle;
        public string SpeacialMissionDescription;
        public string SpeacialMissionSuccessDescription;
        public string PunyaReward;
        public string UnlockedFacilities;
    }


    [System.Serializable]
    public class DivinityMissionData
    {
        public int divinityLevel;
        public List<string> missionIds;
    }
}
