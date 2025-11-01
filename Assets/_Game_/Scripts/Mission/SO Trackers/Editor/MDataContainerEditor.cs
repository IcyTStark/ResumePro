using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

[System.Serializable]
public class MDataContainer : MonoBehaviour
{
    [SerializeField]
    public string[] mDataArray = new string[0];

    [SerializeField]
    public List<string> mDataList = new List<string>();
}

[CustomEditor(typeof(MDataContainer))]
public class MDataContainerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        MDataContainer container = (MDataContainer)target;

        DrawDefaultInspector();

        GUILayout.Space(10);

        if (GUILayout.Button("Parse Clipboard M-Data to Array"))
        {
            ParseClipboardToArray(container);
        }

        if (GUILayout.Button("Parse Clipboard M-Data to List"))
        {
            ParseClipboardToList(container);
        }

        GUILayout.Space(5);

        // Display current array contents
        if (container.mDataArray.Length > 0)
        {
            EditorGUILayout.LabelField("Array Preview:", EditorStyles.boldLabel);
            for (int i = 0; i < Mathf.Min(container.mDataArray.Length, 10); i++)
            {
                EditorGUILayout.LabelField($"[{i}]: {container.mDataArray[i]}");
            }
            if (container.mDataArray.Length > 10)
            {
                EditorGUILayout.LabelField($"... and {container.mDataArray.Length - 10} more elements");
            }
        }
    }

    private void ParseClipboardToArray(MDataContainer container)
    {
        string clipboardText = EditorGUIUtility.systemCopyBuffer;

        if (string.IsNullOrEmpty(clipboardText))
        {
            Debug.LogWarning("Clipboard is empty!");
            return;
        }

        List<string> parsedData = ParseMData(clipboardText);

        if (parsedData.Count == 0)
        {
            Debug.LogWarning("No M-data found in clipboard!");
            return;
        }

        Undo.RecordObject(container, "Parse M-Data to Array");
        container.mDataArray = parsedData.ToArray();
        EditorUtility.SetDirty(container);

        Debug.Log($"Successfully parsed {parsedData.Count} M-data elements to array!");
    }

    private void ParseClipboardToList(MDataContainer container)
    {
        string clipboardText = EditorGUIUtility.systemCopyBuffer;

        if (string.IsNullOrEmpty(clipboardText))
        {
            Debug.LogWarning("Clipboard is empty!");
            return;
        }

        List<string> parsedData = ParseMData(clipboardText);

        if (parsedData.Count == 0)
        {
            Debug.LogWarning("No M-data found in clipboard!");
            return;
        }

        Undo.RecordObject(container, "Parse M-Data to List");
        container.mDataList = parsedData;
        EditorUtility.SetDirty(container);

        Debug.Log($"Successfully parsed {parsedData.Count} M-data elements to list!");
    }

    private List<string> ParseMData(string input)
    {
        List<string> result = new List<string>();

        // Remove any whitespace
        input = input.Replace(" ", "").Replace("\n", "").Replace("\r", "");

        // Split by 'M' and remove empty entries
        string[] parts = input.Split('M');

        for (int i = 0; i < parts.Length; i++)
        {
            if (!string.IsNullOrEmpty(parts[i]))
            {
                // Add 'M' back to the front of each part
                result.Add("M" + parts[i]);
            }
        }

        return result;
    }
}