using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
#endif
using UnityEngine;

#if UNITY_EDITOR
public class EditorLogBuildReportExtractor : IPostprocessBuildWithReport
{
    public int callbackOrder => 999; // Run after other postprocessors

    // Menu item for manual extraction
    [MenuItem("Tools/Extract Build Report from Editor Log")]
    public static void ExtractBuildReportManually()
    {
        string editorLogPath = GetEditorLogPath();
        if (!File.Exists(editorLogPath))
        {
            Debug.LogError($"Editor log not found at: {editorLogPath}");
            return;
        }

        string reportContent = ExtractBuildReportFromLog(editorLogPath);
        if (!string.IsNullOrEmpty(reportContent))
        {
            SaveReportToFile(reportContent, "Manual");
            Debug.Log("Build report extracted successfully!");
        }
        else
        {
            Debug.LogWarning("No build report found in Editor log.");
        }
    }

    public void OnPostprocessBuild(BuildReport report)
    {
        // Wait a moment for the log to be written
        System.Threading.Thread.Sleep(500);

        string editorLogPath = GetEditorLogPath();
        if (!File.Exists(editorLogPath))
        {
            Debug.LogError($"Editor log not found at: {editorLogPath}");
            return;
        }

        try
        {
            string reportContent = ExtractBuildReportFromLog(editorLogPath);
            if (!string.IsNullOrEmpty(reportContent))
            {
                string platform = report.summary.platform.ToString();
                SaveReportToFile(reportContent, platform);
                Debug.Log("Build report extracted from Editor log successfully!");
            }
            else
            {
                Debug.LogWarning("No build report found in Editor log.");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to extract build report from Editor log: {e.Message}");
        }
    }

    public static string GetEditorLogPath()
    {
        string editorLogPath = "";

#if UNITY_EDITOR_WIN
        editorLogPath = System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData) 
                        + "\\Unity\\Editor\\Editor.log";
#elif UNITY_EDITOR_OSX
        editorLogPath = System.Environment.GetFolderPath(System.Environment.SpecialFolder.Personal)
                        + "/Library/Logs/Unity/Editor.log";
#elif UNITY_EDITOR_LINUX
        editorLogPath = System.Environment.GetFolderPath(System.Environment.SpecialFolder.Personal) 
                        + "/.config/unity3d/Editor.log";
#endif

        return editorLogPath;
    }

    public static string ExtractBuildReportFromLog(string logPath)
    {
        try
        {
            string[] lines = File.ReadAllLines(logPath);
            StringBuilder reportBuilder = new StringBuilder();
            bool inBuildReport = false;
            bool foundBuildReport = false;
            List<string> buildReportLines = new List<string>();

            // Common patterns that indicate build report sections
            string[] buildReportMarkers = {
                "Build Report",
                "Textures",
                "Meshes",
                "Animations",
                "Sounds",
                "Shaders",
                "Other Assets",
                "Levels",
                "Scripts",
                "Included DLLs",
                "File headers",
                "Total User Assets",
                "Complete build size",
                "Used Assets and files from the Resources folder",
                "System.Drawing.dll",
                "Mono dependencies included in the build",
                "Unloading"
            };

            // First, find the last occurrence of "Build Report" to get the most recent build
            int lastBuildReportIndex = -1;
            for (int i = lines.Length - 1; i >= 0; i--)
            {
                if (lines[i].Contains("Build Report"))
                {
                    lastBuildReportIndex = i;
                    break;
                }
            }

            if (lastBuildReportIndex == -1)
            {
                Debug.LogWarning("No 'Build Report' marker found in Editor log.");
                return "";
            }

            // Extract from the last build report
            bool collectingAssets = false;
            StringBuilder currentSection = new StringBuilder();
            string currentSectionName = "";

            reportBuilder.AppendLine("========================================");
            reportBuilder.AppendLine("    UNITY BUILD REPORT (FROM EDITOR LOG)");
            reportBuilder.AppendLine("========================================");
            reportBuilder.AppendLine();
            reportBuilder.AppendLine($"Extracted at: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            reportBuilder.AppendLine();

            for (int i = lastBuildReportIndex; i < lines.Length; i++)
            {
                string line = lines[i];

                // Stop at the next major Unity operation
                if (line.Contains("Refresh: detecting if any assets need to be imported") ||
                    line.Contains("Application.Quit") ||
                    line.Contains("Cleanup mono") ||
                    (line.Contains("Unloading") && line.Contains("Unused Serialized files")))
                {
                    break;
                }

                // Check if this is a build report section header
                bool isSectionHeader = false;
                foreach (var marker in buildReportMarkers)
                {
                    if (line.Contains(marker) && (line.Contains("kb") || line.Contains("mb") ||
                        line.Trim() == marker || line.EndsWith(":")))
                    {
                        isSectionHeader = true;
                        break;
                    }
                }

                if (isSectionHeader || line.Contains("Build Report"))
                {
                    // Save previous section if exists
                    if (!string.IsNullOrEmpty(currentSectionName))
                    {
                        reportBuilder.AppendLine(currentSectionName);
                        reportBuilder.AppendLine(new string('-', currentSectionName.Length));
                        reportBuilder.AppendLine(currentSection.ToString());
                        reportBuilder.AppendLine();
                    }

                    currentSection.Clear();
                    currentSectionName = line.Trim();
                    foundBuildReport = true;
                    collectingAssets = true;
                }
                else if (collectingAssets && !string.IsNullOrWhiteSpace(line))
                {
                    // Clean up the line
                    string cleanedLine = line.Trim();

                    // Skip Unity log prefixes
                    if (cleanedLine.StartsWith("[") && cleanedLine.Contains("]"))
                    {
                        int endBracket = cleanedLine.IndexOf(']');
                        if (endBracket < cleanedLine.Length - 1)
                        {
                            cleanedLine = cleanedLine.Substring(endBracket + 1).Trim();
                        }
                    }

                    // Add to current section if it looks like asset info
                    if (!string.IsNullOrWhiteSpace(cleanedLine) &&
                        (cleanedLine.Contains("kb") || cleanedLine.Contains("mb") ||
                         cleanedLine.Contains("%") || cleanedLine.Contains(".")))
                    {
                        currentSection.AppendLine(cleanedLine);
                    }
                }
            }

            // Don't forget the last section
            if (!string.IsNullOrEmpty(currentSectionName))
            {
                reportBuilder.AppendLine(currentSectionName);
                reportBuilder.AppendLine(new string('-', currentSectionName.Length));
                reportBuilder.AppendLine(currentSection.ToString());
            }

            if (!foundBuildReport)
            {
                return "";
            }

            // Add build timing information if available
            reportBuilder.AppendLine();
            reportBuilder.AppendLine("BUILD TIMING INFORMATION");
            reportBuilder.AppendLine("------------------------");

            // Search for build time info
            for (int i = lastBuildReportIndex - 50; i < lines.Length && i < lastBuildReportIndex + 100; i++)
            {
                if (i < 0) continue;

                string line = lines[i];
                if (line.Contains("Build completed with a result of") ||
                    line.Contains("Total time:") ||
                    line.Contains("Player build time:") ||
                    line.Contains("PostProcess time:"))
                {
                    reportBuilder.AppendLine(line.Trim());
                }
            }

            reportBuilder.AppendLine();
            reportBuilder.AppendLine("========================================");

            return reportBuilder.ToString();
        }
        catch (Exception e)
        {
            Debug.LogError($"Error reading Editor log: {e.Message}");
            return "";
        }
    }

    public static void SaveReportToFile(string content, string platform)
    {
        // Create Reports directory if it doesn't exist
        string reportsDir = Path.Combine(Application.dataPath, "..", "BuildReports");
        if (!Directory.Exists(reportsDir))
        {
            Directory.CreateDirectory(reportsDir);
        }

        // Generate filename with timestamp
        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string filename = $"EditorLogBuildReport_{platform}_{timestamp}.txt";
        string filepath = Path.Combine(reportsDir, filename);

        // Write report to file
        File.WriteAllText(filepath, content);

        Debug.Log($"Editor log build report saved to: {filepath}");

        // Also save as latest report for easy access
        string latestReportPath = Path.Combine(reportsDir, $"EditorLogBuildReport_{platform}_Latest.txt");
        File.WriteAllText(latestReportPath, content);

        // Open the folder in explorer/finder
        EditorUtility.RevealInFinder(filepath);
    }

}
#endif
