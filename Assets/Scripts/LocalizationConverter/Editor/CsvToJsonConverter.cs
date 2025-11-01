using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Text;
using System;

public class CsvToJsonConverter : EditorWindow
{
    private string csvFilePath = "";
    private string englishOutputPath = "Assets/_Game_/Resources/ConfigJson/Localization/lang_en.json";
    private string hindiOutputPath = "Assets/_Game_/Resources/ConfigJson/Localization/lang_hi.json";
    private bool showAdvancedOptions = false;
    private string status = "";
    private bool isSuccess = false;

    [MenuItem("Tools/Localisation/CSV to JSON Dictionary Converter (Improved)")]
    public static void ShowWindow()
    {
        GetWindow(typeof(CsvToJsonConverter), false, "CSV to JSON Converter");
    }

    void OnGUI()
    {
        GUILayout.Label("CSV to JSON Dictionary Converter", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        GUILayout.Label("1. Select the CSV file to convert", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("CSV File Path:", csvFilePath, EditorStyles.wordWrappedLabel);
        if (GUILayout.Button("Browse...", GUILayout.Width(80)))
        {
            string path = EditorUtility.OpenFilePanel("Select CSV File", "", "csv");
            if (!string.IsNullOrEmpty(path))
            {
                csvFilePath = path;
            }
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();
        GUILayout.Label("2. Set output locations", EditorStyles.boldLabel);

        // English output path
        EditorGUILayout.BeginHorizontal();
        englishOutputPath = EditorGUILayout.TextField("English Output Path", englishOutputPath);
        if (GUILayout.Button("Browse", GUILayout.Width(80)))
        {
            string path = EditorUtility.SaveFilePanel("Save English JSON File", "Assets", "EnglishLoca", "json");
            if (!string.IsNullOrEmpty(path))
            {
                // Convert to project-relative path if possible
                if (path.StartsWith(Application.dataPath))
                {
                    path = "Assets" + path.Substring(Application.dataPath.Length);
                }
                englishOutputPath = path;
            }
        }
        EditorGUILayout.EndHorizontal();

        // Hindi output path
        EditorGUILayout.BeginHorizontal();
        hindiOutputPath = EditorGUILayout.TextField("Hindi Output Path", hindiOutputPath);
        if (GUILayout.Button("Browse", GUILayout.Width(80)))
        {
            string path = EditorUtility.SaveFilePanel("Save Hindi JSON File", "Assets", "HindiLoca", "json");
            if (!string.IsNullOrEmpty(path))
            {
                // Convert to project-relative path if possible
                if (path.StartsWith(Application.dataPath))
                {
                    path = "Assets" + path.Substring(Application.dataPath.Length);
                }
                hindiOutputPath = path;
            }
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();

        showAdvancedOptions = EditorGUILayout.Foldout(showAdvancedOptions, "Advanced Options");
        if (showAdvancedOptions)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.HelpBox("The converter expects the CSV to have 'Key' in first column, 'English' in second column, and 'Hindi' in third column.", MessageType.Info);
            EditorGUI.indentLevel--;
        }

        EditorGUILayout.Space();

        // Process button
        EditorGUI.BeginDisabledGroup(string.IsNullOrEmpty(csvFilePath) || !File.Exists(csvFilePath));
        if (GUILayout.Button("Convert CSV to JSON Files", GUILayout.Height(30)))
        {
            ConvertCsvToJsonFiles();
        }
        EditorGUI.EndDisabledGroup();

        EditorGUILayout.Space();

        // Status display
        if (!string.IsNullOrEmpty(status))
        {
            EditorGUILayout.HelpBox(status, isSuccess ? MessageType.Info : MessageType.Error);
        }
    }

    private void ConvertCsvToJsonFiles()
    {
        if (string.IsNullOrEmpty(csvFilePath) || !File.Exists(csvFilePath))
        {
            status = "Error: No valid CSV file selected.";
            isSuccess = false;
            return;
        }

        List<KeyValuePair<string, string>> englishEntries = new List<KeyValuePair<string, string>>();
        List<KeyValuePair<string, string>> hindiEntries = new List<KeyValuePair<string, string>>();

        try
        {
            // Read all lines from the CSV
            string csvContent = File.ReadAllText(csvFilePath);
            string[] lines = csvContent.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);

            if (lines.Length <= 1)
            {
                status = "Error: The CSV file is empty or only contains a header row.";
                isSuccess = false;
                return;
            }

            // Parse header (first line)
            string[] headers = ParseCsvLine(lines[0]);
            Debug.Log($"Headers detected: {string.Join(", ", headers)}");

            // Verify the file structure (should have Key, English, and Hindi columns)
            if (headers.Length < 3)
            {
                status = "Error: The CSV file does not have the expected structure (Key, English, Hindi).";
                isSuccess = false;
                return;
            }

            // Verify column headers
            int keyIndex = FindColumnIndex(headers, "Key");
            int englishIndex = FindColumnIndex(headers, "English");
            int hindiIndex = FindColumnIndex(headers, "Hindi");

            if (keyIndex == -1 || englishIndex == -1 || hindiIndex == -1)
            {
                status = "Error: The CSV file does not contain the required columns (Key, English, Hindi).";
                isSuccess = false;
                return;
            }

            // Process data rows
            HashSet<string> usedKeys = new HashSet<string>();
            for (int i = 1; i < lines.Length; i++)
            {
                string[] fields = ParseCsvLine(lines[i]);
                if (fields.Length > Math.Max(Math.Max(keyIndex, englishIndex), hindiIndex))
                {
                    string key = fields[keyIndex];
                    string englishValue = fields[englishIndex];
                    string hindiValue = fields[hindiIndex];

                    // Add to collections if key is not empty and not already in the dictionaries
                    if (!string.IsNullOrEmpty(key))
                    {
                        if (!usedKeys.Contains(key))
                        {
                            usedKeys.Add(key);
                            englishEntries.Add(new KeyValuePair<string, string>(key, englishValue));
                            hindiEntries.Add(new KeyValuePair<string, string>(key, hindiValue));
                        }
                        else
                        {
                            Debug.LogWarning($"Duplicate key found: '{key}' at row {i + 1}. Skipping.");
                        }
                    }
                }
                else
                {
                    Debug.LogWarning($"Row {i + 1} has fewer columns than needed. Skipping.");
                }
            }

            // Create and save English JSON file
            CreateJsonFile(englishEntries, englishOutputPath, "English");

            // Create and save Hindi JSON file
            CreateJsonFile(hindiEntries, hindiOutputPath, "Hindi");

            status = $"Success! Converted {englishEntries.Count} entries to JSON files.\n" +
                    $"English file saved to: {englishOutputPath}\n" +
                    $"Hindi file saved to: {hindiOutputPath}";
            isSuccess = true;

            Debug.Log($"Successfully converted CSV to JSON files.");
            Debug.Log($"Total entries: {englishEntries.Count}");
        }
        catch (System.Exception ex)
        {
            status = $"Error: {ex.Message}";
            isSuccess = false;
            Debug.LogError($"Error: {ex.Message}\n{ex.StackTrace}");
        }
    }

    private void CreateJsonFile(List<KeyValuePair<string, string>> entries, string filePath, string languageName)
    {
        // Create JSON in the requested format
        StringBuilder jsonBuilder = new StringBuilder();
        jsonBuilder.AppendLine("[");

        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            // Escape quotes and backslashes in the value
            string escapedValue = entry.Value
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\n", "\\n")
                .Replace("\r", "\\r")
                .Replace("\t", "\\t");

            // Format: { "key": "keyValue", "value": "textValue" }
            jsonBuilder.Append("  { \"key\": \"")
                      .Append(entry.Key)
                      .Append("\", \"value\": \"")
                      .Append(escapedValue)
                      .Append("\" }");

            // Add comma if not the last entry
            if (i < entries.Count - 1)
            {
                jsonBuilder.Append(",");
            }

            jsonBuilder.AppendLine();
        }

        jsonBuilder.AppendLine("]");

        // Create directory if it doesn't exist
        string directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        // Write the JSON to the selected file
        File.WriteAllText(filePath, jsonBuilder.ToString());

        // Refresh AssetDatabase if file was saved in Assets folder
        if (filePath.StartsWith("Assets/"))
        {
            AssetDatabase.Refresh();
        }

        Debug.Log($"Successfully saved {languageName} JSON file to {filePath}");
    }

    // Helper method to find column index by name (case-insensitive)
    private int FindColumnIndex(string[] headers, string columnName)
    {
        for (int i = 0; i < headers.Length; i++)
        {
            if (string.Equals(headers[i], columnName, System.StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }
        return -1;
    }

    // Helper method to parse CSV lines properly (handles quoted values)
    private string[] ParseCsvLine(string line)
    {
        List<string> result = new List<string>();

        // This regex pattern matches either quoted fields (with possible commas inside)
        // or non-quoted fields (anything until a comma or end of line)
        Regex csvParser = new Regex(",(?=(?:[^\"]*\"[^\"]*\")*(?![^\"]*\"))");

        string[] fields = csvParser.Split(line);
        foreach (string field in fields)
        {
            // Remove surrounding quotes and replace double quotes with single quotes
            string cleanedField = field.Trim();
            if (cleanedField.StartsWith("\"") && cleanedField.EndsWith("\""))
            {
                cleanedField = cleanedField.Substring(1, cleanedField.Length - 2);
            }

            // Replace escaped quotes
            cleanedField = cleanedField.Replace("\"\"", "\"");

            result.Add(cleanedField);
        }

        return result.ToArray();
    }
}