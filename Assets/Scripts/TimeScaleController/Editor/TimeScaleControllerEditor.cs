using UnityEngine;
using UnityEditor;

// TimeScaleControllerEditor.cs
// Place this script in an "Editor" folder in your project
[CustomEditor(typeof(TimeScaleController))]
public class TimeScaleControllerEditor : Editor
{
    private static bool showSceneViewGUI = true;
    private static Vector2 sceneViewPosition = new Vector2(10, 10);
    private static bool isDragging = false;
    private static Vector2 dragOffset;

    public override void OnInspectorGUI()
    {
        // Draw the default inspector
        DrawDefaultInspector();

        GUILayout.Space(10);

        // Add a toggle to show/hide the scene view GUI
        showSceneViewGUI = EditorGUILayout.Toggle("Show Scene View Controls", showSceneViewGUI);

        if (GUILayout.Button("Reset Scene View Position"))
        {
            sceneViewPosition = new Vector2(10, 10);
        }
    }

    private void OnSceneGUI()
    {
        if (!showSceneViewGUI) return;

        TimeScaleController controller = (TimeScaleController)target;
        if (controller == null) return;

        // Begin GUI area for scene view
        Handles.BeginGUI();

        // Create a draggable window
        GUI.backgroundColor = new Color(0.2f, 0.2f, 0.2f, 0.9f);

        Rect windowRect = new Rect(sceneViewPosition.x, sceneViewPosition.y, 250, 150);

        // Handle dragging
        Event e = Event.current;
        if (e.type == EventType.MouseDown && windowRect.Contains(e.mousePosition))
        {
            isDragging = true;
            dragOffset = e.mousePosition - sceneViewPosition;
            e.Use();
        }
        else if (e.type == EventType.MouseDrag && isDragging)
        {
            sceneViewPosition = e.mousePosition - dragOffset;
            e.Use();
        }
        else if (e.type == EventType.MouseUp)
        {
            isDragging = false;
        }

        // Clamp position to screen bounds
        sceneViewPosition.x = Mathf.Clamp(sceneViewPosition.x, 0, Screen.width - windowRect.width);
        sceneViewPosition.y = Mathf.Clamp(sceneViewPosition.y, 0, Screen.height - windowRect.height);

        windowRect.position = sceneViewPosition;

        // Draw the window
        GUILayout.BeginArea(windowRect, "Time Scale Controller", GUI.skin.window);

        // Current time scale display
        GUILayout.Label($"Current Time Scale: {Time.timeScale:F2}", EditorStyles.boldLabel);

        GUILayout.Space(5);

        // Slider for real-time adjustment
        EditorGUI.BeginChangeCheck();
        float newTimeScale = GUILayout.HorizontalSlider(Time.timeScale, 0f, 5f);
        if (EditorGUI.EndChangeCheck())
        {
            controller.SetTimeScale(newTimeScale);
            SceneView.RepaintAll();
        }

        GUILayout.Space(5);

        // Preset buttons
        GUILayout.Label("Quick Presets:", EditorStyles.miniLabel);

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Pause\n(0x)", GUILayout.Height(30)))
        {
            controller.SetTimeScale(0f);
        }
        if (GUILayout.Button("Half\n(0.5x)", GUILayout.Height(30)))
        {
            controller.SetTimeScale(0.5f);
        }
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Normal\n(1x)", GUILayout.Height(30)))
        {
            controller.SetTimeScale(1f);
        }
        if (GUILayout.Button("Fast\n(2x)", GUILayout.Height(30)))
        {
            controller.SetTimeScale(2f);
        }
        GUILayout.EndHorizontal();

        if (GUILayout.Button("Super Fast (5x)", GUILayout.Height(25)))
        {
            controller.SetTimeScale(5f);
        }

        GUILayout.EndArea();

        Handles.EndGUI();

        // Keep the scene view updated
        if (GUI.changed)
        {
            SceneView.RepaintAll();
        }
    }
}

// TimeScaleSceneViewWindow.cs
// Alternative approach: Standalone scene view overlay
public class TimeScaleSceneViewOverlay
{
    private static TimeScaleController cachedController;
    private static bool isEnabled = true;

    [InitializeOnLoadMethod]
    static void Initialize()
    {
        SceneView.duringSceneGui += OnSceneGUI;
    }

    static void OnSceneGUI(SceneView sceneView)
    {
        if (!isEnabled) return;

        // Find TimeScaleController if we don't have one cached
        if (cachedController == null)
        {
            cachedController = Object.FindObjectOfType<TimeScaleController>();
        }

        if (cachedController == null) return;

        // Draw a compact overlay in the top-right corner
        Handles.BeginGUI();

        GUILayout.BeginArea(new Rect(sceneView.position.width - 200, 10, 190, 80));

        GUI.backgroundColor = new Color(0, 0, 0, 0.7f);
        GUILayout.BeginVertical(GUI.skin.box);

        GUILayout.Label($"Time Scale: {Time.timeScale:F1}x", EditorStyles.whiteBoldLabel);

        EditorGUI.BeginChangeCheck();
        float newScale = GUILayout.HorizontalSlider(Time.timeScale, 0f, 3f);
        if (EditorGUI.EndChangeCheck())
        {
            cachedController.SetTimeScale(newScale);
        }

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("0x", GUILayout.Width(35))) cachedController.SetTimeScale(0f);
        if (GUILayout.Button("0.5x", GUILayout.Width(45))) cachedController.SetTimeScale(0.5f);
        if (GUILayout.Button("1x", GUILayout.Width(35))) cachedController.SetTimeScale(1f);
        if (GUILayout.Button("2x", GUILayout.Width(35))) cachedController.SetTimeScale(2f);
        GUILayout.EndHorizontal();

        GUILayout.EndVertical();
        GUILayout.EndArea();

        Handles.EndGUI();
    }

    [MenuItem("Tools/Time Scale/Toggle Scene View Overlay")]
    static void ToggleOverlay()
    {
        isEnabled = !isEnabled;
        SceneView.RepaintAll();
    }
}