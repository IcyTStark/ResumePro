using System.Collections.Generic;
using NaughtyAttributes;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEditor;
using UnityEngine;

[CreateAssetMenu(fileName = "ServeDevoteeMissionConfigSO", menuName = "ScriptableObjects/Parameters/ServeDevoteeMissionConfigSO")]
public class ServeDevoteeMissionConfigSO : FirebaseAsset
{
    [SerializeField] private List<string> missionIds = new List<string>();

    public List<string> MissionIDs => missionIds;

#if UNITY_EDITOR
    [Button("Parse Mission IDs from Clipboard")]
    private void ParseMissionIDsFromClipboard()
    {
        string clipboardData = EditorGUIUtility.systemCopyBuffer;

        if (string.IsNullOrEmpty(clipboardData))
        {
            Debug.LogWarning("Clipboard is empty!");
            return;
        }

        // Clean the data and split by 'M'
        string cleanData = clipboardData.Replace(" ", "").Replace("\r", "").Replace("\n", "");
        string[] parts = cleanData.Split('M');

        missionIds.Clear();

        foreach (string part in parts)
        {
            if (!string.IsNullOrEmpty(part))
            {
                missionIds.Add("M" + part);
            }
        }

        EditorUtility.SetDirty(this);
        Debug.Log($"Parsed {missionIds.Count} mission IDs: {string.Join(", ", missionIds)}");
    }
#endif
}