using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using System.Linq;

public class BuildModeSwitcher : EditorWindow
{
    private const string SANDBOX_DEFINE = "SANDBOX_BUILD";
    private const string PREF_KEY = "BuildModeSwitcher_Mode";

    public enum BuildMode
    {
        Production,
        Sandbox
    }

    private BuildMode currentMode;
    private BuildMode previousMode;

    [MenuItem("Tools/Build Mode Switcher")]
    public static void ShowWindow()
    {
        BuildModeSwitcher window = GetWindow<BuildModeSwitcher>("Build Mode Switcher");
        window.minSize = new Vector2(300, 150);
        window.maxSize = new Vector2(300, 150);
    }

    // Quick menu items for fast switching
    [MenuItem("Tools/Quick Switch/Set Production Mode")]
    public static void SetProductionMode()
    {
        SetBuildMode(BuildMode.Production);
    }

    [MenuItem("Tools/Quick Switch/Set Sandbox Mode")]
    public static void SetSandboxMode()
    {
        SetBuildMode(BuildMode.Sandbox);
    }

    private void OnEnable()
    {
        // Load saved mode preference
        int savedMode = EditorPrefs.GetInt(PREF_KEY, (int)BuildMode.Production);
        currentMode = (BuildMode)savedMode;
        previousMode = currentMode;

        // Ensure the defines match the saved mode
        ApplyDefines(currentMode);
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(10);

        EditorGUILayout.LabelField("Build Mode Configuration", EditorStyles.boldLabel);
        EditorGUILayout.Space(5);

        // Current mode display
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Current Mode:", GUILayout.Width(100));

        Color originalColor = GUI.color;
        GUI.color = currentMode == BuildMode.Sandbox ? Color.yellow : Color.green;
        EditorGUILayout.LabelField(currentMode.ToString(), EditorStyles.boldLabel);
        GUI.color = originalColor;
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(10);

        // Mode selection
        EditorGUILayout.LabelField("Select Mode:", EditorStyles.label);

        BuildMode newMode = (BuildMode)EditorGUILayout.EnumPopup(currentMode);

        if (newMode != currentMode)
        {
            previousMode = currentMode;
            currentMode = newMode;
            SetBuildMode(currentMode);
        }

        EditorGUILayout.Space(10);

        // Current defines display
        EditorGUILayout.LabelField("Current Defines:", EditorStyles.label);
        string currentDefines = GetCurrentDefines();

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        if (string.IsNullOrEmpty(currentDefines))
        {
            EditorGUILayout.LabelField("No custom defines set", EditorStyles.miniLabel);
        }
        else
        {
            EditorGUILayout.SelectableLabel(currentDefines, EditorStyles.miniLabel, GUILayout.Height(20));
        }
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(5);

        // Action buttons
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Refresh Defines"))
        {
            ApplyDefines(currentMode);
        }

        if (GUILayout.Button("Reset to Production"))
        {
            currentMode = BuildMode.Production;
            SetBuildMode(currentMode);
        }
        EditorGUILayout.EndHorizontal();
    }

    private static void SetBuildMode(BuildMode mode)
    {
        // Save preference
        EditorPrefs.SetInt(PREF_KEY, (int)mode);

        // Apply defines
        ApplyDefines(mode);

        // Log the change
        Debug.Log($"Build mode switched to: {mode}");

        // Refresh the window if it's open
        BuildModeSwitcher window = GetWindow<BuildModeSwitcher>(null, false);
        if (window != null)
        {
            window.currentMode = mode;
            window.Repaint();
        }
    }

    private static void ApplyDefines(BuildMode mode)
    {
        // Get current build target
        NamedBuildTarget namedBuildTarget = NamedBuildTarget.FromBuildTargetGroup(EditorUserBuildSettings.selectedBuildTargetGroup);

        // Get current defines
        string currentDefines = PlayerSettings.GetScriptingDefineSymbols(namedBuildTarget);

        // Convert to list for easier manipulation
        var definesList = currentDefines.Split(';').Where(d => !string.IsNullOrWhiteSpace(d)).ToList();

        // Remove sandbox define if it exists
        definesList.RemoveAll(d => d.Equals(SANDBOX_DEFINE));

        // Add sandbox define if in sandbox mode
        if (mode == BuildMode.Sandbox)
        {
            definesList.Add(SANDBOX_DEFINE);
        }

        // Apply the new defines
        string newDefines = string.Join(";", definesList);
        PlayerSettings.SetScriptingDefineSymbols(namedBuildTarget, newDefines);

        // Force recompilation
        AssetDatabase.Refresh();

        Debug.Log($"Scripting defines updated for {mode} mode. Current defines: {newDefines}");
    }

    private string GetCurrentDefines()
    {
        NamedBuildTarget namedBuildTarget = NamedBuildTarget.FromBuildTargetGroup(EditorUserBuildSettings.selectedBuildTargetGroup);
        return PlayerSettings.GetScriptingDefineSymbols(namedBuildTarget);
    }

    // Validation for menu items
    [MenuItem("Tools/Quick Switch/Set Production Mode", true)]
    [MenuItem("Tools/Quick Switch/Set Sandbox Mode", true)]
    public static bool ValidateQuickSwitch()
    {
        return !EditorApplication.isCompiling && !EditorApplication.isPlaying;
    }
}