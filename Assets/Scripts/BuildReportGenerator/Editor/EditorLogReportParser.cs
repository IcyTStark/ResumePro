using System;
using System.IO;
using UnityEditor;
using UnityEngine;
// Utility class to parse and display build reports
public class EditorLogReportParser : EditorWindow
{
    private Vector2 scrollPosition;
    private string reportContent = "";
    private string editorLogContent = "";
    private bool showRawLog = false;

    [MenuItem("Tools/Editor Log Build Report Parser")]
    public static void ShowWindow()
    {
        var window = GetWindow<EditorLogReportParser>("Editor Log Parser");
        window.minSize = new Vector2(600, 400);
    }

    private void OnEnable()
    {
        LoadEditorLog();
    }

    private void LoadEditorLog()
    {
        string logPath = EditorLogBuildReportExtractor.GetEditorLogPath();
        if (File.Exists(logPath))
        {
            try
            {
                editorLogContent = File.ReadAllText(logPath);
                ExtractReport();
            }
            catch (Exception e)
            {
                reportContent = $"Error loading Editor log: {e.Message}";
            }
        }
        else
        {
            reportContent = $"Editor log not found at: {logPath}";
        }
    }

    private void ExtractReport()
    {
        reportContent = EditorLogBuildReportExtractor.ExtractBuildReportFromLog(
            EditorLogBuildReportExtractor.GetEditorLogPath());

        if (string.IsNullOrEmpty(reportContent))
        {
            reportContent = "No build report found in Editor log. Try building your project first.";
        }
    }

    private void OnGUI()
    {
        EditorGUILayout.BeginVertical();

        // Toolbar
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

        if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(60)))
        {
            LoadEditorLog();
        }

        if (GUILayout.Button("Extract Report", EditorStyles.toolbarButton, GUILayout.Width(100)))
        {
            ExtractReport();
        }

        if (GUILayout.Button("Save Report", EditorStyles.toolbarButton, GUILayout.Width(80)))
        {
            if (!string.IsNullOrEmpty(reportContent))
            {
                EditorLogBuildReportExtractor.SaveReportToFile(reportContent, "Manual");
            }
        }

        GUILayout.FlexibleSpace();

        showRawLog = GUILayout.Toggle(showRawLog, "Show Raw Log", EditorStyles.toolbarButton);

        EditorGUILayout.EndHorizontal();

        // Content
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        GUIStyle textStyle = new GUIStyle(EditorStyles.label);
        textStyle.wordWrap = true;
        textStyle.richText = true;

        string displayContent = showRawLog ? editorLogContent : reportContent;
        EditorGUILayout.TextArea(displayContent, textStyle, GUILayout.ExpandHeight(true));

        EditorGUILayout.EndScrollView();

        EditorGUILayout.EndVertical();
    }
}