using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Build;
using UnityEngine;
using System.Linq;
using System.Reflection;

public class AddressablesVersionBuilderWindow : EditorWindow
{
    private string customVersion = "V_1.0";

    [MenuItem("Addressables/Build With Custom Version")]
    public static void ShowWindow()
    {
        GetWindow<AddressablesVersionBuilderWindow>("Addressables Version Build");
    }

    private void OnGUI()
    {
        GUILayout.Label("Build Addressables with Custom Version", EditorStyles.boldLabel);
        customVersion = EditorGUILayout.TextField("Version (e.g. V_1.2):", customVersion);

        if (GUILayout.Button("Build Addressables"))
        {
            if (string.IsNullOrWhiteSpace(customVersion))
            {
                Debug.LogError("Version cannot be empty.");
                return;
            }

            if (!SetProfileVariables(customVersion))
                return;

            SetPlayerVersionOverride(customVersion);

            Debug.Log($"[Addressables] Building with version: {customVersion}");

            AddressableAssetSettings.BuildPlayerContent();  // ← no return value

            Debug.Log("[Addressables] Build completed. Check logs for errors or warnings.");
        }
    }


    private bool SetProfileVariables(string version)
    {
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        var profileId = settings.activeProfileId;
        var profileSettings = settings.profileSettings;

        if (!profileSettings.GetVariableNames().Contains("Version"))
        {
            Debug.LogError("Missing profile variable 'Version'. Please add it in Addressables → Profiles.");
            return false;
        }

        profileSettings.SetValue(profileId, "Version", version);

        // Optional: add another variable
        if (!profileSettings.GetVariableNames().Contains("PlayerVersion"))
        {
            profileSettings.CreateValue("PlayerVersion", version);
        }
        else
        {
            profileSettings.SetValue(profileId, "PlayerVersion", version);
        }

        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        return true;
    }

    private void SetPlayerVersionOverride(string version)
    {
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        settings.OverridePlayerVersion = version;

    }
}
