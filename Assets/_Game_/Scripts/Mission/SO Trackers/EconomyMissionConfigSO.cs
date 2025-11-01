using System.Collections.Generic;
using NaughtyAttributes;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEditor;
using UnityEngine;

[CreateAssetMenu(fileName = "EconomyMissionConfigSO", menuName = "ScriptableObjects/Parameters/EconomyMissionConfigSO")]
public class EconomyMissionConfigSO : FirebaseAsset
{
    [SerializeField] private List<string> missionIds = new List<string>(){ "M003", "M009", "M013", "M020", "M025", "M028", "M033", "M041", "M043", "M051", "M054", "M062", "M065", "M076" };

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