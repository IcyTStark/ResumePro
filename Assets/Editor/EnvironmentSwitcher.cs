using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
using UnityEditor.Build;
using PlayFab;
using System.Collections.Generic;

namespace Nukebox.Games.Editor
{
    public class EnvironmentSwitcher : EditorWindow
    {
        private enum Environment
        {
            Sandbox,
            Production
        }

        private Environment selectedEnvironment = Environment.Sandbox;
        private const string SANDBOX_DEFINE = "SANDBOX_BUILD";

        // Configurable scripting defines for sandbox environment
        private List<string> sandboxScriptingDefines = new List<string>
        {
            "SANDBOX_BUILD",
            "DEBUG_MODE",
            "DEVELOPMENT_BUILD"
        };

        // Scroll position for the scripting defines list
        private Vector2 scriptingDefinesScrollPos;

        // Firebase Paths
        private const string SANDBOX_CONFIG_PATH = "Assets/Editor/Firebase/google-services-sandbox.json";
        private const string PRODUCTION_CONFIG_PATH = "Assets/Editor/Firebase/google-services-production.json";
        private const string TARGET_CONFIG_PATH = "Assets/google-services.json";

        // Desktop Firebase Paths
        private const string SANDBOX_DESKTOP_CONFIG_PATH = "Assets/Editor/Firebase/google-services-desktop-sandbox.json";
        private const string PRODUCTION_DESKTOP_CONFIG_PATH = "Assets/Editor/Firebase/google-services-desktop-production.json";
        private const string TARGET_DESKTOP_CONFIG_PATH = "Assets/google-services-desktop.json";

        // StreamingAssets paths (for runtime access)
        private const string STREAMING_ASSETS_CONFIG_PATH = "Assets/StreamingAssets/google-services.json";
        private const string STREAMING_ASSETS_DESKTOP_CONFIG_PATH = "Assets/StreamingAssets/google-services-desktop.json";

        // PlayFab Settings Path
        private const string PLAYFAB_SHARED_SETTINGS_PATH = "Assets/PlayFabSDK/Shared/Public/Resources/PlayFabSharedSettings.asset";
        private const string PLAYFAB_ENV_SETTINGS_PATH = "Assets/Editor/Settings/PlayFabEnvironmentSettings.asset";

        private PlayFabEnvironmentSettings playFabEnvSettings;

        [MenuItem("Tools/Environment Switcher")]
        public static void ShowWindow()
        {
            EnvironmentSwitcher window = GetWindow<EnvironmentSwitcher>("Environment Switcher");
            window.minSize = new Vector2(450, 500);
        }

        private void OnEnable()
        {
            LoadPlayFabEnvironmentSettings();
            DetectCurrentEnvironment();
            LoadScriptingDefinesSettings();
        }

        private void OnGUI()
        {
            GUILayout.Label("Environment Switcher", EditorStyles.boldLabel);
            GUILayout.Space(10);

            // Environment Selection
            EditorGUILayout.BeginVertical("box");
            GUILayout.Label("Environment Selection:", EditorStyles.boldLabel);

            Environment newEnvironment = (Environment)EditorGUILayout.EnumPopup("Target Environment:", selectedEnvironment);

            if (newEnvironment != selectedEnvironment)
            {
                selectedEnvironment = newEnvironment;
            }

            GUILayout.Space(5);

            if (GUILayout.Button("Apply Environment", GUILayout.Height(30)))
            {
                ApplyEnvironment();
            }

            EditorGUILayout.EndVertical();

            GUILayout.Space(15);

            // Scripting Defines Configuration
            DrawScriptingDefinesConfiguration();

            GUILayout.Space(10);

            // Current Status
            DrawCurrentStatus();

            GUILayout.Space(10);

            // PlayFab Settings
            DrawPlayFabSettings();

            GUILayout.Space(10);

            // Helper buttons
            DrawHelperButtons();
        }

        private void DrawScriptingDefinesConfiguration()
        {
            EditorGUILayout.BeginVertical("box");
            GUILayout.Label("Sandbox Scripting Defines Configuration:", EditorStyles.boldLabel);

            EditorGUILayout.HelpBox("These scripting defines will be ADDED when switching to Sandbox and REMOVED when switching to Production.", MessageType.Info);

            scriptingDefinesScrollPos = EditorGUILayout.BeginScrollView(scriptingDefinesScrollPos, GUILayout.Height(120));

            for (int i = 0; i < sandboxScriptingDefines.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();

                sandboxScriptingDefines[i] = EditorGUILayout.TextField($"Define {i + 1}:", sandboxScriptingDefines[i]);

                GUI.color = Color.red;
                if (GUILayout.Button("×", GUILayout.Width(25)))
                {
                    sandboxScriptingDefines.RemoveAt(i);
                    SaveScriptingDefinesSettings();
                    return;
                }
                GUI.color = Color.white;

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();

            EditorGUILayout.BeginHorizontal();

            GUI.color = Color.green;
            if (GUILayout.Button("+ Add New Define"))
            {
                sandboxScriptingDefines.Add("NEW_DEFINE");
                SaveScriptingDefinesSettings();
            }
            GUI.color = Color.white;

            if (GUILayout.Button("Save Defines"))
            {
                SaveScriptingDefinesSettings();
                EditorUtility.DisplayDialog("Saved", "Scripting defines configuration saved!", "OK");
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawCurrentStatus()
        {
            EditorGUILayout.BeginVertical("box");
            GUILayout.Label("Current Status:", EditorStyles.boldLabel);

            // PlayFab Status
            string currentTitleId = GetCurrentPlayFabTitleId();
            string currentEnvironment = DetectEnvironmentFromTitleId(currentTitleId);

            EditorGUILayout.LabelField("PlayFab Title ID:", currentTitleId);

            Color originalColor = GUI.color;
            if (currentEnvironment == "Sandbox")
                GUI.color = Color.cyan;
            else if (currentEnvironment == "Production")
                GUI.color = Color.red;
            else
                GUI.color = Color.yellow;

            EditorGUILayout.LabelField("PlayFab Environment:", currentEnvironment);
            GUI.color = originalColor;

            // Build Mode Status with detailed defines
            string currentDefines = GetCurrentDefines();
            var currentDefinesList = currentDefines.Split(';').Where(d => !string.IsNullOrWhiteSpace(d)).ToList();

            EditorGUILayout.LabelField("Current Scripting Defines:");
            if (currentDefinesList.Count == 0)
            {
                EditorGUILayout.LabelField("  None", EditorStyles.miniLabel);
            }
            else
            {
                foreach (var define in currentDefinesList)
                {
                    Color defineColor = sandboxScriptingDefines.Contains(define) ? Color.cyan : Color.white;
                    GUI.color = defineColor;
                    EditorGUILayout.LabelField($"  • {define}", EditorStyles.miniLabel);
                    GUI.color = Color.white;
                }
            }

            // Firebase status
            string firebaseStatus = GetFirebaseStatus();
            EditorGUILayout.LabelField("Firebase Config:", firebaseStatus);

            string firebaseDesktopStatus = GetFirebaseDesktopStatus();
            EditorGUILayout.LabelField("Firebase Desktop Config:", firebaseDesktopStatus);

            EditorGUILayout.EndVertical();
        }

        private void DrawPlayFabSettings()
        {
            EditorGUILayout.BeginVertical("box");
            GUILayout.Label("PlayFab Configuration:", EditorStyles.boldLabel);

            if (playFabEnvSettings == null)
            {
                EditorGUILayout.HelpBox("PlayFab environment settings not found. Click 'Create PlayFab Settings' below.", MessageType.Warning);
            }
            else
            {
                if (GUILayout.Button("Open PlayFab Environment Settings"))
                {
                    Selection.activeObject = playFabEnvSettings;
                    EditorGUIUtility.PingObject(playFabEnvSettings);
                }
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawHelperButtons()
        {
            EditorGUILayout.BeginVertical("box");
            GUILayout.Label("Helper Actions:", EditorStyles.boldLabel);

            if (playFabEnvSettings == null)
            {
                if (GUILayout.Button("Create PlayFab Settings"))
                {
                    CreatePlayFabEnvironmentSettings();
                }
            }

            if (GUILayout.Button("Setup Firebase Folders"))
            {
                SetupFirebaseFolders();
            }

            if (GUILayout.Button("Validate All Configurations"))
            {
                ValidateConfigurations();
            }

            EditorGUILayout.BeginHorizontal();

            GUI.color = Color.yellow;
            if (GUILayout.Button("Reset to Default Defines"))
            {
                ResetToDefaultDefines();
            }
            GUI.color = Color.white;

            if (GUILayout.Button("Show Current Defines"))
            {
                ShowCurrentDefinesDialog();
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void ApplyEnvironment()
        {
            if (playFabEnvSettings == null)
            {
                EditorUtility.DisplayDialog("Error", "PlayFab environment settings not found. Please create PlayFab settings first.", "OK");
                return;
            }

            // Apply Firebase configs (both regular and desktop)
            SwitchFirebaseConfig();

            // Apply PlayFab settings
            ApplyPlayFabSettings();

            // Apply scripting defines
            ApplyScriptingDefines();

            string envName = selectedEnvironment == Environment.Sandbox ? "Sandbox" : "Production";
            Debug.Log($"Applied {envName} environment");

            EditorUtility.DisplayDialog("Environment Applied", $"Switched to {envName} environment\n\nAll Firebase configs, PlayFab settings, and scripting defines updated.", "OK");
        }

        private void SwitchFirebaseConfig()
        {
            bool success = true;

            // Switch regular Firebase config
            success &= SwitchSingleFirebaseConfig(
                selectedEnvironment == Environment.Sandbox ? SANDBOX_CONFIG_PATH : PRODUCTION_CONFIG_PATH,
                TARGET_CONFIG_PATH,
                "Firebase config"
            );

            // Switch desktop Firebase config
            success &= SwitchSingleFirebaseConfig(
                selectedEnvironment == Environment.Sandbox ? SANDBOX_DESKTOP_CONFIG_PATH : PRODUCTION_DESKTOP_CONFIG_PATH,
                TARGET_DESKTOP_CONFIG_PATH,
                "Firebase desktop config"
            );

            // Also update StreamingAssets if the folder exists
            if (Directory.Exists("Assets/StreamingAssets"))
            {
                SwitchSingleFirebaseConfig(
                    selectedEnvironment == Environment.Sandbox ? SANDBOX_CONFIG_PATH : PRODUCTION_CONFIG_PATH,
                    STREAMING_ASSETS_CONFIG_PATH,
                    "StreamingAssets Firebase config"
                );

                SwitchSingleFirebaseConfig(
                    selectedEnvironment == Environment.Sandbox ? SANDBOX_DESKTOP_CONFIG_PATH : PRODUCTION_DESKTOP_CONFIG_PATH,
                    STREAMING_ASSETS_DESKTOP_CONFIG_PATH,
                    "StreamingAssets Firebase desktop config"
                );
            }

            if (success)
            {
                AssetDatabase.Refresh();
                Debug.Log($"Successfully switched all Firebase configs to {selectedEnvironment}");
            }
        }

        private bool SwitchSingleFirebaseConfig(string sourcePath, string targetPath, string configName)
        {
            if (!File.Exists(sourcePath))
            {
                Debug.LogWarning($"{configName} source not found: {sourcePath}");
                return false;
            }

            try
            {
                // Ensure target directory exists
                string targetDirectory = Path.GetDirectoryName(targetPath);
                if (!Directory.Exists(targetDirectory))
                {
                    Directory.CreateDirectory(targetDirectory);
                }

                File.Copy(sourcePath, targetPath, true);
                Debug.Log($"✓ Updated {configName}: {Path.GetFileName(targetPath)}");
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"✗ Failed to update {configName}: {e.Message}");
                return false;
            }
        }

        private void ApplyPlayFabSettings()
        {
            var config = selectedEnvironment == Environment.Sandbox ? playFabEnvSettings.sandbox : playFabEnvSettings.production;

            PlayFabSettings.TitleId = config.titleId;
            PlayFabSettings.DeveloperSecretKey = config.secretKey;

            Debug.Log($"Applied PlayFab settings for {selectedEnvironment} - Title ID: {config.titleId}");
        }

        private void ApplyScriptingDefines()
        {
            NamedBuildTarget buildTarget = NamedBuildTarget.FromBuildTargetGroup(EditorUserBuildSettings.selectedBuildTargetGroup);
            string currentDefines = PlayerSettings.GetScriptingDefineSymbols(buildTarget);

            var definesList = currentDefines.Split(';').Where(d => !string.IsNullOrWhiteSpace(d)).ToList();

            // Remove all sandbox-specific defines first
            foreach (string sandboxDefine in sandboxScriptingDefines)
            {
                definesList.RemoveAll(d => d.Equals(sandboxDefine, System.StringComparison.OrdinalIgnoreCase));
            }

            // Add sandbox defines if switching to sandbox
            if (selectedEnvironment == Environment.Sandbox)
            {
                foreach (string sandboxDefine in sandboxScriptingDefines)
                {
                    if (!string.IsNullOrWhiteSpace(sandboxDefine) && !definesList.Contains(sandboxDefine))
                    {
                        definesList.Add(sandboxDefine);
                    }
                }
            }

            string newDefines = string.Join(";", definesList.Where(d => !string.IsNullOrWhiteSpace(d)));
            PlayerSettings.SetScriptingDefineSymbols(buildTarget, newDefines);
            AssetDatabase.Refresh();

            string addedDefines = selectedEnvironment == Environment.Sandbox ?
                string.Join(", ", sandboxScriptingDefines.Where(d => !string.IsNullOrWhiteSpace(d))) :
                "None";
            string removedDefines = selectedEnvironment == Environment.Production ?
                string.Join(", ", sandboxScriptingDefines.Where(d => !string.IsNullOrWhiteSpace(d))) :
                "None";

            Debug.Log($"Updated scripting defines for {selectedEnvironment}:");
            Debug.Log($"  Added: {addedDefines}");
            Debug.Log($"  Removed: {removedDefines}");
        }

        private void ValidateConfigurations()
        {
            string report = "Configuration Validation Report:\n\n";

            // Check Firebase configs
            report += "Firebase Configurations:\n";
            report += CheckFileExists(SANDBOX_CONFIG_PATH, "✓ Sandbox config") + "\n";
            report += CheckFileExists(PRODUCTION_CONFIG_PATH, "✓ Production config") + "\n";
            report += CheckFileExists(SANDBOX_DESKTOP_CONFIG_PATH, "✓ Sandbox desktop config") + "\n";
            report += CheckFileExists(PRODUCTION_DESKTOP_CONFIG_PATH, "✓ Production desktop config") + "\n";

            report += "\nTarget Files:\n";
            report += CheckFileExists(TARGET_CONFIG_PATH, "✓ google-services.json") + "\n";
            report += CheckFileExists(TARGET_DESKTOP_CONFIG_PATH, "✓ google-services-desktop.json") + "\n";

            // Check PlayFab settings
            report += "\nPlayFab Settings:\n";
            if (playFabEnvSettings != null)
            {
                report += "✓ PlayFab environment settings found\n";
                report += $"  Sandbox Title ID: {playFabEnvSettings.sandbox.titleId}\n";
                report += $"  Production Title ID: {playFabEnvSettings.production.titleId}\n";
            }
            else
            {
                report += "✗ PlayFab environment settings missing\n";
            }

            // Check scripting defines
            report += "\nScripting Defines Configuration:\n";
            report += $"✓ {sandboxScriptingDefines.Count} sandbox defines configured\n";
            foreach (var define in sandboxScriptingDefines.Where(d => !string.IsNullOrWhiteSpace(d)))
            {
                report += $"  • {define}\n";
            }

            Debug.Log(report);
            EditorUtility.DisplayDialog("Configuration Validation", report, "OK");
        }

        private void ShowCurrentDefinesDialog()
        {
            string currentDefines = GetCurrentDefines();
            var definesList = currentDefines.Split(';').Where(d => !string.IsNullOrWhiteSpace(d)).ToList();

            string message = "Current Scripting Defines:\n\n";
            if (definesList.Count == 0)
            {
                message += "No scripting defines are currently set.";
            }
            else
            {
                foreach (var define in definesList)
                {
                    bool isSandboxDefine = sandboxScriptingDefines.Contains(define);
                    message += $"• {define}" + (isSandboxDefine ? " [Sandbox]" : "") + "\n";
                }
            }

            EditorUtility.DisplayDialog("Current Scripting Defines", message, "OK");
        }

        private void ResetToDefaultDefines()
        {
            if (EditorUtility.DisplayDialog("Reset Defines", "This will reset the scripting defines list to default values. Continue?", "Yes", "Cancel"))
            {
                sandboxScriptingDefines = new List<string>
                {
                    "SANDBOX_BUILD",
                    "DEBUG_MODE",
                    "DEVELOPMENT_BUILD"
                };
                SaveScriptingDefinesSettings();
                Debug.Log("Reset scripting defines to default values");
            }
        }

        private void LoadScriptingDefinesSettings()
        {
            string settingsPath = "ProjectSettings/EnvironmentSwitcherSettings.json";
            if (File.Exists(settingsPath))
            {
                try
                {
                    string json = File.ReadAllText(settingsPath);
                    var settings = JsonUtility.FromJson<ScriptingDefinesSettings>(json);
                    if (settings?.sandboxDefines != null)
                    {
                        sandboxScriptingDefines = new List<string>(settings.sandboxDefines);
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"Failed to load scripting defines settings: {e.Message}");
                }
            }
        }

        private void SaveScriptingDefinesSettings()
        {
            try
            {
                var settings = new ScriptingDefinesSettings
                {
                    sandboxDefines = sandboxScriptingDefines.ToArray()
                };

                string json = JsonUtility.ToJson(settings, true);
                string settingsPath = "ProjectSettings/EnvironmentSwitcherSettings.json";

                // Ensure directory exists
                Directory.CreateDirectory(Path.GetDirectoryName(settingsPath));
                File.WriteAllText(settingsPath, json);

                Debug.Log("Scripting defines settings saved");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to save scripting defines settings: {e.Message}");
            }
        }

        private string CheckFileExists(string path, string description)
        {
            return File.Exists(path) ? description : $"✗ {description} - MISSING: {path}";
        }

        private void LoadPlayFabEnvironmentSettings()
        {
            playFabEnvSettings = AssetDatabase.LoadAssetAtPath<PlayFabEnvironmentSettings>(PLAYFAB_ENV_SETTINGS_PATH);

            if (playFabEnvSettings == null)
            {
                // Try to find it anywhere in the project
                string[] guids = AssetDatabase.FindAssets("t:PlayFabEnvironmentSettings");
                if (guids.Length > 0)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                    playFabEnvSettings = AssetDatabase.LoadAssetAtPath<PlayFabEnvironmentSettings>(path);
                    Debug.Log($"Found PlayFab environment settings at: {path}");
                }
            }
        }

        private void CreatePlayFabEnvironmentSettings()
        {
            // Ensure directory exists
            string directory = Path.GetDirectoryName(PLAYFAB_ENV_SETTINGS_PATH);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // Create the ScriptableObject
            playFabEnvSettings = CreateInstance<PlayFabEnvironmentSettings>();
            AssetDatabase.CreateAsset(playFabEnvSettings, PLAYFAB_ENV_SETTINGS_PATH);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Created PlayFab environment settings at: {PLAYFAB_ENV_SETTINGS_PATH}");

            // Select and ping the created asset
            Selection.activeObject = playFabEnvSettings;
            EditorGUIUtility.PingObject(playFabEnvSettings);
        }

        private void DetectCurrentEnvironment()
        {
            string currentTitleId = GetCurrentPlayFabTitleId();
            string detectedEnv = DetectEnvironmentFromTitleId(currentTitleId);

            if (detectedEnv == "Sandbox")
                selectedEnvironment = Environment.Sandbox;
            else if (detectedEnv == "Production")
                selectedEnvironment = Environment.Production;
        }

        private string DetectEnvironmentFromTitleId(string titleId)
        {
            if (playFabEnvSettings == null)
                return "Unknown";

            if (titleId == playFabEnvSettings.sandbox.titleId)
                return "Sandbox";
            else if (titleId == playFabEnvSettings.production.titleId)
                return "Production";
            else
                return "Unknown";
        }

        private string GetCurrentPlayFabTitleId()
        {
            return PlayFabSettings.TitleId;
        }

        private void SetupFirebaseFolders()
        {
            string firebaseDir = "Assets/Editor/Firebase";

            if (!Directory.Exists(firebaseDir))
            {
                Directory.CreateDirectory(firebaseDir);
                AssetDatabase.Refresh();
            }

            string message = "Firebase config directory created at: " + firebaseDir + "\n\n";
            message += "Please copy your Firebase configuration files:\n\n";
            message += "Regular configs:\n";
            message += "• Sandbox config → " + SANDBOX_CONFIG_PATH + "\n";
            message += "• Production config → " + PRODUCTION_CONFIG_PATH + "\n\n";
            message += "Desktop configs:\n";
            message += "• Sandbox desktop config → " + SANDBOX_DESKTOP_CONFIG_PATH + "\n";
            message += "• Production desktop config → " + PRODUCTION_DESKTOP_CONFIG_PATH;

            EditorUtility.DisplayDialog("Setup Firebase Folders", message, "OK");
            EditorUtility.RevealInFinder(firebaseDir);
        }

        private string GetCurrentDefines()
        {
            NamedBuildTarget buildTarget = NamedBuildTarget.FromBuildTargetGroup(EditorUserBuildSettings.selectedBuildTargetGroup);
            return PlayerSettings.GetScriptingDefineSymbols(buildTarget);
        }

        private string GetFirebaseStatus()
        {
            return GetFirebaseConfigStatus(TARGET_CONFIG_PATH, SANDBOX_CONFIG_PATH, PRODUCTION_CONFIG_PATH);
        }

        private string GetFirebaseDesktopStatus()
        {
            return GetFirebaseConfigStatus(TARGET_DESKTOP_CONFIG_PATH, SANDBOX_DESKTOP_CONFIG_PATH, PRODUCTION_DESKTOP_CONFIG_PATH);
        }

        private string GetFirebaseConfigStatus(string targetPath, string sandboxPath, string productionPath)
        {
            if (!File.Exists(targetPath))
                return "Not Set";

            try
            {
                string currentConfig = File.ReadAllText(targetPath);

                if (File.Exists(sandboxPath))
                {
                    string sandboxConfig = File.ReadAllText(sandboxPath);
                    if (currentConfig == sandboxConfig)
                        return "Sandbox";
                }

                if (File.Exists(productionPath))
                {
                    string productionConfig = File.ReadAllText(productionPath);
                    if (currentConfig == productionConfig)
                        return "Production";
                }

                return "Unknown";
            }
            catch
            {
                return "Error";
            }
        }

        [System.Serializable]
        private class ScriptingDefinesSettings
        {
            public string[] sandboxDefines;
        }
    }
}