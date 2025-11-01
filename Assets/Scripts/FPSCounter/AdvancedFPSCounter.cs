using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine.Profiling;
using UnityEngine.Rendering;

#if UNITY_2021_2_OR_NEWER
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
#endif

using NaughtyAttributes;

public enum SetPresets
{
    MINIMAL,
    BASIC,
    PERFORMANCE,
    RENDERING,
    FULL,
    COMPLETE
}

/// <summary>
/// Advanced FPS Counter with detailed performance metrics for Unity 6
/// Uses the Canvas UI system instead of OnGUI for better performance
/// Supports TextMeshPro for higher quality text rendering
/// </summary>
public class AdvancedFPSCounter : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Canvas for the FPS counter UI")]
    public Canvas counterCanvas;

    [Tooltip("Panel that contains the counter text")]
    public Image backgroundPanel;

    [Tooltip("TextMeshPro component for displaying the counter")]
    public TMP_Text counterText;

    [Header("Display Settings")]
    [Tooltip("Corner position for the FPS counter")]
    public ScreenCorner screenCorner = ScreenCorner.TopRight;

    [Tooltip("Offset from the corner (X,Y)")]
    public Vector2 offset = new Vector2(10f, 10f);

    [Tooltip("Size of the counter text")]
    [Range(10, 100)]
    public int fontSize = 16;

    [Tooltip("Color of the FPS counter text")]
    public Color textColor = new Color(1f, 1f, 1f, 0.8f);

    [Tooltip("Background color of the FPS counter panel")]
    public Color backgroundColor = new Color(0f, 0f, 0f, 0.5f);

    [Header("Memory & Performance")]
    [Tooltip("Whether to show memory usage")]
    public bool showMemoryUsage = true;

    [Tooltip("Whether to show draw calls per frame")]
    public bool showDrawCalls = true;

    [Tooltip("Whether to show garbage collection information")]
    public bool showGCInfo = true;

    [Tooltip("Whether to show video memory usage")]
    public bool showGPUMemory = true;

    [Tooltip("Whether to show batches information")]
    public bool showBatches = true;

    [Tooltip("Whether to show active objects count")]
    public bool showObjectCount = true;

    [Tooltip("Number of frames to average when calculating stats")]
    [Range(2, 100)]
    public int objectCountSamplingRate = 30;

    [Header("FPS Settings")]
    [Tooltip("Whether to show average FPS")]
    public bool showAverageFPS = true;

    [Tooltip("Whether to show minimum and maximum FPS values")]
    public bool showMinMaxFPS = true;

    [Tooltip("Whether to show frame time in milliseconds")]
    public bool showFrameTime = true;

    [Tooltip("How often (in seconds) to update the FPS display")]
    [Range(0.1f, 2f)]
    public float updateInterval = 0.5f;

    [Tooltip("How many frames to sample for average FPS calculation")]
    [Range(10, 300)]
    public int framesToAverage = 60;

    [Tooltip("FPS threshold for good performance (will show green)")]
    public float goodFpsThreshold = 55f;

    [Tooltip("FPS threshold for acceptable performance (will show yellow)")]
    public float cautionFpsThreshold = 30f;

    // Private variables for FPS calculation
    private float accumulatedFPS = 0f;
    private int framesAccumulated = 0;
    private float timeLeftToUpdate;
    private float currentFPS;
    private float averageFPS;
    private float minFPS = float.MaxValue;
    private float maxFPS = 0f;
    private float frameTimeMs;
    private int drawCalls;
    private int batches;
    private int setPassCalls;
    private int triangleCount;
    private int activeObjectCount;
    private Queue<float> fpsHistory;
    private StringBuilder displayText = new StringBuilder(500);
    private int gcCount = 0;
    private int lastGcCount = 0;
    private RectTransform panelRectTransform;
    private float gpuMemoryUsage;

    // Coroutine for expensive operations
    private Coroutine updateStatsCoroutine;

    // Profiler counters for Unity 2021.2+
#if UNITY_2021_2_OR_NEWER
    private ProfilerRecorder drawCallsRecorder;
    private ProfilerRecorder batchesRecorder;
    private ProfilerRecorder trianglesRecorder;
    private ProfilerRecorder setPassCallsRecorder;
#endif

    [Header("Preset Configuration")]
    public SetPresets selectedPreset;

    // Enum for screen corner selection
    public enum ScreenCorner
    {
        TopLeft,
        TopRight,
        BottomLeft,
        BottomRight,
        TopCenter,
        BottomCenter,
        LeftCenter,
        RightCenter
    }

    private void Awake()
    {
        // Create UI components if not assigned
        if (counterCanvas != null)
        {
            panelRectTransform = backgroundPanel.GetComponent<RectTransform>();
        }
    }

    [Button("Apply Preset")]
    public void ApplyCurrentPreset()
    {
        SetPreset(selectedPreset);
    }

    private void Start()
    {
        timeLeftToUpdate = updateInterval;
        fpsHistory = new Queue<float>(framesToAverage);

        // Initialize the GC count
        gcCount = System.GC.CollectionCount(0);
        lastGcCount = gcCount;

        // Initialize performance counters for Unity 2021.2+
#if UNITY_2021_2_OR_NEWER
        drawCallsRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        batchesRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        trianglesRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        setPassCallsRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
#endif

        // Apply initial settings
        ApplySettings();

        // Start coroutine for updating expensive stats
        updateStatsCoroutine = StartCoroutine(UpdateStats());
    }

    private void OnEnable()
    {
        if (updateStatsCoroutine == null)
        {
            updateStatsCoroutine = StartCoroutine(UpdateStats());
        }
    }

    private void OnDisable()
    {
        if (updateStatsCoroutine != null)
        {
            StopCoroutine(updateStatsCoroutine);
            updateStatsCoroutine = null;
        }

        // Dispose of profiler recorders when disabled
#if UNITY_2021_2_OR_NEWER
        if (drawCallsRecorder.Valid) drawCallsRecorder.Dispose();
        if (batchesRecorder.Valid) batchesRecorder.Dispose();
        if (trianglesRecorder.Valid) trianglesRecorder.Dispose();
        if (setPassCallsRecorder.Valid) setPassCallsRecorder.Dispose();
#endif
    }

    private void Update()
    {
        // Calculate and update FPS values
        CalculateFPS();

        // Check for GC events
        gcCount = System.GC.CollectionCount(0);

        // Update the counter text - only rebuild when interval has passed
        timeLeftToUpdate -= Time.unscaledDeltaTime;
        if (timeLeftToUpdate <= 0f)
        {
            timeLeftToUpdate = updateInterval;
            BuildDisplayText();
        }
    }

    private void CalculateFPS()
    {
        // Calculate current frame rate
        currentFPS = 1f / Time.unscaledDeltaTime;
        frameTimeMs = Time.unscaledDeltaTime * 1000f;

        // Add to history for averaging
        accumulatedFPS += currentFPS;
        framesAccumulated++;

        // Update min/max fps
        if (currentFPS < minFPS) minFPS = currentFPS;
        if (currentFPS > maxFPS) maxFPS = currentFPS;

        // Store in the history queue for averaging
        if (fpsHistory.Count >= framesToAverage)
        {
            accumulatedFPS -= fpsHistory.Dequeue();
        }
        fpsHistory.Enqueue(currentFPS);

        // Calculate average FPS
        averageFPS = accumulatedFPS / fpsHistory.Count;
    }

    private IEnumerator UpdateStats()
    {
        WaitForSeconds wait = new WaitForSeconds(updateInterval);
        int frameCount = 0;

        while (enabled)
        {
            // Get draw calls and other rendering stats using different methods based on Unity version
            if (showDrawCalls || showBatches)
            {
#if UNITY_2021_2_OR_NEWER
                // Using Unity's ProfilerRecorder API
                if (drawCallsRecorder.Valid) drawCalls = (int)drawCallsRecorder.LastValue;
                if (batchesRecorder.Valid) batches = (int)batchesRecorder.LastValue;
                if (trianglesRecorder.Valid) triangleCount = (int)trianglesRecorder.LastValue;
                if (setPassCallsRecorder.Valid) setPassCalls = (int)setPassCallsRecorder.LastValue;
#else
                // Fallback for older Unity versions - using legacy stats API
                drawCalls = UnityEngine.Rendering.UnityStats.drawCalls;
                batches = UnityEngine.Rendering.UnityStats.batches;
                triangleCount = UnityEngine.Rendering.UnityStats.triangles;
#endif
            }

            // Get active object count (expensive operation) only every N frames
            frameCount++;
            if (showObjectCount && frameCount >= objectCountSamplingRate)
            {
                frameCount = 0;
                activeObjectCount = FindObjectsByType<GameObject>(sortMode: FindObjectsSortMode.None).Length;
            }

            yield return wait;
        }
    }

    private void BuildDisplayText()
    {
        displayText.Length = 0;

        // Current FPS with color coding
        Color fpsColor = GetFPSColor(currentFPS);
        string hexColor = ColorUtility.ToHtmlStringRGBA(fpsColor);
        displayText.AppendFormat("<color=#{0}>FPS: {1:0.0}</color>", hexColor, currentFPS);

        // Average FPS
        if (showAverageFPS)
        {
            displayText.AppendFormat("\nAvg FPS: {0:0.0}", averageFPS);
        }

        // Min/Max FPS
        if (showMinMaxFPS)
        {
            displayText.AppendFormat("\nMin/Max: {0:0.0} / {1:0.0}", minFPS, maxFPS);
        }

        // Frame time
        if (showFrameTime)
        {
            displayText.AppendFormat("\nFrame Time: {0:0.00} ms", frameTimeMs);
        }

        // Memory usage
        if (showMemoryUsage)
        {
            float totalAllocatedMemory = Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f); // Convert to MB
            float totalReservedMemory = Profiler.GetTotalReservedMemoryLong() / (1024f * 1024f); // Convert to MB

            displayText.AppendFormat("\nAllocated Memory: {0:0.0} MB", totalAllocatedMemory);
            displayText.AppendFormat("\nReserved Memory: {0:0.0} MB", totalReservedMemory);
        }

        // GPU Memory (Unity 6 feature)
        if (showGPUMemory)
        {
            displayText.AppendFormat("\nGPU Memory: {0:0.0} MB", gpuMemoryUsage);
        }

        // Draw calls and batches
        if (showDrawCalls)
        {
            displayText.AppendFormat("\nDraw Calls: {0}", drawCalls);

            if (showBatches)
            {
                displayText.AppendFormat(" | Batches: {0}", batches);
                displayText.AppendFormat("\nSet Pass Calls: {0}", setPassCalls);
                displayText.AppendFormat(" | Triangles: {0}", triangleCount);
            }
        }

        // Object count
        if (showObjectCount)
        {
            displayText.AppendFormat("\nActive Objects: {0}", activeObjectCount);
        }

        // GC Information
        if (showGCInfo)
        {
            int gcDelta = gcCount - lastGcCount;
            lastGcCount = gcCount;

            if (gcDelta > 0)
            {
                displayText.AppendFormat("\nGC: <color=#FF5555>+{0}</color>", gcDelta);
            }
            else
            {
                displayText.AppendFormat("\nGC: <color=#55FF55>None</color>");
            }
        }

        // Update the UI text
        counterText.text = displayText.ToString();
    }

    private Color GetFPSColor(float fps)
    {
        if (fps >= goodFpsThreshold)
        {
            return Color.green;
        }
        else if (fps >= cautionFpsThreshold)
        {
            return Color.yellow;
        }
        else
        {
            return Color.red;
        }
    }

    private void ApplySettings()
    {
        // Apply text color and font size
        counterText.color = textColor;
        counterText.fontSize = fontSize;

        // Apply background color
        backgroundPanel.color = backgroundColor;

        // Update position
        UpdateCounterPosition();
    }

    private void UpdateCounterPosition()
    {
        if (panelRectTransform == null) return;

        // Get screen dimensions and calculate anchors based on the corner
        switch (screenCorner)
        {
            case ScreenCorner.TopLeft:
                panelRectTransform.anchorMin = new Vector2(0, 1);
                panelRectTransform.anchorMax = new Vector2(0, 1);
                panelRectTransform.pivot = new Vector2(0, 1);
                break;
            case ScreenCorner.TopRight:
                panelRectTransform.anchorMin = new Vector2(1, 1);
                panelRectTransform.anchorMax = new Vector2(1, 1);
                panelRectTransform.pivot = new Vector2(1, 1);
                break;
            case ScreenCorner.BottomLeft:
                panelRectTransform.anchorMin = new Vector2(0, 0);
                panelRectTransform.anchorMax = new Vector2(0, 0);
                panelRectTransform.pivot = new Vector2(0, 0);
                break;
            case ScreenCorner.BottomRight:
                panelRectTransform.anchorMin = new Vector2(1, 0);
                panelRectTransform.anchorMax = new Vector2(1, 0);
                panelRectTransform.pivot = new Vector2(1, 0);
                break;
            case ScreenCorner.TopCenter:
                panelRectTransform.anchorMin = new Vector2(0.5f, 1);
                panelRectTransform.anchorMax = new Vector2(0.5f, 1);
                panelRectTransform.pivot = new Vector2(0.5f, 1);
                break;
            case ScreenCorner.BottomCenter:
                panelRectTransform.anchorMin = new Vector2(0.5f, 0);
                panelRectTransform.anchorMax = new Vector2(0.5f, 0);
                panelRectTransform.pivot = new Vector2(0.5f, 0);
                break;
            case ScreenCorner.LeftCenter:
                panelRectTransform.anchorMin = new Vector2(0, 0.5f);
                panelRectTransform.anchorMax = new Vector2(0, 0.5f);
                panelRectTransform.pivot = new Vector2(0, 0.5f);
                break;
            case ScreenCorner.RightCenter:
                panelRectTransform.anchorMin = new Vector2(1, 0.5f);
                panelRectTransform.anchorMax = new Vector2(1, 0.5f);
                panelRectTransform.pivot = new Vector2(1, 0.5f);
                break;
        }

        // Apply offset
        panelRectTransform.anchoredPosition = new Vector2(
            screenCorner == ScreenCorner.TopRight || screenCorner == ScreenCorner.BottomRight || screenCorner == ScreenCorner.RightCenter
                ? -offset.x : offset.x,
            screenCorner == ScreenCorner.BottomLeft || screenCorner == ScreenCorner.BottomRight || screenCorner == ScreenCorner.BottomCenter
                ? offset.y : -offset.y
        );
    }

    // Reset min/max values
    public void ResetMinMaxFPS()
    {
        minFPS = float.MaxValue;
        maxFPS = 0f;
    }

    // Method to toggle visibility (can be called from UI)
    public void ToggleVisibility(bool isVisible)
    {
        if (counterCanvas != null)
        {
            counterCanvas.enabled = isVisible;
        }
        enabled = isVisible;
    }

    // Method to cycle through corner positions (can be called from UI)
    public void CycleCornerPosition()
    {
        screenCorner = (ScreenCorner)(((int)screenCorner + 1) % System.Enum.GetValues(typeof(ScreenCorner)).Length);
        UpdateCounterPosition();
    }

    // Method to toggle specific metrics on/off
    public void ToggleMetric(string metricName, bool enable)
    {
        switch (metricName.ToLower())
        {
            case "average":
            case "averagefps":
                showAverageFPS = enable;
                break;
            case "minmax":
            case "minmaxfps":
                showMinMaxFPS = enable;
                break;
            case "frametime":
                showFrameTime = enable;
                break;
            case "memory":
            case "memoryusage":
                showMemoryUsage = enable;
                break;
            case "drawcalls":
                showDrawCalls = enable;
                break;
            case "gc":
            case "gcinfo":
                showGCInfo = enable;
                break;
            case "gpu":
            case "gpumemory":
                showGPUMemory = enable;
                break;
            case "batches":
                showBatches = enable;
                break;
            case "objects":
            case "objectcount":
                showObjectCount = enable;
                break;
        }

        // Force update the display
        timeLeftToUpdate = 0;
    }

    // Add presets for different monitoring scenarios
    public void SetPreset(SetPresets presetName)
    {
        switch (presetName)
        {
            case SetPresets.MINIMAL:
                showAverageFPS = false;
                showMinMaxFPS = false;
                showFrameTime = false;
                showMemoryUsage = false;
                showDrawCalls = false;
                showGCInfo = false;
                showGPUMemory = false;
                showBatches = false;
                showObjectCount = false;
                break;

            case SetPresets.BASIC:
                showAverageFPS = true;
                showMinMaxFPS = false;
                showFrameTime = true;
                showMemoryUsage = false;
                showDrawCalls = false;
                showGCInfo = false;
                showGPUMemory = false;
                showBatches = false;
                showObjectCount = false;
                break;

            case SetPresets.PERFORMANCE:
                showAverageFPS = true;
                showMinMaxFPS = true;
                showFrameTime = true;
                showMemoryUsage = true;
                showDrawCalls = true;
                showGCInfo = true;
                showGPUMemory = true;
                showBatches = false;
                showObjectCount = false;
                break;

            case SetPresets.RENDERING:
                showAverageFPS = true;
                showMinMaxFPS = false;
                showFrameTime = true;
                showMemoryUsage = false;
                showDrawCalls = true;
                showGCInfo = false;
                showGPUMemory = true;
                showBatches = true;
                showObjectCount = false;
                break;

            case SetPresets.FULL:
            case SetPresets.COMPLETE:
                showAverageFPS = true;
                showMinMaxFPS = true;
                showFrameTime = true;
                showMemoryUsage = true;
                showDrawCalls = true;
                showGCInfo = true;
                showGPUMemory = true;
                showBatches = true;
                showObjectCount = true;
                break;
        }

        // Force update the display
        timeLeftToUpdate = 0;
    }
}