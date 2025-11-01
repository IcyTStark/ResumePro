using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Text;

public class PopupHierarchyAnalyzer : EditorWindow
{
    private GameObject selectedPrefab;

    [MenuItem("Tools/Popup Hierarchy Analyzer")]
    public static void ShowWindow()
    {
        GetWindow<PopupHierarchyAnalyzer>("Popup Hierarchy Analyzer");
    }

    private void OnGUI()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Select a UI Prefab (Popup)", EditorStyles.boldLabel);
        selectedPrefab = (GameObject)EditorGUILayout.ObjectField("Popup Prefab", selectedPrefab, typeof(GameObject), false);

        GUI.enabled = selectedPrefab != null;
        if (GUILayout.Button("Analyze and Copy Hierarchy"))
        {
            var output = AnalyzeHierarchy(selectedPrefab.transform);
            EditorGUIUtility.systemCopyBuffer = output;
            Debug.Log("Popup hierarchy copied to clipboard:\n" + output);
        }
        GUI.enabled = true;
    }

    private string AnalyzeHierarchy(Transform root)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"Popup Hierarchy: {root.name}");
        AppendHierarchyInfo(root, sb, 0);
        return sb.ToString();
    }

    private void AppendHierarchyInfo(Transform transform, StringBuilder sb, int indent)
    {
        string indentStr = new string(' ', indent * 2);
        string typeInfo = GetComponentType(transform);
        RectTransform rt = transform as RectTransform;

        string rectInfo = rt != null
            ? $" [Rect: {rt.sizeDelta.x}x{rt.sizeDelta.y}, Anchor: {rt.anchorMin}-{rt.anchorMax}]"
            : "";

        string explanation = GetExplanation(transform);

        sb.AppendLine($"{indentStr}- {transform.name}{typeInfo}{rectInfo}{(string.IsNullOrEmpty(explanation) ? "" : $" ➜ {explanation}")}");

        foreach (Transform child in transform)
        {
            AppendHierarchyInfo(child, sb, indent + 1);
        }
    }

    private string GetExplanation(Transform t)
    {
        string name = t.name.ToLower();

        if (name.Contains("close") && t.GetComponent<Button>()) return "Closes the popup";
        if ((name.Contains("ok") || name.Contains("confirm")) && t.GetComponent<Button>()) return "Confirms the action";
        if ((name.Contains("cancel") || name.Contains("back")) && t.GetComponent<Button>()) return "Cancels or goes back";
        if (name.Contains("title") && (t.GetComponent<Text>() || t.GetComponent<TMP_Text>())) return "Displays the popup title";
        if (name.Contains("desc") || name.Contains("description")) return "Displays description text";
        if (name.Contains("slider")) return "User-adjustable slider (e.g., volume, brightness)";
        if (name.Contains("input")) return "Input field for user text";
        if (name.Contains("icon")) return "Displays an icon/image";
        if (name.Contains("image")) return "Displays an image";
        if (name.Contains("content")) return "Main content area of the popup";
        if (name.Contains("scroll")) return "Scroll view for content";
        if (name.Contains("button")) return "A clickable button";

        return null;
    }

    private string GetComponentType(Transform t)
    {
        if (t.GetComponent<Button>()) return " (Button)";
        if (t.GetComponent<Text>()) return " (Text)";
        if (t.GetComponent<TMP_Text>()) return " (TMP_Text)";
        if (t.GetComponent<Image>()) return " (Image)";
        if (t.GetComponent<RawImage>()) return " (RawImage)";
        if (t.GetComponent<InputField>()) return " (InputField)";
        if (t.GetComponent<TMP_InputField>()) return " (TMP_InputField)";
        if (t.GetComponent<ScrollRect>()) return " (ScrollRect)";
        if (t.GetComponent<Slider>()) return " (Slider)";
        return "";
    }
}
