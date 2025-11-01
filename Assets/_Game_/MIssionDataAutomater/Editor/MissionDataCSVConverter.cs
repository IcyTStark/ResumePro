using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Nukebox.Games.MissionSystem.Data;
using Nukebox.Games.MissionSystem.Enum;
using Nukebox.Games.RemoteConfig;

namespace Nukebox.Games.EditorTools
{
    public class MissionDataCSVConverter : EditorWindow
    {
        private string csvFilePath = "";
        private MissionConfig missionConfig;
        private string statusMessage = "";
        private bool showLog = false;
        private Vector2 logScrollPosition;
        private List<string> logMessages = new List<string>();

        [MenuItem("Tools/Mission System/CSV Converter")]
        public static void ShowWindow()
        {
            GetWindow<MissionDataCSVConverter>("Mission CSV Converter");
        }

        private void OnGUI()
        {
            GUILayout.Label("Mission Data CSV Converter", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            // CSV File selection with browse button
            EditorGUILayout.LabelField("CSV File");
            EditorGUILayout.BeginHorizontal();

            // Display the selected file path
            string displayPath = string.IsNullOrEmpty(csvFilePath) ? "No file selected" : csvFilePath;
            EditorGUILayout.TextField(displayPath);

            // Browse button
            if (GUILayout.Button("Browse", GUILayout.Width(80)))
            {
                string selectedPath = EditorUtility.OpenFilePanel("Select CSV File", "", "csv");
                if (!string.IsNullOrEmpty(selectedPath))
                {
                    csvFilePath = selectedPath;
                }
            }

            // Clear button
            if (GUILayout.Button("Clear", GUILayout.Width(60)))
            {
                csvFilePath = "";
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();

            missionConfig = EditorGUILayout.ObjectField("Mission Config", missionConfig, typeof(MissionConfig), false) as MissionConfig;

            EditorGUILayout.Space();

            GUI.enabled = !string.IsNullOrEmpty(csvFilePath) && missionConfig != null && File.Exists(csvFilePath);

            if (GUILayout.Button("Convert CSV to Mission Config"))
            {
                ConvertCSVToMissionConfig();
            }

            GUI.enabled = true;

            EditorGUILayout.Space();

            // Show file info if a file is selected
            if (!string.IsNullOrEmpty(csvFilePath))
            {
                if (File.Exists(csvFilePath))
                {
                    FileInfo fileInfo = new FileInfo(csvFilePath);
                    EditorGUILayout.HelpBox($"File: {fileInfo.Name}\nSize: {fileInfo.Length} bytes\nLast Modified: {fileInfo.LastWriteTime}", MessageType.Info);
                }
                else
                {
                    EditorGUILayout.HelpBox("Selected file does not exist!", MessageType.Error);
                }
            }

            EditorGUILayout.Space();

            if (!string.IsNullOrEmpty(statusMessage))
            {
                EditorGUILayout.HelpBox(statusMessage, MessageType.Info);
            }

            showLog = EditorGUILayout.Foldout(showLog, "Log Messages");
            if (showLog && logMessages.Count > 0)
            {
                logScrollPosition = EditorGUILayout.BeginScrollView(logScrollPosition, GUILayout.Height(200));
                foreach (var message in logMessages)
                {
                    EditorGUILayout.LabelField(message);
                }
                EditorGUILayout.EndScrollView();
            }
        }

        private void ConvertCSVToMissionConfig()
        {
            if (string.IsNullOrEmpty(csvFilePath) || missionConfig == null)
            {
                statusMessage = "Please select a CSV file and assign Mission Config asset.";
                return;
            }

            if (!File.Exists(csvFilePath))
            {
                statusMessage = "Selected CSV file does not exist.";
                return;
            }

            logMessages.Clear();
            statusMessage = "Converting CSV data...";

            try
            {
                // Read the CSV file from the file system
                string csvContent = File.ReadAllText(csvFilePath);
                string[] lines = csvContent.Split('\n');

                // Skip header line
                bool headerProcessed = false;
                Dictionary<int, List<string>> divinityToMissionIds = new Dictionary<int, List<string>>();
                List<MissionData> missions = new List<MissionData>();
                int i = 0;

                foreach (string line in lines)
                {
                    i++;
                    if (!headerProcessed)
                    {
                        headerProcessed = true;
                        continue;
                    }
                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    string[] fields = ParseCSVLine(line);
                    if (fields.Length < 9)
                    {
                        LogMessage($"Warning: Line {i} has insufficient fields: {line}");
                        continue;
                    }

                    if (!int.TryParse(fields[0], out int divinityLevel))
                    {
                        LogMessage($"Warning: Line {i} - Invalid divinity level: {fields[0]}");
                        continue;
                    }

                    string id = fields[1].Trim();
                    string name = fields[2].Trim();

                    if (!int.TryParse(fields[3], out int targetValue))
                    {
                        LogMessage($"Warning: Line {i} - Invalid target value: {fields[3]}");
                        targetValue = 0;
                    }

                    bool isSpecialMission = fields[4].Trim().ToLower() == "true";
                    string description = fields[5].Trim();
                    string successDescription = fields[6].Trim();

                    if (!int.TryParse(fields[7], out int rewardAmount))
                    {
                        LogMessage($"Warning: Line {i} - Invalid reward amount: {fields[7]}");
                        rewardAmount = 0;
                    }

                    // Create mission data
                    MissionData mission = new MissionData
                    {
                        Id = id,
                        Name = name,
                        TargetValue = targetValue.ToString(),
                        isMissionSpecial = isSpecialMission,
                        SpecialMissionTitle = isSpecialMission ? (fields.Length > 8 ? fields[8] : "") : "",
                        Description = description,
                        SuccessDescription = successDescription,
                        rewardAmount = rewardAmount,
                        Type = MissionDataType.Int, // Default value, update if you have type info in CSV
                        titleLocalizationKey =  (fields.Length > 8 ? fields[8] : ""),
                        facilityType = fields.Length > 10 ? fields[10].Trim() : "",
                        facilityInstance = GetData(fields)
                    };

                    LogMessage($"Processing mission: {id} - {name}");

                    missions.Add(mission);

                    // Add to divinity mapping
                    if (!divinityToMissionIds.ContainsKey(divinityLevel))
                    {
                        divinityToMissionIds[divinityLevel] = new List<string>();
                    }

                    divinityToMissionIds[divinityLevel].Add(id);
                }

                // Update mission config
                Undo.RecordObject(missionConfig, "Update Mission Config from CSV");

                // Update missions
                missionConfig.Missions = missions;

                // Update divinity mission mapping
                missionConfig.divinityMissionMapping = new List<DivinityMissionData>();

                foreach (var kvp in divinityToMissionIds.OrderBy(k => k.Key))
                {
                    missionConfig.divinityMissionMapping.Add(new DivinityMissionData
                    {
                        divinityLevel = kvp.Key,
                        missionIds = kvp.Value
                    });
                }

                EditorUtility.SetDirty(missionConfig);
                AssetDatabase.SaveAssets();

                statusMessage = $"Conversion complete! Processed {missions.Count} missions across {divinityToMissionIds.Count} divinity levels.";
                LogMessage(statusMessage);
            }
            catch (System.Exception ex)
            {
                statusMessage = "Error during conversion: " + ex.Message;
                LogMessage(statusMessage);
                LogMessage(ex.StackTrace);
            }
        }

        private static int GetData(string[] fields)
        {
            if (fields.Length > 11)
            {
                return int.TryParse(fields[11], out int result) ? result : -1;
            }
            return -1;
        }

        private string[] ParseCSVLine(string line)
        {
            List<string> result = new List<string>();
            bool inQuotes = false;
            string field = "";

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (c == ',' && !inQuotes)
                {
                    result.Add(field);
                    field = "";
                }
                else
                {
                    field += c;
                }
            }

            result.Add(field); // Add the last field
            return result.ToArray();
        }

        private void LogMessage(string message)
        {
            logMessages.Add(message);
            Debug.Log(message);
        }
    }
}